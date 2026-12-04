using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using OpenIddict.Abstractions;
using OpenIddict.Server.AspNetCore;
using ThaiX.Application.Common.Constants;
using ThaiX.Application.Common.Exceptions;
using ThaiX.Application.Common.Interfaces;
using ThaiX.Domain.Common.Constants;
using ThaiX.Infrastructure.Identity;
using ThaiX.Infrastructure.Security;
using ThaiX.Presentation.Localization;
using static ThaiX.Presentation.Resources.ResourceKeys;
using OidPermissions = OpenIddict.Abstractions.OpenIddictConstants.Permissions;
using OidScopes = OpenIddict.Abstractions.OpenIddictConstants.Scopes;

namespace ThaiX.Presentation.Authentication;

public static class OAuthEndpoints
{
    private const int MaxRegisteredOAuthClients = 25;
    public const string CookieScheme = "ThaiX.OAuth";

    public static void MapOAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/connect/register", RegisterClientAsync)
            .AllowAnonymous()
            .RequireRateLimiting("OAuthClientRegistration")
            .ExcludeFromDescription();

        endpoints.MapPost("/connect/token", ExchangeTokenAsync)
            .AllowAnonymous()
            .ExcludeFromDescription();

        endpoints.MapGet("/connect/authorize", AuthorizeAsync)
            .AllowAnonymous()
            .ExcludeFromDescription();

        endpoints.MapPost("/connect/authorize", AuthorizeAsync)
            .AllowAnonymous()
            .ExcludeFromDescription();

        endpoints.MapGet("/oauth/login", LoginPageAsync)
            .AllowAnonymous()
            .ExcludeFromDescription();

        endpoints.MapPost("/oauth/login", LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting("OAuthLogin")
            .ExcludeFromDescription();

        endpoints.MapPost("/oauth/login-2fa", LoginTwoFactorAsync)
            .AllowAnonymous()
            .RequireRateLimiting("OAuthLogin")
            .ExcludeFromDescription();

        endpoints.MapPost("/oauth/login-recovery", LoginRecoveryCodeAsync)
            .AllowAnonymous()
            .RequireRateLimiting("OAuthLogin")
            .ExcludeFromDescription();

        endpoints.MapGet("/.well-known/oauth-authorization-server", GetAuthorizationServerMetadata)
            .AllowAnonymous()
            .ExcludeFromDescription();

        endpoints.MapGet("/.well-known/oauth-protected-resource", GetProtectedResourceMetadata)
            .AllowAnonymous()
            .ExcludeFromDescription();

        endpoints.MapGet("/.well-known/oauth-protected-resource/mcp", GetProtectedResourceMetadata)
            .AllowAnonymous()
            .ExcludeFromDescription();
    }

