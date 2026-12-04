# ThaiX Market MCP

## Endpoint

- Transport: MCP Streamable HTTP, stateless.
- Route: `/mcp`.
- Tool: `analyze_market_symbol`.
- Supported market types: `Stock`, `Crypto`, `CryptoSpot`.
- The tool delegates to the existing `GetTradeSuggestionQuery` pipeline. It does not accept caller-supplied indicator or signal values and does not expose mutation tools.

## Authorization

The endpoint requires the `AiMarket.Read` permission and currently authenticates with ThaiX JWT Bearer tokens. Grant only this permission to a dedicated API client; do not grant `BotCommand.Execute` or broad administrative permissions.

The existing `/api/token/client-credentials` endpoint can issue a ThaiX system token for internal agents. Configure that token as a bearer credential in an MCP client that supports static bearer tokens. Keep the token in a secret store and rotate it through the existing API-client management flow.

## ChatGPT OAuth limitation

This change provides a protected MCP transport for internal agents. It does **not** implement the OAuth 2.1 authorization server required for ChatGPT's hosted MCP connection flow. The existing ThaiX client-credentials endpoint is not a substitute for OAuth authorization-code with PKCE. Do not make this endpoint anonymous or publish a shared long-lived token to work around that limitation.

The OAuth authorization server, interactive user consent/login flow, protected-resource metadata, token audience/resource binding, and OpenIddict persistence migration remain a separate security milestone. Any schema migration must be generated with the repository's pinned .NET SDK and EF Core CLI.
