namespace ThaiX.Application.Features.Trading.Queries.GetTradeSuggestion;

public sealed record TradeSuggestionDto
{
    public required string Trend { get; init; }
    public required string Momentum { get; init; }
    public required string Setup { get; init; }
    public required string Signal { get; init; }

    public decimal? EntryPrice { get; init; }
    public decimal? StopLoss { get; init; }
    public decimal? TakeProfit1 { get; init; }
    public decimal? TakeProfit2 { get; init; }

    public decimal Confidence { get; init; }

    public DateTimeOffset RetrievedAt { get; init; }
    public DateTime? LatestCandleTime { get; init; }
    public decimal? LatestOpen { get; init; }
    public decimal? LatestHigh { get; init; }
    public decimal? LatestLow { get; init; }
    public decimal? LatestClose { get; init; }
    public decimal? LatestVolume { get; init; }

    /// <summary>Highest/lowest price seen across the fetched kline window, not an all-time extreme.</summary>
    public decimal? HistoricalHigh { get; init; }
    public decimal? HistoricalLow { get; init; }
}