    private static async Task<IResult> RegisterClientAsync(
        ClientRegistrationRequest request,
        IOpenIddictApplicationManager applicationManager,
        CancellationToken cancellationToken)
    {
        if (!IsValidRegistration(request))
        {
            return Results.BadRequest(new { error = "invalid_client_metadata" });
        }

        if (await applicationManager.CountAsync(cancellationToken) >= MaxRegisteredOAuthClients)
        {
            return Results.Json(
                new { error = "registration_limit_reached" },
                statusCode: StatusCodes.Status429TooManyRequests);
        }

        var clientId = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(
            RandomNumberGenerator.GetBytes(32));

        var descriptor = new OpenIddictApplicationDescriptor
        {
            ClientId = clientId,
            ClientType = OpenIddictConstants.ClientTypes.Public,
            ConsentType = OpenIddictConstants.ConsentTypes.Explicit,
            DisplayName = string.IsNullOrWhiteSpace(request.ClientName)
                ? "ChatGPT MCP client"
                : request.ClientName.Trim()
        };

        foreach (var redirectUri in request.RedirectUris!)
        {
            descriptor.RedirectUris.Add(new Uri(redirectUri, UriKind.Absolute));
        }

        descriptor.Permissions.Add(OidPermissions.Endpoints.Authorization);
        descriptor.Permissions.Add(OidPermissions.Endpoints.Token);
        descriptor.Permissions.Add(OidPermissions.Endpoints.Revocation);
        descriptor.Permissions.Add(OidPermissions.GrantTypes.AuthorizationCode);
        descriptor.Permissions.Add(OidPermissions.GrantTypes.RefreshToken);
        descriptor.Permissions.Add(OidPermissions.ResponseTypes.Code);
        descriptor.Permissions.Add(OidPermissions.Prefixes.Scope + Permissions.AiMarketRead);
        descriptor.Requirements.Add(OpenIddictConstants.Requirements.Features.ProofKeyForCodeExchange);

        await applicationManager.CreateAsync(descriptor, cancellationToken);

        return Results.Json(new
        {
            client_id = clientId,
            client_id_issued_at = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            redirect_uris = request.RedirectUris,
            token_endpoint_auth_method = OpenIddictConstants.ClientAuthenticationMethods.None,
            grant_types = request.GrantTypes is { Length: > 0 }
                ? request.GrantTypes
                : new[] { OpenIddictConstants.GrantTypes.AuthorizationCode, OpenIddictConstants.GrantTypes.RefreshToken },
            response_types = new[] { OpenIddictConstants.ResponseTypes.Code },
            scope = string.IsNullOrWhiteSpace(request.Scope)
                ? $"{Permissions.AiMarketRead} {OidScopes.OfflineAccess}"
                : request.Scope
        }, statusCode: StatusCodes.Status201Created);
    }

    private static bool IsValidRegistration(ClientRegistrationRequest request)
    {
        if (request.RedirectUris is not { Length: > 0 and <= 5 } ||
            request.RedirectUris.Distinct(StringComparer.Ordinal).Count() != request.RedirectUris.Length)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(request.TokenEndpointAuthMethod) &&
            !string.Equals(request.TokenEndpointAuthMethod, OpenIddictConstants.ClientAuthenticationMethods.None, StringComparison.Ordinal))
        {
            return false;
        }

        if (request.GrantTypes is { Length: > 0 } &&
            (!request.GrantTypes.Contains(OpenIddictConstants.GrantTypes.AuthorizationCode, StringComparer.Ordinal) ||
             request.GrantTypes.Any(grantType =>
                 grantType != OpenIddictConstants.GrantTypes.AuthorizationCode &&
                 grantType != OpenIddictConstants.GrantTypes.RefreshToken)))
        {
            return false;
        }

