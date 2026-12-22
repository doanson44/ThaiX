using ThaiX.Application.Common.Interfaces.Messaging;
using ThaiX.Application.Features.QuickLinks.Common;

namespace ThaiX.Application.Features.QuickLinks.Queries.GetQuickLinks;

public sealed record GetQuickLinksQuery(bool IncludeInactive) : IAppQuery<IReadOnlyCollection<QuickLinkDto>>;