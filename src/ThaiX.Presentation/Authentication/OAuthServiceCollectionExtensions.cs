using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using ThaiX.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using ThaiX.Domain.Common.Constants;

namespace ThaiX.Presentation.Authentication;

public sealed class OAuthServerOptions
{
    public const string SectionName = "OAuth";

    public bool Enabled { get; set; }
    public string Issuer { get; set; } = string.Empty;
    public string Resource { get; set; } = string.Empty;
    public int AccessTokenLifetimeMinutes { get; set; } = 10;
    public int RefreshTokenLifetimeDays { get; set; } = 30;
    public string? SigningCertificatePath { get; set; }
    public string? SigningCertificatePassword { get; set; }
    public string? EncryptionCertificatePath { get; set; }
    public string? EncryptionCertificatePassword { get; set; }
    public string? DataProtectionCertificatePath { get; set; }
    public string? DataProtectionCertificatePassword { get; set; }
}

public static class OAuthServiceCollectionExtensions
{
    public static IServiceCollection AddOAuthAuthorizationServer(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddOptions<OAuthServerOptions>()
            .Bind(configuration.GetSection(OAuthServerOptions.SectionName))
            .Validate(options => !options.Enabled ||
                (IsHttpsOrigin(options.Issuer) &&
                 IsHttpsResource(options.Issuer, options.Resource) &&
                 options.AccessTokenLifetimeMinutes is >= 1 and <= 60 &&
                 options.RefreshTokenLifetimeDays is >= 1 and <= 90),
                "OAuth issuer/resource URLs and token lifetimes are invalid.")
            .Validate(options => !options.Enabled || environment.IsDevelopment() ||
                (!string.IsNullOrWhiteSpace(options.SigningCertificatePath) &&
                 !string.IsNullOrWhiteSpace(options.EncryptionCertificatePath) &&
                 !string.IsNullOrWhiteSpace(options.DataProtectionCertificatePath)),
                "OAuth signing and encryption certificates must be configured outside Development.")
            .ValidateOnStart();

        if (!configuration.GetValue<bool>("OAuth:Enabled"))
        {
            return services;
        }

        var options = configuration.GetSection(OAuthServerOptions.SectionName).Get<OAuthServerOptions>()
            ?? throw new InvalidOperationException("OAuth configuration is missing.");

        var issuer = new Uri(options.Issuer.TrimEnd('/') + "/", UriKind.Absolute);
        var resource = options.Resource;

        if (!environment.IsDevelopment())
        {
            services.AddDataProtection()
                .SetApplicationName("ThaiX")
                .PersistKeysToDbContext<ApplicationDbContext>()
                .ProtectKeysWithCertificate(LoadCertificate(
                    options.DataProtectionCertificatePath!,
                    options.DataProtectionCertificatePassword));
        }

        services.AddAntiforgery(antiforgery =>
        {
            antiforgery.Cookie.Name = "ThaiX.OAuth.Antiforgery";
            antiforgery.Cookie.HttpOnly = true;
            antiforgery.Cookie.SameSite = SameSiteMode.Lax;
            antiforgery.Cookie.SecurePolicy = environment.IsDevelopment()
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
        });

        services.AddOpenIddict()
            .AddServer(server =>
            {
                server.SetIssuer(issuer)
                    .SetAuthorizationEndpointUris("/connect/authorize")
                    .SetTokenEndpointUris("/connect/token")
                    .SetRevocationEndpointUris("/connect/revoke")
                    .AllowAuthorizationCodeFlow()
                    .AllowRefreshTokenFlow()
                    .RequireProofKeyForCodeExchange()
                    .RegisterScopes(Permissions.AiMarketRead, OpenIddictConstants.Scopes.OfflineAccess)
                    .SetAccessTokenLifetime(TimeSpan.FromMinutes(options.AccessTokenLifetimeMinutes))
                    .SetRefreshTokenLifetime(TimeSpan.FromDays(options.RefreshTokenLifetimeDays))
                    .DisableAccessTokenEncryption();

                if (environment.IsDevelopment())
                {
                    server.AddDevelopmentEncryptionCertificate()
                        .AddDevelopmentSigningCertificate();
                }
                else
                {
                    server.AddEncryptionCertificate(LoadCertificate(
                        options.EncryptionCertificatePath!,
                        options.EncryptionCertificatePassword));
                    server.AddSigningCertificate(LoadCertificate(
                        options.SigningCertificatePath!,
                        options.SigningCertificatePassword));
                }

                server.AddEventHandler<OpenIddictServerEvents.ApplyAuthorizationResponseContext>(builder =>
                    builder.UseInlineHandler(context =>
                    {
                        context.Response[OpenIddictConstants.Parameters.Iss] = issuer.AbsoluteUri;
                        return default;
                    }));

                server.AddEventHandler<OpenIddictServerEvents.ValidateTokenRequestContext>(builder =>
                    builder.UseInlineHandler(context =>
                    {
                        if ((context.Request.IsAuthorizationCodeGrantType() ||
                             context.Request.IsRefreshTokenGrantType()) &&
                            !context.Request.GetResources().Contains(resource, StringComparer.Ordinal))
                        {
                            context.Reject(
                                OpenIddictConstants.Errors.InvalidTarget,
                                "The resource parameter must identify the ThaiX MCP server.");
                        }

                        return default;
                    }));

                server.UseAspNetCore()
                    .EnableAuthorizationEndpointPassthrough()
                    .EnableTokenEndpointPassthrough();
            });

        services.AddOpenIddict()
            .AddValidation(validation =>
            {
                validation.SetIssuer(issuer)
                    .AddAudiences(resource)
                    .EnableTokenEntryValidation()
                    .EnableAuthorizationEntryValidation()
                    .UseAspNetCore();

                validation.UseLocalServer();
            });

        return services;
    }

    private static bool IsHttpsOrigin(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps &&
        uri.AbsolutePath == "/" &&
        string.IsNullOrEmpty(uri.Query) &&
        string.IsNullOrEmpty(uri.Fragment) &&
        string.IsNullOrEmpty(uri.UserInfo);

    private static bool IsHttpsResource(string issuer, string resource) =>
        Uri.TryCreate(issuer, UriKind.Absolute, out var issuerUri) &&
        Uri.TryCreate(resource, UriKind.Absolute, out var resourceUri) &&
        resourceUri.Scheme == Uri.UriSchemeHttps &&
        string.Equals(resourceUri.Authority, issuerUri.Authority, StringComparison.OrdinalIgnoreCase) &&
        resourceUri.AbsolutePath == "/mcp" &&
        string.IsNullOrEmpty(resourceUri.Query) &&
        string.IsNullOrEmpty(resourceUri.Fragment) &&
        string.IsNullOrEmpty(resourceUri.UserInfo);

    private static X509Certificate2 LoadCertificate(string path, string? password)
    {
        var certificate = X509CertificateLoader.LoadPkcs12FromFile(
            path,
            password,
            X509KeyStorageFlags.EphemeralKeySet);

        if (!certificate.HasPrivateKey ||
            DateTime.UtcNow < certificate.NotBefore.ToUniversalTime() ||
            DateTime.UtcNow >= certificate.NotAfter.ToUniversalTime())
        {
            certificate.Dispose();
            throw new InvalidOperationException("The configured OAuth certificate is invalid or has no private key.");
        }

        return certificate;
    }
}