        if (request.ResponseTypes is { Length: > 0 } &&
            (request.ResponseTypes.Length != 1 ||
             !string.Equals(request.ResponseTypes[0], OpenIddictConstants.ResponseTypes.Code, StringComparison.Ordinal)))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(request.Scope))
        {
            var requestedScopes = request.Scope.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (!requestedScopes.Contains(Permissions.AiMarketRead, StringComparer.Ordinal) ||
                requestedScopes.Any(scope =>
                    scope != Permissions.AiMarketRead && scope != OidScopes.OfflineAccess))
            {
                return false;
            }
        }

        return request.RedirectUris.All(IsAllowedChatGptRedirectUri) &&
            (string.IsNullOrWhiteSpace(request.ClientName) || request.ClientName.Length <= 128);
    }

    private static bool IsAllowedChatGptRedirectUri(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps ||
            !string.Equals(uri.Host, "chatgpt.com", StringComparison.OrdinalIgnoreCase) ||
            !uri.IsDefaultPort ||
            !string.IsNullOrEmpty(uri.UserInfo) ||
            !string.IsNullOrEmpty(uri.Query) ||
            !string.IsNullOrEmpty(uri.Fragment))
        {
            return false;
        }

        if (uri.AbsolutePath == "/connector_platform_oauth_redirect")
        {
            return true;
        }

        const string callbackPrefix = "/connector/oauth/";
        if (!uri.AbsolutePath.StartsWith(callbackPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        var callbackId = uri.AbsolutePath[callbackPrefix.Length..];
        return callbackId.Length is >= 1 and <= 128 &&
            callbackId.All(character =>
                char.IsAsciiLetterOrDigit(character) ||
                character is '-' or '_');
    }

    private static async Task<IResult> ExchangeTokenAsync(
        HttpContext context,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IIdentityUserService identityUserService,
        IOpenIddictAuthorizationManager authorizationManager,
        CancellationToken cancellationToken)
    {
        var request = context.GetOpenIddictServerRequest();
        if (request is null ||
            (!request.IsAuthorizationCodeGrantType() && !request.IsRefreshTokenGrantType()))
        {
            return Results.BadRequest();
        }

        var authentication = await context.AuthenticateAsync(
            OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        if (!authentication.Succeeded || authentication.Principal is null)
        {
            return CreateOAuthErrorResult(OpenIddictConstants.Errors.InvalidGrant);
        }

        var principal = authentication.Principal;
        var subject = principal.FindFirst(OpenIddictConstants.Claims.Subject)?.Value;
        if (!Guid.TryParse(subject, out var userId))
        {
            return CreateOAuthErrorResult(OpenIddictConstants.Errors.InvalidGrant);
        }

        var user = await userManager.FindByIdAsync(userId.ToString());
        var canSignIn = user is not null &&
            user.EmailConfirmed &&
            !await userManager.IsLockedOutAsync(user) &&
            await signInManager.CanSignInAsync(user);

        var permissions = canSignIn
            ? await identityUserService.GetUserPermissionsAsync(userId, cancellationToken)
            : Array.Empty<string>();

        if (!canSignIn ||
            !permissions.Contains(Permissions.AiMarketRead, StringComparer.Ordinal))
        {
            await authorizationManager.RevokeAsync(
                subject,
                request.ClientId,
                status: null,
                type: null,
                cancellationToken);

            return CreateOAuthErrorResult(OpenIddictConstants.Errors.InvalidGrant);
        }

        return Results.SignIn(
            principal,
            authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private static IResult CreateOAuthErrorResult(string error)
    {
        var properties = new AuthenticationProperties(new Dictionary<string, string?>
        {
            [OpenIddictServerAspNetCoreConstants.Properties.Error] = error
        });

        return Results.Forbid(
            properties,
            [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);
    }

    private static async Task<IResult> AuthorizeAsync(
        HttpContext context,
        IAntiforgery antiforgery,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IIdentityUserService identityUserService,
        IOpenIddictApplicationManager applicationManager,
        IOptions<OAuthServerOptions> options,
        CancellationToken cancellationToken)
    {
        var request = context.GetOpenIddictServerRequest();
        if (request is null ||
            !request.GetResources().Contains(options.Value.Resource, StringComparer.Ordinal) ||
            !request.GetScopes().Contains(Permissions.AiMarketRead, StringComparer.Ordinal) ||
            request.GetScopes().Any(scope => scope != Permissions.AiMarketRead && scope != OidScopes.OfflineAccess))
        {
            return Results.BadRequest(new { error = OpenIddictConstants.Errors.InvalidTarget });
        }

        var returnUrl = await GetAuthorizeReturnUrlAsync(context, cancellationToken);
        if (returnUrl is null)
        {
            return Results.BadRequest();
        }

        var authentication = await context.AuthenticateAsync(CookieScheme);
        if (!authentication.Succeeded || authentication.Principal is null)
        {
            return Results.Redirect($"/oauth/login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        }

        var subject = authentication.Principal.FindFirst(OpenIddictConstants.Claims.Subject)?.Value
            ?? authentication.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(subject, out var userId))
        {
            await context.SignOutAsync(CookieScheme);
            return Results.Redirect($"/oauth/login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        }

        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null ||
            !user.EmailConfirmed ||
            await userManager.IsLockedOutAsync(user) ||
            !await signInManager.CanSignInAsync(user))
        {
            await context.SignOutAsync(CookieScheme);
            return Results.Redirect($"/oauth/login?returnUrl={Uri.EscapeDataString(returnUrl)}");
        }

        var userPermissions = await identityUserService.GetUserPermissionsAsync(userId, cancellationToken);
        if (!userPermissions.Contains(Permissions.AiMarketRead, StringComparer.Ordinal))
        {
            return CreateOAuthErrorResult(OpenIddictConstants.Errors.AccessDenied);
        }

        var client = await applicationManager.FindByClientIdAsync(request.ClientId!, cancellationToken);
        var clientName = client is null
            ? "ChatGPT"
            : await applicationManager.GetDisplayNameAsync(client, cancellationToken) ?? "ChatGPT";

        if (HttpMethods.IsGet(context.Request.Method))
        {
            var tokens = antiforgery.GetAndStoreTokens(context);
            return Results.Content(
                BuildConsentPage(returnUrl, tokens.RequestToken!, clientName),
                "text/html; charset=utf-8");
        }

        try
        {
            await antiforgery.ValidateRequestAsync(context);
        }
        catch (AntiforgeryValidationException)
        {
            return Results.BadRequest();
        }

        var form = await context.Request.ReadFormAsync(cancellationToken);
        if (!string.Equals(form["consent"], "allow", StringComparison.Ordinal))
        {
            var properties = new AuthenticationProperties(new Dictionary<string, string?>
            {
                [OpenIddictServerAspNetCoreConstants.Properties.Error] = OpenIddictConstants.Errors.AccessDenied
            });
            return Results.Forbid(properties, [OpenIddictServerAspNetCoreDefaults.AuthenticationScheme]);
        }

        var identity = new ClaimsIdentity(OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
        identity.AddClaim(new Claim(OpenIddictConstants.Claims.Subject, user.Id.ToString()));
        identity.AddClaim(new Claim(
            ClaimTypeConstants.Permission,
            Permissions.AiMarketRead));

        var principal = new ClaimsPrincipal(identity);
        principal.SetScopes(request.GetScopes());
        principal.SetResources(options.Value.Resource);
        principal.SetDestinations(static claim => claim.Type switch
        {
            OpenIddictConstants.Claims.Subject => [OpenIddictConstants.Destinations.AccessToken],
            ClaimTypeConstants.Permission => [OpenIddictConstants.Destinations.AccessToken],
            _ => []
        });

        return Results.SignIn(
            principal,
            authenticationScheme: OpenIddictServerAspNetCoreDefaults.AuthenticationScheme);
    }

    private static async Task<string?> GetAuthorizeReturnUrlAsync(
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (HttpMethods.IsGet(context.Request.Method))
        {
            return ValidateReturnUrl(context.Request.PathBase + context.Request.Path + context.Request.QueryString);
        }

        if (!context.Request.HasFormContentType)
        {
            return null;
        }

        var form = await context.Request.ReadFormAsync(cancellationToken);
        var existingUrl = context.Request.PathBase + context.Request.Path + context.Request.QueryString;
        var values = form
            .Where(item => item.Key is not "__RequestVerificationToken" and not "consent")
            .ToDictionary(
                item => item.Key,
                item => (string?)item.Value.ToString(),
                StringComparer.Ordinal);

        return ValidateReturnUrl(values.Count == 0
            ? existingUrl
            : QueryHelpers.AddQueryString(existingUrl, values));
    }

    private static string? ValidateReturnUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) ||
            value.StartsWith("//", StringComparison.Ordinal) ||
            value.Contains('\\') ||
            value.Contains("://", StringComparison.Ordinal))
        {
            return null;
        }

        var queryIndex = value.IndexOf('?');
        var path = queryIndex >= 0 ? value[..queryIndex] : value;
        return string.Equals(path, "/connect/authorize", StringComparison.Ordinal)
            ? value
            : null;
    }

    private static IResult LoginPageAsync(
        HttpContext context,
        IAntiforgery antiforgery)
    {
        var returnUrl = ValidateReturnUrl(context.Request.Query["returnUrl"]);
        if (returnUrl is null)
        {
            return Results.BadRequest();
        }

        var tokens = antiforgery.GetAndStoreTokens(context);
        return Results.Content(
            BuildLoginPage(returnUrl, tokens.RequestToken!),
            "text/html; charset=utf-8");
    }

    private static async Task<IResult> LoginAsync(
        HttpContext context,
        IAntiforgery antiforgery,
        ThaiX.Application.Common.Interfaces.IAuthenticationService authenticationService,
        JwtTokenService jwtTokenService,
        IStringLocalizer<SharedResource> localizer,
        CancellationToken cancellationToken)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(context);
        }
        catch (AntiforgeryValidationException)
        {
            return Results.BadRequest();
        }

        var form = await context.Request.ReadFormAsync(cancellationToken);
        var returnUrl = ValidateReturnUrl(form["returnUrl"]);
        if (returnUrl is null)
        {
            return Results.BadRequest();
        }

        try
        {
            var result = await authenticationService.AuthenticateUserAsync(
                form["username"].ToString(),
                form["password"].ToString(),
                rememberMe: false,
                cancellationToken);

            if (result.RequiresTwoFactor && !string.IsNullOrWhiteSpace(result.TwoFactorSessionToken))
            {
                var tokens = antiforgery.GetAndStoreTokens(context);
                return Results.Content(
                    BuildTwoFactorPage(returnUrl, result.TwoFactorSessionToken, tokens.RequestToken!),
                    "text/html; charset=utf-8");
            }

            if (result.Token is null)
            {
                return Results.Content(
                    BuildLoginPage(returnUrl, antiforgery.GetAndStoreTokens(context).RequestToken!, localizer[Error.InvalidCredentials]),
                    "text/html; charset=utf-8",
                    statusCode: StatusCodes.Status401Unauthorized);
            }

            await SignInOAuthCookieAsync(context, jwtTokenService, result.Token.AccessToken);
            return Results.Redirect(returnUrl);
        }
        catch (OperationFailedException)
        {
            return Results.Content(
                BuildLoginPage(returnUrl, antiforgery.GetAndStoreTokens(context).RequestToken!, localizer[Error.InvalidCredentials]),
                "text/html; charset=utf-8",
                statusCode: StatusCodes.Status401Unauthorized);
        }
    }

    private static async Task<IResult> LoginTwoFactorAsync(
        HttpContext context,
        IAntiforgery antiforgery,
        ThaiX.Application.Common.Interfaces.IAuthenticationService authenticationService,
        JwtTokenService jwtTokenService,
        IStringLocalizer<SharedResource> localizer,
        CancellationToken cancellationToken)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(context);
        }
        catch (AntiforgeryValidationException)
        {
            return Results.BadRequest();
        }

        var form = await context.Request.ReadFormAsync(cancellationToken);
        var returnUrl = ValidateReturnUrl(form["returnUrl"]);
        var sessionToken = form["twoFactorSessionToken"].ToString();
        var code = form["code"].ToString();
        if (returnUrl is null || string.IsNullOrWhiteSpace(sessionToken) || string.IsNullOrWhiteSpace(code))
        {
            return Results.BadRequest();
        }

        try
        {
            var result = await authenticationService.AuthenticateWithTwoFactorAsync(
                sessionToken,
                code,
                cancellationToken);

            await SignInOAuthCookieAsync(context, jwtTokenService, result.AccessToken);
            return Results.Redirect(returnUrl);
        }
        catch (OperationFailedException)
        {
            return Results.Content(
                BuildTwoFactorPage(returnUrl, sessionToken, antiforgery.GetAndStoreTokens(context).RequestToken!, localizer[Error.TwoFactorCodeInvalid]),
                "text/html; charset=utf-8",
                statusCode: StatusCodes.Status401Unauthorized);
        }
    }

    private static async Task<IResult> LoginRecoveryCodeAsync(
        HttpContext context,
        IAntiforgery antiforgery,
        ThaiX.Application.Common.Interfaces.IAuthenticationService authenticationService,
        JwtTokenService jwtTokenService,
        IStringLocalizer<SharedResource> localizer,
        CancellationToken cancellationToken)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(context);
        }
        catch (AntiforgeryValidationException)
        {
            return Results.BadRequest();
        }

        var form = await context.Request.ReadFormAsync(cancellationToken);
        var returnUrl = ValidateReturnUrl(form["returnUrl"]);
        var sessionToken = form["twoFactorSessionToken"].ToString();
        var recoveryCode = form["recoveryCode"].ToString();
        if (returnUrl is null || string.IsNullOrWhiteSpace(sessionToken) || string.IsNullOrWhiteSpace(recoveryCode))
        {
            return Results.BadRequest();
        }

        try
        {
            var result = await authenticationService.AuthenticateWithRecoveryCodeAsync(
                sessionToken,
                recoveryCode,
                cancellationToken);

            await SignInOAuthCookieAsync(context, jwtTokenService, result.AccessToken);
            return Results.Redirect(returnUrl);
        }
        catch (OperationFailedException)
        {
            return Results.Content(
                BuildTwoFactorPage(returnUrl, sessionToken, antiforgery.GetAndStoreTokens(context).RequestToken!, localizer[Error.TwoFactorCodeInvalid]),
                "text/html; charset=utf-8",
                statusCode: StatusCodes.Status401Unauthorized);
        }
    }

    private static async Task SignInOAuthCookieAsync(
        HttpContext context,
        JwtTokenService jwtTokenService,
        string accessToken)
    {
        var principal = jwtTokenService.ValidateToken(accessToken);
        if (principal is null || principal.FindFirst("actor_type")?.Value != "user")
        {
            throw new InvalidOperationException("The authenticated user token could not be validated.");
        }

        await context.SignInAsync(
            CookieScheme,
            principal,
            new AuthenticationProperties
            {
                IsPersistent = false,
                ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(15),
                AllowRefresh = true
            });
    }

    private static IResult GetAuthorizationServerMetadata(IOptions<OAuthServerOptions> options)
    {
        var issuer = options.Value.Issuer.TrimEnd('/') + "/";
        return Results.Json(new
        {
            issuer,
            authorization_endpoint = issuer + "connect/authorize",
            token_endpoint = issuer + "connect/token",
            revocation_endpoint = issuer + "connect/revoke",
            registration_endpoint = issuer + "connect/register",
            response_types_supported = new[] { OpenIddictConstants.ResponseTypes.Code },
            grant_types_supported = new[]
            {
                OpenIddictConstants.GrantTypes.AuthorizationCode,
                OpenIddictConstants.GrantTypes.RefreshToken
            },
            code_challenge_methods_supported = new[] { OpenIddictConstants.CodeChallengeMethods.Sha256 },
            token_endpoint_auth_methods_supported = new[] { OpenIddictConstants.ClientAuthenticationMethods.None },
            revocation_endpoint_auth_methods_supported = new[] { OpenIddictConstants.ClientAuthenticationMethods.None },
            scopes_supported = new[] { Permissions.AiMarketRead, OidScopes.OfflineAccess },
            authorization_response_iss_parameter_supported = true
        });
    }

    private static IResult GetProtectedResourceMetadata(IOptions<OAuthServerOptions> options)
    {
        var issuer = options.Value.Issuer.TrimEnd('/') + "/";
        return Results.Json(new
        {
            resource = options.Value.Resource,
            authorization_servers = new[] { issuer },
            scopes_supported = new[] { Permissions.AiMarketRead },
            bearer_methods_supported = new[] { "header" },
            resource_documentation = issuer + "api.md"
        });
    }

    private static string BuildLoginPage(string returnUrl, string antiforgeryToken, string? error = null)
    {
        var encodedReturnUrl = HtmlEncoder.Default.Encode(returnUrl);
        var encodedToken = HtmlEncoder.Default.Encode(antiforgeryToken);
        var encodedError = string.IsNullOrWhiteSpace(error) ? string.Empty :
            $"<p role=\"alert\">{HtmlEncoder.Default.Encode(error)}</p>";

        return $$"""
            <!doctype html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Sign in to ThaiX</title></head>
            <body>
              <main>
                <h1>Sign in to ThaiX</h1>
                {{encodedError}}
                <form method="post" action="/oauth/login">
                  <input type="hidden" name="__RequestVerificationToken" value="{{encodedToken}}">
                  <input type="hidden" name="returnUrl" value="{{encodedReturnUrl}}">
                  <label for="username">Email or username</label>
                  <input id="username" name="username" autocomplete="username" required>
                  <label for="password">Password</label>
                  <input id="password" name="password" type="password" autocomplete="current-password" required>
                  <button type="submit">Sign in</button>
                </form>
              </main>
            </body>
            </html>
            """;
    }

    private static string BuildTwoFactorPage(
        string returnUrl,
        string sessionToken,
        string antiforgeryToken,
        string? error = null)
    {
        var encodedReturnUrl = HtmlEncoder.Default.Encode(returnUrl);
        var encodedSessionToken = HtmlEncoder.Default.Encode(sessionToken);
        var encodedToken = HtmlEncoder.Default.Encode(antiforgeryToken);
        var encodedError = string.IsNullOrWhiteSpace(error) ? string.Empty :
            $"<p role=\"alert\">{HtmlEncoder.Default.Encode(error)}</p>";

        return $$"""
            <!doctype html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Two-factor authentication</title></head>
            <body>
              <main>
                <h1>Two-factor authentication</h1>
                {{encodedError}}
                <form method="post" action="/oauth/login-2fa">
                  <input type="hidden" name="__RequestVerificationToken" value="{{encodedToken}}">
                  <input type="hidden" name="returnUrl" value="{{encodedReturnUrl}}">
                  <input type="hidden" name="twoFactorSessionToken" value="{{encodedSessionToken}}">
                  <label for="code">Authenticator code</label>
                  <input id="code" name="code" inputmode="numeric" autocomplete="one-time-code" required>
                  <button type="submit">Verify</button>
                </form>
                <form method="post" action="/oauth/login-recovery">
                  <input type="hidden" name="__RequestVerificationToken" value="{{encodedToken}}">
                  <input type="hidden" name="returnUrl" value="{{encodedReturnUrl}}">
                  <input type="hidden" name="twoFactorSessionToken" value="{{encodedSessionToken}}">
                  <label for="recoveryCode">Recovery code</label>
                  <input id="recoveryCode" name="recoveryCode" autocomplete="off">
                  <button type="submit">Use recovery code</button>
                </form>
              </main>
            </body>
            </html>
            """;
    }

    private static string BuildConsentPage(string returnUrl, string antiforgeryToken, string clientName)
    {
        var encodedReturnUrl = HtmlEncoder.Default.Encode(returnUrl);
        var encodedToken = HtmlEncoder.Default.Encode(antiforgeryToken);
        var encodedClientName = HtmlEncoder.Default.Encode(clientName);

        return $$"""
            <!doctype html>
            <html lang="en">
            <head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Authorize ThaiX market access</title></head>
            <body>
              <main>
                <h1>Authorize {{encodedClientName}}</h1>
                <p>This client requests read-only access to ThaiX market analysis and may refresh this authorization while the grant remains active.</p>
                <p>Permission: {{Permissions.AiMarketRead}}</p>
                <form method="post" action="{{encodedReturnUrl}}">
                  <input type="hidden" name="__RequestVerificationToken" value="{{encodedToken}}">
                  <button type="submit" name="consent" value="allow">Allow</button>
                  <button type="submit" name="consent" value="deny">Deny</button>
                </form>
              </main>
            </body>
            </html>
            """;
    }

    private sealed record ClientRegistrationRequest(
        [property: JsonPropertyName("client_name")] string? ClientName,
        [property: JsonPropertyName("redirect_uris")] string[]? RedirectUris,
        [property: JsonPropertyName("token_endpoint_auth_method")] string? TokenEndpointAuthMethod,
        [property: JsonPropertyName("grant_types")] string[]? GrantTypes,
        [property: JsonPropertyName("response_types")] string[]? ResponseTypes,
        [property: JsonPropertyName("scope")] string? Scope);
}
