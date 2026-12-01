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

        var diff = PotentialStocksDiffCalculator.Calculate(fetched, history);
        if (diff.Unchanged)
            return new ManualSyncPotentialStocksResult(
                fetched.Count, 0, diff.AddedTickers, diff.RemovedTickers, true);

        var detectedOn = DateOnly.FromDateTime(
            DateTimeOffset.UtcNow.ToOffset(VietnamOffset).DateTime);
        var portfolio = TcbsTop10Portfolio.Create(
            null, detectedOn, detectedOn, TcbsPortfolioSource.TcbsPotentialStocks);

        foreach (var ticker in diff.AddedTickers)
            portfolio.AddTicker(ticker, TcbsPortfolioChangeType.Added);
        foreach (var ticker in diff.RemovedTickers)
            portfolio.AddTicker(ticker, TcbsPortfolioChangeType.Removed);
        foreach (var stock in fetched)
            portfolio.AddPdf(stock.Url);

        dbContext.TcbsTop10Portfolios.Add(portfolio);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new ManualSyncPotentialStocksResult(fetched.Count, 1, diff.AddedTickers, diff.RemovedTickers, false);
    }
}
