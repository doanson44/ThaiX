using ThaiX.Domain.Common.Entities;

namespace ThaiX.Domain.Aggregates.QuickLinks;

public sealed class QuickLink : BaseAuditableEntity
{
    private QuickLink() { }

    public string Title { get; private set; } = null!;
    public string Url { get; private set; } = null!;
    public string? Description { get; private set; }
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; }

    public static QuickLink Create(string title, string url, string? description)
    {
        var link = new QuickLink { Id = Guid.NewGuid(), IsActive = true };
        link.Update(title, url, description);
        return link;
    }

    public void Update(string title, string url, string? description)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(url);
        var normalizedUrl = url.Trim();
        if (!Uri.TryCreate(normalizedUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("URL must be an absolute HTTP or HTTPS address.", nameof(url));

        Title = title.Trim();
        Url = normalizedUrl;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }

    public void SetActive(bool isActive) => IsActive = isActive;

    public void SetSortOrder(int sortOrder)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(sortOrder);
        SortOrder = sortOrder;
    }

    public void SoftDelete() => base.Delete();
}