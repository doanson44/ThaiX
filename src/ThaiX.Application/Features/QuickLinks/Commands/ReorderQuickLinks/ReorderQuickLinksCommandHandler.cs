using MediatR;
using Microsoft.EntityFrameworkCore;
using ThaiX.Application.Common.Interfaces;

namespace ThaiX.Application.Features.QuickLinks.Commands.ReorderQuickLinks;

public sealed class ReorderQuickLinksCommandHandler(IApplicationDbContext dbContext)
    : IRequestHandler<ReorderQuickLinksCommand, Unit>
{
    public async Task<Unit> Handle(ReorderQuickLinksCommand request, CancellationToken cancellationToken)
    {
        var links = await dbContext.QuickLinks.ToListAsync(cancellationToken);
        var byId = links.ToDictionary(x => x.Id);
        if (links.Count != request.OrderedIds.Count || request.OrderedIds.Any(id => !byId.ContainsKey(id)))
            throw new KeyNotFoundException("The quick link list has changed. Reload it and try again.");

        for (var index = 0; index < request.OrderedIds.Count; index++)
            byId[request.OrderedIds[index]].SetSortOrder(index);

        await dbContext.SaveChangesAsync(cancellationToken);
        return Unit.Value;
    }
}