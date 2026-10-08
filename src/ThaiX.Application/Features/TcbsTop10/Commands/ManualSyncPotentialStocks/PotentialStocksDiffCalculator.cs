using ThaiX.Application.Common.Interfaces;
using ThaiX.Domain.Aggregates.TcbsTop10;

namespace ThaiX.Application.Features.TcbsTop10.Commands.ManualSyncPotentialStocks;

internal sealed record PotentialStocksDiff(
    IReadOnlyList<string> AddedTickers,
    IReadOnlyList<string> RemovedTickers)
{
    public bool Unchanged => AddedTickers.Count == 0 && RemovedTickers.Count == 0;
}

internal static class PotentialStocksDiffCalculator
{
    public static PotentialStocksDiff Calculate(
        IReadOnlyCollection<TcbsPotentialStockEntry> fetched,
        IEnumerable<TcbsTop10Portfolio> history)
    {
        var current = TcbsTop10Portfolio.DeriveCurrentHoldings(history, int.MaxValue)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var fetchedTickers = fetched.Select(x => x.Ticker)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return new PotentialStocksDiff(
            fetchedTickers.Where(t => !current.Contains(t))
                .OrderBy(t => t, StringComparer.Ordinal).ToArray(),
            current.Where(t => !fetchedTickers.Contains(t))
                .OrderBy(t => t, StringComparer.Ordinal).ToArray());
    }
}
