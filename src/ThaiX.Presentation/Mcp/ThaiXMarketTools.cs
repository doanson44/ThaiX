using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Nodes;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using ThaiX.Application.Features.Trading.Queries.GetTradeSuggestion;
using ThaiX.Application.Trading;
using ThaiX.Domain.Common.Constants;
using ThaiX.Presentation.Authentication;

namespace ThaiX.Presentation.Mcp;

[McpServerToolType]
public sealed class ThaiXMarketTools(
    IMediator mediator,
    IAuthorizationService authorizationService,
    IOptions<OAuthServerOptions> oauthOptions)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [McpServerTool(Name = "analyze_market_symbol", ReadOnly = true)]
    [McpMeta("securitySchemes", JsonValue = """[{"type":"oauth2","scopes":["AiMarket.Read"]}]""")]
    [Description("Retrieve the latest available OHLCV candle and analyze a stock or cryptocurrency symbol using ThaiX market data providers and its existing trading analysis engine. The reported price is the latest candle close, not a live bid/ask quote. This tool is read-only. Market type values: Stock, Crypto, CryptoSpot. Stock timeframes: Day1, Week1, Month1 (Week1 and Month1 automatically enable long-term aggregation). Crypto timeframes: Min1, Min5, Min15, Min30, Min60, Hour4, Hour8, Day1, Week1, Month1. CryptoSpot timeframes: Min1, Min5, Min15, Min30, Min60, Hour4, Day1, Week1, Month1.")]
    public async Task<CallToolResult> AnalyzeMarketSymbolAsync(
        ClaimsPrincipal? user,
        [Description("Trading symbol, for example BTCUSDT or VNM.")] string symbol,
        [Description("One of Stock, Crypto, or CryptoSpot.")] string marketType,
        [Description("A timeframe supported by the selected market type.")] string timeframe,
        CancellationToken cancellationToken)
    {
        var principal = user ?? new ClaimsPrincipal(new ClaimsIdentity());
        var authorization = await authorizationService.AuthorizeAsync(
            principal,
            resource: null,
            policyName: Permissions.AiMarketRead);

        if (!authorization.Succeeded)
        {
            return CreateAuthenticationRequiredResult();
        }

        if (!Enum.TryParse<MarketType>(marketType, true, out var parsedMarketType) ||
            !Enum.IsDefined(parsedMarketType))
        {
            return new CallToolResult
            {
                IsError = true,
                Content = [new TextContentBlock { Text = "Unsupported market type." }]
            };
        }

        var useLongTermTimeframe = parsedMarketType == MarketType.Stock &&
            !string.IsNullOrWhiteSpace(timeframe) &&
            (string.Equals(timeframe.Trim(), "Week1", StringComparison.OrdinalIgnoreCase) ||
             string.Equals(timeframe.Trim(), "Month1", StringComparison.OrdinalIgnoreCase));

        var result = await mediator.Send(new GetTradeSuggestionQuery
        {
            Symbol = symbol,
            MarketType = parsedMarketType,
            Timeframe = timeframe,
            UseLongTermTimeframe = useLongTermTimeframe,
            MarketRegime = MarketRegime.RiskOn,
            EventRisk = EventRisk.Low
        }, cancellationToken);

        return new CallToolResult
        {
            IsError = false,
            Content =
            [
                new TextContentBlock
                {
                    Text = JsonSerializer.Serialize(new
                    {
                        symbol,
                        marketType = parsedMarketType.ToString(),
                        timeframe,
                        source = "ThaiX configured market data providers",
                        retrievedAt = DateTimeOffset.UtcNow,
                        dataTimestamp = result.LatestCandleTime,
                        priceSemantics = "Latest candle close; not a live bid/ask quote.",
                        latestCandle = new
                        {
                            time = result.LatestCandleTime,
                            open = result.LatestOpen,
                            high = result.LatestHigh,
                            low = result.LatestLow,
                            close = result.LatestClose,
                            volume = result.LatestVolume
                        },
                        analysis = result
                    }, JsonOptions)
                }
            ]
        };
    }

    private CallToolResult CreateAuthenticationRequiredResult()
    {
        var issuer = oauthOptions.Value.Issuer?.TrimEnd('/');
        var metadataUri = string.IsNullOrWhiteSpace(issuer)
            ? null
            : $"{issuer}/.well-known/oauth-protected-resource/mcp";
        var challenge = metadataUri is null
            ? "Bearer"
            : $"Bearer resource_metadata=\"{metadataUri}\"";

        return new CallToolResult
        {
            IsError = true,
            Content = [new TextContentBlock { Text = "Authentication with AiMarket.Read permission is required." }],
            Meta = new JsonObject
            {
                ["mcp/www_authenticate"] = new JsonArray(JsonValue.Create(challenge))
            }
        };
    }
}
