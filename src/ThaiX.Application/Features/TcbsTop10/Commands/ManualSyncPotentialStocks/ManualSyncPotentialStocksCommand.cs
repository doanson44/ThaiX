using MediatR;
using ThaiX.Application.Common.Caching;
using ThaiX.Application.Common.Interfaces.Messaging;

namespace ThaiX.Application.Features.TcbsTop10.Commands.ManualSyncPotentialStocks;

[InvalidateCache(ThaiX.Application.Common.Caching.CacheGroups.TcbsTop10Data)]
public sealed record ManualSyncPotentialStocksCommand(string Html, bool PreviewOnly)
    : IAppCommand<ManualSyncPotentialStocksResult>;

public sealed record ManualSyncPotentialStocksResult(
    int ParsedCount,
    int InsertedCount,
    IReadOnlyList<string> AddedTickers,
    IReadOnlyList<string> RemovedTickers,
    bool Unchanged);
