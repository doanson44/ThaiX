using System.ComponentModel;
using System.Text.Json;
using MediatR;
using ModelContextProtocol.Server;
using ThaiX.Application.Features.Trading.Queries.GetTradeSuggestion;
using ThaiX.Application.Trading;

namespace ThaiX.Presentation.Mcp;

[McpServerToolType]
public sealed class ThaiXMarketTools(IMediator mediator)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [McpServerTool(Name = "analyze_market_symbol")]
    [Description("Analyze a stock or cryptocurrency symbol using ThaiX market data providers and its existing trading analysis engine. This tool is read-only. Market type values: Stock, Crypto, CryptoSpot. Stock timeframes: Day1, Week1, Month1 (Week1 and Month1 automatically enable long-term aggregation). Crypto timeframes: Min1, Min5, Min15, Min30, Min60, Hour4, Hour8, Day1, Week1, Month1. CryptoSpot timeframes: Min1, Min5, Min15, Min30, Min60, Hour4, Day1, Week1, Month1.")]
    public async Task<string> AnalyzeMarketSymbolAsync(
        [Description("Trading symbol, for example BTCUSDT or VNM.")] string symbol,
        [Description("One of Stock, Crypto, or CryptoSpot.")] string marketType,
        [Description("A timeframe supported by the selected market type.")] string timeframe,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<MarketType>(marketType, true, out var parsedMarketType) ||
            !Enum.IsDefined(parsedMarketType))
        {
            throw new ArgumentException("Unsupported market type.", nameof(marketType));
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

        return JsonSerializer.Serialize(new
        {
            symbol,
            marketType = parsedMarketType.ToString(),
            timeframe,
            source = "ThaiX configured market data providers",
            retrievedAt = DateTimeOffset.UtcNow,
            analysis = result
        }, JsonOptions);
    }
}
