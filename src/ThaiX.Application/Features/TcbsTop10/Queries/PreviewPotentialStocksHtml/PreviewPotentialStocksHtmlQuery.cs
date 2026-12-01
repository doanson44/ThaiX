using MediatR;
using ThaiX.Application.Common.Interfaces.Messaging;
using ThaiX.Application.Features.TcbsTop10.Commands.ManualSyncPotentialStocks;

namespace ThaiX.Application.Features.TcbsTop10.Queries.PreviewPotentialStocksHtml;

public sealed record PreviewPotentialStocksHtmlQuery(string Html)
    : IAppQuery<ManualSyncPotentialStocksResult>;
