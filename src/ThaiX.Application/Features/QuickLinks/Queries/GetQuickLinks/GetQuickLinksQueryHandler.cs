using MediatR;
using Microsoft.EntityFrameworkCore;
using ThaiX.Application.Common.Interfaces;
using ThaiX.Application.Features.QuickLinks.Common;

namespace ThaiX.Application.Features.QuickLinks.Queries.GetQuickLinks;

public sealed class GetQuickLinksQueryHandler(IApplicationDbContext dbContext)
    : IRequestHandler<GetQuickLinksQuery, IReadOnlyCollection<QuickLinkDto>>
{
    public async Task<IReadOnlyCollection<QuickLinkDto>> Handle(GetQuickLinksQuery request, CancellationToken cancellationToken)
    {
        var query = dbContext.QuickLinks.AsNoTracking();
        if (!request.IncludeInactive)
            query = query.Where(x => x.IsActive);

        return await query.OrderBy(x => x.SortOrder).ThenBy(x => x.Title)
            .Select(x => new QuickLinkDto(x.Id, x.Title, x.Url, x.Description, x.SortOrder, x.IsActive))
            .ToListAsync(cancellationToken);
    }
}