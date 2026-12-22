using ThaiX.Client.Models.QuickLinks;

namespace ThaiX.Client.Services.QuickLinks;

public interface IQuickLinkService
{
    Task<IReadOnlyList<QuickLinkDto>> GetPublicAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<QuickLinkDto>> GetAdminAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(Guid? id, QuickLinkInput input, CancellationToken cancellationToken = default);
    Task ReorderAsync(IReadOnlyList<Guid> orderedIds, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}