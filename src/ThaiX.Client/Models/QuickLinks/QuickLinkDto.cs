namespace ThaiX.Client.Models.QuickLinks;

public sealed record QuickLinkDto(Guid Id, string Title, string Url, string? Description, int SortOrder, bool IsActive);

public sealed record QuickLinkInput(string Title, string Url, string? Description, bool IsActive);