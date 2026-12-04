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
    [Description("Analyze a stock or cryptocurrency symbol using ThaiX market data providers and its existing trading analysis engine. This tool is read-only. Market type values: Stock, Crypto, CryptoSpot. Timeframes include Min1, Min5, Min15, Min30, Min60, Hour4, Hour8, Day1, Week1, Month1.")]
    public async Task<string> AnalyzeMarketSymbolAsync(
        [Description("Trading symbol, for example BTCUSDT or VNM.")] string symbol,
        [Description("One of Stock, Crypto, or CryptoSpot.")] string marketType,
        [Description("Supported ThaiX timeframe, for example Min15 or Day1.")] string timeframe,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<MarketType>(marketType, true, out var parsedMarketType) ||
            !Enum.IsDefined(parsedMarketType))
        {
            throw new ArgumentException("Unsupported market type.", nameof(marketType));
        }

        var result = await mediator.Send(new GetTradeSuggestionQuery
        {
            Symbol = symbol,
            MarketType = parsedMarketType,
            Timeframe = timeframe,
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
