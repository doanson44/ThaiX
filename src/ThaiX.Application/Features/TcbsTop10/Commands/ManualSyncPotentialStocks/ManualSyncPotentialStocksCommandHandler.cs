using MediatR;
using Microsoft.EntityFrameworkCore;
using ThaiX.Application.Common.Interfaces;
using ThaiX.Domain.Aggregates.TcbsTop10;

namespace ThaiX.Application.Features.TcbsTop10.Commands.ManualSyncPotentialStocks;

public sealed class ManualSyncPotentialStocksCommandHandler(
    IApplicationDbContext dbContext,
    ITcbsPotentialStocksParser parser)
    : IRequestHandler<ManualSyncPotentialStocksCommand, ManualSyncPotentialStocksResult>
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    public async Task<ManualSyncPotentialStocksResult> Handle(
        ManualSyncPotentialStocksCommand request,
        CancellationToken cancellationToken)
    {
        var fetched = parser.Parse(request.Html);
        if (fetched.Count == 0)
            throw new InvalidOperationException(
                "The supplied HTML contains no supported TCBS PotentialStocks PDF links.");

        var history = await dbContext.TcbsTop10Portfolios
            .AsNoTracking()
            .Where(p => p.Source == TcbsPortfolioSource.TcbsPotentialStocks)
            .Include(p => p.Tickers)
            .OrderByDescending(p => p.PostedAt)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);

        var current = TcbsTop10Portfolio.DeriveCurrentHoldings(history, int.MaxValue)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var fetchedTickers = fetched.Select(x => x.Ticker)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var added = fetchedTickers.Where(t => !current.Contains(t))
            .OrderBy(t => t, StringComparer.Ordinal).ToArray();
        var removed = current.Where(t => !fetchedTickers.Contains(t))
            .OrderBy(t => t, StringComparer.Ordinal).ToArray();

        if (request.PreviewOnly || (added.Length == 0 && removed.Length == 0))
            return new ManualSyncPotentialStocksResult(
                fetched.Count, 0, added, removed, added.Length == 0 && removed.Length == 0);

        var detectedOn = DateOnly.FromDateTime(
            DateTimeOffset.UtcNow.ToOffset(VietnamOffset).DateTime);
        var portfolio = TcbsTop10Portfolio.Create(
            null, detectedOn, detectedOn, TcbsPortfolioSource.TcbsPotentialStocks);

        foreach (var ticker in added)
            portfolio.AddTicker(ticker, TcbsPortfolioChangeType.Added);
        foreach (var ticker in removed)
            portfolio.AddTicker(ticker, TcbsPortfolioChangeType.Removed);
        foreach (var stock in fetched)
            portfolio.AddPdf(stock.Url);

        dbContext.TcbsTop10Portfolios.Add(portfolio);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new ManualSyncPotentialStocksResult(fetched.Count, 1, added, removed, false);
    }
}
