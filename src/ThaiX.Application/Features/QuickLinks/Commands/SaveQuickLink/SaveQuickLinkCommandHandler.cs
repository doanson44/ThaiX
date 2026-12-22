using MediatR;
using Microsoft.EntityFrameworkCore;
using ThaiX.Application.Common.Interfaces;
using ThaiX.Domain.Aggregates.QuickLinks;

namespace ThaiX.Application.Features.QuickLinks.Commands.SaveQuickLink;

public sealed class SaveQuickLinkCommandHandler(IApplicationDbContext dbContext)
    : IRequestHandler<SaveQuickLinkCommand, Guid>
{
    public async Task<Guid> Handle(SaveQuickLinkCommand request, CancellationToken cancellationToken)
    {
        QuickLink link;
        if (request.Id is null)
        {
            link = QuickLink.Create(request.Title, request.Url, request.Description);
            var lastSortOrder = await dbContext.QuickLinks.MaxAsync(x => (int?)x.SortOrder, cancellationToken) ?? -1;
            link.SetSortOrder(lastSortOrder + 1);
            dbContext.QuickLinks.Add(link);
        }
        else
        {
            link = await dbContext.QuickLinks.FirstOrDefaultAsync(x => x.Id == request.Id.Value, cancellationToken)
                ?? throw new KeyNotFoundException("Quick link was not found.");
            link.Update(request.Title, request.Url, request.Description);
        }

        link.SetActive(request.IsActive);
        await dbContext.SaveChangesAsync(cancellationToken);
        return link.Id;
    }
}