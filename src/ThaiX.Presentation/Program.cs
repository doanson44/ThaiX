using Microsoft.AspNetCore.HttpOverrides;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Serilog;
using System.Net;
using System.Threading.RateLimiting;
using ThaiX.Application;
using ThaiX.Infrastructure;
using ThaiX.Presentation.Endpoints;
using ThaiX.Presentation.Extensions;
using ThaiX.Presentation.Mcp;

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(new ConfigurationBuilder()
        .SetBasePath(Directory.GetCurrentDirectory())
        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
        .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true, reloadOnChange: true)
        .Build())
    .CreateLogger();

try
{
    Log.Information("Starting ThaiX.Presentation application");

    var builder = WebApplication.CreateBuilder(args);

    // Use Serilog
    builder.Host.UseSerilog();

    // ---------- Service Registration ----------

    builder.Services.AddRequestLocalization(builder.Configuration);
    builder.Services.AddClientCors(builder.Configuration);
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.ForwardLimit = 1;

        var knownProxies = builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [];
        foreach (var proxy in knownProxies.Where(value => !string.IsNullOrWhiteSpace(value)))
        {
            if (!IPAddress.TryParse(proxy, out var address))
            {
                throw new InvalidOperationException($"ForwardedHeaders:KnownProxies contains an invalid IP address: '{proxy}'.");
            }

            options.KnownProxies.Add(address);
        }
    });
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddHealthChecks();
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy("EmailOtpRequest", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromMinutes(15),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
        options.AddPolicy("GamesLeaderboard", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 30,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
        options.AddPolicy("EmailOtpVerify", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 10,
                    Window = TimeSpan.FromMinutes(5),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
        options.AddPolicy("McpMarketData", httpContext =>
            RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 60,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
    });
    builder.Services.AddPermissionAuthorization();
    builder.Services.AddHttpJsonStringEnums();
    builder.Services.AddJwtAuthentication(builder.Configuration, builder.Environment.IsDevelopment());
    builder.Services.AddDatabaseDeveloperPageExceptionFilter();
    builder.Services.AddSwaggerDocumentation();

    // Add Application and Infrastructure layers
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);

    // Register a public, read-only MCP surface for market data.
    builder.Services
        .AddMcpServer(options =>
        {
            options.ServerInfo = new Implementation
            {
                Name = "thaix-market-data",
                Version = "1.0.0"
            };
            options.ServerInstructions =
                "Read-only public market data tools. Prefer the combined market overview for broad context, " +
                "then use focused tools for details. Report provider timestamps and missing data accurately. " +
                "Do not present technical indicators as guaranteed forecasts or execute trades.";
        })
        .WithHttpTransport(options => options.SessionMode = HttpServerSessionMode.Stateless)
        .WithTools<MarketDataMcpTools>();

    // Configure Identity
    builder.Services.AddApplicationIdentity();

    // ---------- Build & Configure Pipeline ----------

    var app = builder.Build();

    // Initialize database (apply migrations and seed data)
    await ThaiX.Infrastructure.Persistence.DbInitializer.InitializeAsync(app.Services);

    // Configure the HTTP middleware pipeline
    app.ConfigureMiddlewarePipeline();
    app.UseRateLimiter();

    // Validate MCP host and browser origin to mitigate DNS rebinding.
    app.Use(async (context, next) =>
    {
        if (!context.Request.Path.StartsWithSegments("/mcp"))
        {
            await next();
            return;
        }

        var allowedHosts = app.Configuration.GetSection("Mcp:AllowedHosts").Get<string[]>() ?? [];
        if (allowedHosts.Length == 0 && app.Environment.IsDevelopment())
        {
            allowedHosts = ["localhost", "127.0.0.1"];
        }

        if (!allowedHosts.Contains(context.Request.Host.Host, StringComparer.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status421MisdirectedRequest;
            return;
        }

        var origin = context.Request.Headers.Origin;
        if (origin.Count > 0)
        {
            var allowedOrigins = app.Configuration.GetSection("Mcp:AllowedOrigins").Get<string[]>() ?? [];
            if (app.Environment.IsDevelopment())
            {
                allowedOrigins = [.. allowedOrigins, "http://localhost:6274", "http://127.0.0.1:6274"];
            }

            if (origin.Count != 1 || !allowedOrigins.Contains(origin[0]!, StringComparer.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }

        await next();
    });

    app.MapStaticAssets();

    // Map all API endpoints
    app.MapApiEndpoints();
    app.MapPublicConfigurationEndpoints();
    app.MapMcp("/mcp").RequireRateLimiting("McpMarketData");

    // SPA fallback for client-side routing
    app.MapFallbackToFile("index.html");

    // Schedule Hangfire recurring jobs after the application has started.
    // Scheduling is best-effort and must not block or fail application startup.
    app.Lifetime.ApplicationStarted.Register(() => app.ScheduleHangfireJobs());

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "ThaiX.Presentation application terminated unexpectedly");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

// Required for WebApplicationFactory<Program> in integration tests
public partial class Program;