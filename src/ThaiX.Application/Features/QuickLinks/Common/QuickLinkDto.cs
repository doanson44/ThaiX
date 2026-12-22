namespace ThaiX.Application.Features.QuickLinks.Common;

public sealed record QuickLinkDto(Guid Id, string Title, string Url, string? Description, int SortOrder, bool IsActive);