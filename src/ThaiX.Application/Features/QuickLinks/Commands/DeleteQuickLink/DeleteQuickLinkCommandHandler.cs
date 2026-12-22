using MediatR;
using Microsoft.EntityFrameworkCore;
using ThaiX.Application.Common.Interfaces;

namespace ThaiX.Application.Features.QuickLinks.Commands.DeleteQuickLink;

public sealed class DeleteQuickLinkCommandHandler(IApplicationDbContext dbContext)
    : IRequestHandler<DeleteQuickLinkCommand, Guid>
{
    public async Task<Guid> Handle(DeleteQuickLinkCommand request, CancellationToken cancellationToken)
    {
        var link = await dbContext.QuickLinks.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);
        if (link is null)
            return request.Id;
        link.SoftDelete();
        await dbContext.SaveChangesAsync(cancellationToken);
        return request.Id;
    }
}