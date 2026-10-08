using MediatR;
using Microsoft.EntityFrameworkCore;
using ThaiX.Application.Common.Interfaces;
using ThaiX.Application.Features.TcbsTop10.Commands.ManualSyncPotentialStocks;
using ThaiX.Domain.Aggregates.TcbsTop10;

namespace ThaiX.Application.Features.TcbsTop10.Queries.PreviewPotentialStocksHtml;

public sealed class PreviewPotentialStocksHtmlQueryHandler(
    IApplicationDbContext dbContext,
    ITcbsPotentialStocksParser parser)
    : IRequestHandler<PreviewPotentialStocksHtmlQuery, ManualSyncPotentialStocksResult>
{
    public async Task<ManualSyncPotentialStocksResult> Handle(
        PreviewPotentialStocksHtmlQuery request,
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
        return new ManualSyncPotentialStocksResult(
            fetched.Count, 0, diff.AddedTickers, diff.RemovedTickers, diff.Unchanged);
    }
}
