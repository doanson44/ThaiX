# ThaiX Market MCP

## Endpoint

- Transport: MCP Streamable HTTP, stateless.
- Route: `/mcp`.
- Tool: `analyze_market_symbol`.
- Supported market types: `Stock`, `Crypto`, `CryptoSpot`.
- The tool delegates to the existing `GetTradeSuggestionQuery` pipeline. It returns the latest available OHLCV candle and technical analysis, not a live bid/ask quote. It does not accept caller-supplied indicator or signal values and does not expose mutation tools.

The MCP client and model do not browse the public web or call market-data vendors directly. ThaiX's configured backend market-data providers may still call their upstream services as part of the existing data pipeline.
- Tool metadata advertises the `AiMarket.Read` OAuth scope. Tool calls enforce the same ThaiX permission through the existing authorization policy.

## Authentication modes

When `OAuth:Enabled` is false or unset, `/mcp` retains the existing JWT Bearer permission policy for internal agents.

When `OAuth:Enabled=true`, ThaiX enables an OpenIddict authorization server for hosted MCP clients:

- Authorization Code flow with mandatory PKCE S256.
- Public clients registered through `POST /connect/register`; no client secret is issued. Registration is limited to 25 clients and rate-limited to 5 registrations per source IP per hour.
- Redirect URI allowlist is restricted to HTTPS ChatGPT callback URLs on `chatgpt.com`.
- Interactive ThaiX login reuses the existing password, authenticator 2FA, and recovery-code authentication service.
- An explicit consent screen grants only `AiMarket.Read`.
- Access tokens are audience-bound to the configured MCP resource. Authorization-code and refresh-token exchanges re-check the user's current account state and effective `AiMarket.Read` permission; the client's authorization grant is revoked if access is no longer allowed.
- MariaDB stores OpenIddict collection properties as JSON text. MariaDB-specific stores deserialize and match redirect/resource collections in memory; the 25-client cap bounds this lookup workload.
- OAuth resource metadata: `/.well-known/oauth-protected-resource/mcp`.
- Authorization server metadata: `/.well-known/oauth-authorization-server`.
- Token revocation endpoint: `/connect/revoke`.
- MCP tool errors include `_meta["mcp/www_authenticate"]`; missing HTTP bearer credentials also receive a `WWW-Authenticate` resource-metadata challenge when the HTTP layer returns 401.

## OAuth configuration

Set these values through deployment secrets/environment variables. Do not commit certificate passwords or private keys.

| Setting | Requirement |
| --- | --- |
| `OAuth:Enabled` | Set to `true` only after the OpenIddict EF migration has been generated and applied |
| `OAuth:Issuer` | Canonical HTTPS origin, e.g. `https://api.example.com/` |
| `OAuth:Resource` | Exact HTTPS resource URI, e.g. `https://api.example.com/mcp` |
| `OAuth:SigningCertificatePath` | Production PFX path for token signing |
| `OAuth:SigningCertificatePassword` | Secret-store value for the signing PFX |
| `OAuth:EncryptionCertificatePath` | Production PFX path for token encryption |
| `OAuth:EncryptionCertificatePassword` | Secret-store value for the encryption PFX |
| `OAuth:DataProtectionCertificatePath` | Production PFX path used to protect the ASP.NET Core Data Protection key ring |
| `OAuth:DataProtectionCertificatePassword` | Secret-store value for the Data Protection PFX |
| `OAuth:AccessTokenLifetimeMinutes` | Optional, defaults to 10; allowed range 1-60 |
| `OAuth:RefreshTokenLifetimeDays` | Optional, defaults to 30; allowed range 1-90 |

Development uses OpenIddict development certificates and a request-scoped secure-cookie policy suitable for localhost. Production startup fails when signing, encryption, or Data Protection certificate configuration is missing or invalid. The Data Protection key ring is encrypted with its dedicated certificate and persisted in the shared application database through EF Core.

## Persistence and rollout gate

OpenIddict EF Core persistence is registered in `ApplicationDbContext`. The EF model now includes the OpenIddict entities, but the EF migration has **not yet been generated**. Keep `OAuth:Enabled=false` until the migration is created using the repository's pinned .NET SDK and EF Core CLI, reviewed, committed, and applied by the normal ThaiX migration process.

The current OpenIddict EF Core package is a prerelease selected for EF Core 11 compatibility. Re-evaluate the package version when a stable EF Core 11-compatible release is available.

## Security constraints

- Do not make `/mcp` anonymous as a data-access bypass. In OAuth mode, the MCP transport allows protocol discovery, but every protected tool call performs a server-side permission check.
- Do not grant `BotCommand.Execute` or broad administrative permissions to market clients.
- The existing `/api/token/client-credentials` endpoint remains a ThaiX-specific M2M flow; it is not the ChatGPT OAuth flow.
- OAuth registration is rate-limited and rejects non-ChatGPT redirect URI hosts. Review this allowlist if ChatGPT changes its callback contract.
- Keep OAuth signing, encryption, and Data Protection certificates private and rotate them through deployment operations. The Data Protection key ring is stored in MariaDB and shared by all application instances.
