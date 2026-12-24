# ThaiX Market Data MCP Plugin

## Purpose

Expose ThaiX public market-data and research queries to ChatGPT and other MCP clients.
The first release is read-only and uses the official Model Context Protocol C# SDK over
Streamable HTTP at `/mcp`.

## Exposed tools

| Tool | Data |
|---|---|
| `get_market_overview` | VIX, VNINDEX, Bitcoin, and gold analysis snapshot |
| `get_vietnam_market_indices` | VNINDEX, HNX, UPCOM, VN30, and VN30F1M changes |
| `get_vn_index_technical_analysis` | VNINDEX OHLC, EMA, RSI, ATR, trend, momentum, setup, and history |
| `get_volatility_index` | VIX value, history, momentum, percentile, and regime |
| `get_cryptocurrency_prices` | CafeF cryptocurrency prices, market cap, volume, and changes |
| `get_commodity_prices` | Commodity prices |
| `get_currency_rates` | Currency exchange rates |
| `get_mexc_spot_market_ranking` | Top MEXC USDT spot markets by ThaiX CompositeScore (maximum 50) |
| `get_mexc_contract_ticker` | One MEXC perpetual-contract ticker |
| `get_mexc_spot_ticker` | One MEXC spot-market 24-hour ticker |

All tools dispatch existing Application queries through MediatR. No market-data provider or business
logic is duplicated in the MCP adapter.

## Security boundary

The initial MCP surface is intentionally anonymous and read-only. It exposes only data for which
the existing Presentation endpoint is explicitly configured with `AllowAnonymous()`. It does not
expose portfolio, watchlist, account, trading, write, or other permission-protected operations.

The endpoint applies a per-IP fixed-window limit of 60 HTTP requests per minute. Tool annotations
mark the tools read-only and open-world because they query external market-data providers.

Do not add permission-protected market data tools to this anonymous surface. If authenticated
stock-level research or account-specific data is required, implement the MCP OAuth 2.1 authorization
contract and map validated OAuth scopes to ThaiX permissions before exposing those queries.

## Host and origin protection

The production API host for this deployment is `thaix.duckdns.org`. The MCP endpoint URL is:

`https://thaix.duckdns.org/mcp`

The MCP endpoint rejects requests unless the request host is present in `Mcp:AllowedHosts`.
Development defaults to `localhost` and `127.0.0.1`. Configure the production host in the
mounted `/srv/thaix/appsettings.Production.json` file (or the equivalent environment variable
`Mcp__AllowedHosts__0`). Do not use a wildcard:

```json
{
  "Mcp": {
    "AllowedHosts": ["thaix.duckdns.org"],
    "AllowedOrigins": []
  }
}
```

Requests that include an `Origin` header are rejected unless that exact origin is listed in
`Mcp:AllowedOrigins`. The development defaults include the local MCP Inspector origins.
Server-to-server ChatGPT requests normally do not need a browser origin allowlist.

## Local testing

1. Start the Presentation application using the repository-pinned .NET SDK.
2. Connect MCP Inspector to `http://localhost:<port>/mcp`.
3. List tools and call each tool with valid and invalid symbols.
4. Verify that upstream failures remain tool errors and that cancellation is propagated.
5. Verify rate limiting and production HTTPS / host filtering at the deployment proxy.

## ChatGPT connection

1. Deploy ThaiX Presentation behind the HTTPS host `thaix.duckdns.org`.
2. Open ChatGPT's MCP connector setup and add a custom MCP server.
3. Set the server URL to `https://thaix.duckdns.org/mcp`.
4. Select no authentication for this public read-only release.
5. Create the connector, inspect the discovered tools, install it, and test direct and indirect prompts.

The public MCP connection is suitable only while every exposed tool remains non-sensitive and
read-only. Reassess authentication before adding new tools.
