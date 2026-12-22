using FluentAssertions;
using ThaiX.Domain.Aggregates.QuickLinks;

namespace ThaiX.Application.UnitTests.Features.QuickLinks;

public sealed class QuickLinkTests
{
    [Theory]
    [InlineData("https://example.com")]
    [InlineData("http://example.com/path")]
    public void Create_WithHttpUrl_CreatesActiveQuickLink(string url)
    {
        var link = QuickLink.Create("Example", url, "Description");
        link.Title.Should().Be("Example");
        link.Url.Should().Be(url);
        link.Description.Should().Be("Description");
        link.IsActive.Should().BeTrue();
        link.SortOrder.Should().Be(0);
    }

    [Theory]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://example.com")]
    [InlineData("/relative/path")]
    public void Create_WithUnsupportedUrl_ThrowsArgumentException(string url)
    {
        var action = () => QuickLink.Create("Example", url, null);
        action.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Update_TrimsFieldsAndAllowsOptionalDescription()
    {
        var link = QuickLink.Create("Old", "https://example.com", "Old description");
        link.Update(" New ", " https://example.org ", " ");
        link.Title.Should().Be("New");
        link.Url.Should().Be("https://example.org");
        link.Description.Should().BeNull();
    }

    [Fact]
    public void SetSortOrder_WithNegativeValue_ThrowsArgumentOutOfRangeException()
    {
        var link = QuickLink.Create("Example", "https://example.com", null);
        var action = () => link.SetSortOrder(-1);
        action.Should().Throw<ArgumentOutOfRangeException>();
    }
}