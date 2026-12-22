using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ThaiX.Domain.Common.Constants;
using ThaiX.Presentation.IntegrationTests.Infrastructure;

namespace ThaiX.Presentation.IntegrationTests.Endpoints;

[Collection(IntegrationTestCollection.Name)]
public sealed class QuickLinkEndpointsTests : IntegrationTestBase
{
    public QuickLinkEndpointsTests(ThaiXWebApplicationFactory factory) : base(factory) { }

    [Fact]
    public async Task GetQuickLinks_WithoutAuthentication_ShouldReturnActiveLinks()
    {
        // Arrange
        var email = $"quick-links-reader-{Guid.NewGuid():N}@thaix.test";
        await CreateUserWithPermissionsAsync(email, "Test@Pass123", new[] { Permissions.QuickLinkWrite });
        await AuthenticateAsync(email, "Test@Pass123");
        var activeTitle = $"Active-{Guid.NewGuid():N}";
        var inactiveTitle = $"Inactive-{Guid.NewGuid():N}";
        await CreateQuickLinkAsync(activeTitle, isActive: true);
        await CreateQuickLinkAsync(inactiveTitle, isActive: false);

        // Act
        Client.DefaultRequestHeaders.Authorization = null;
        var response = await Client.GetAsync("/api/quick-links");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var items = await response.Content.ReadFromJsonAsync<List<QuickLinkResponse>>(JsonOptions);
        items.Should().NotBeNull();
        items!.Should().ContainSingle(x => x.Title == activeTitle);
        items.Should().NotContain(x => x.Title == inactiveTitle);
    }

    [Fact]
    public async Task GetAdminQuickLinks_WhenNotAuthenticated_ShouldReturnUnauthorized()
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;

        // Act
        var response = await Client.GetAsync("/api/quick-links/admin");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetAdminQuickLinks_WithoutReadPermission_ShouldReturnForbidden()
    {
        // Arrange
        var email = $"quick-links-no-read-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(email);
        await AuthenticateAsync(email);

        // Act
        var response = await Client.GetAsync("/api/quick-links/admin");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetAdminQuickLinks_WithReadPermission_ShouldIncludeInactiveLinks()
    {
        // Arrange
        var email = $"quick-links-admin-reader-{Guid.NewGuid():N}@thaix.test";
        await CreateUserWithPermissionsAsync(email, "Test@Pass123", new[] { Permissions.QuickLinkRead, Permissions.QuickLinkWrite });
        await AuthenticateAsync(email, "Test@Pass123");
        var title = $"Inactive-{Guid.NewGuid():N}";
        await CreateQuickLinkAsync(title, isActive: false);

        // Act
        var response = await Client.GetAsync("/api/quick-links/admin");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var items = await response.Content.ReadFromJsonAsync<List<QuickLinkResponse>>(JsonOptions);
        items.Should().NotBeNull();
        items!.Should().ContainSingle(x => x.Title == title && !x.IsActive);
    }

    [Fact]
    public async Task CreateQuickLink_WhenNotAuthenticated_ShouldReturnUnauthorized()
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;

        // Act
        var response = await Client.PostAsJsonAsync("/api/quick-links", ValidRequest());

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CreateQuickLink_WithoutWritePermission_ShouldReturnForbidden()
    {
        // Arrange
        var email = $"quick-links-no-write-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(email);
        await AuthenticateAsync(email);

        // Act
        var response = await Client.PostAsJsonAsync("/api/quick-links", ValidRequest());

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateQuickLink_WithValidData_ShouldReturnCreated()
    {
        // Arrange
        var email = $"quick-links-writer-{Guid.NewGuid():N}@thaix.test";
        await CreateUserWithPermissionsAsync(email, "Test@Pass123", new[] { Permissions.QuickLinkWrite });
        await AuthenticateAsync(email, "Test@Pass123");
        var title = $"Created-{Guid.NewGuid():N}";

        // Act
        var response = await Client.PostAsJsonAsync("/api/quick-links", ValidRequest(title));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement.GetProperty("id").GetGuid().Should().NotBeEmpty();
    }

    [Fact]
    public async Task CreateQuickLink_WithInvalidUrl_ShouldReturnBadRequest()
    {
        // Arrange
        var email = $"quick-links-invalid-{Guid.NewGuid():N}@thaix.test";
        await CreateUserWithPermissionsAsync(email, "Test@Pass123", new[] { Permissions.QuickLinkWrite });
        await AuthenticateAsync(email, "Test@Pass123");

        // Act
        var response = await Client.PostAsJsonAsync("/api/quick-links", new
        {
            Title = "Invalid URL",
            Url = "javascript:alert(1)",
            Description = (string?)null,
            IsActive = true
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task UpdateQuickLink_WithValidData_ShouldReturnOk()
    {
        // Arrange
        var email = $"quick-links-updater-{Guid.NewGuid():N}@thaix.test";
        await CreateUserWithPermissionsAsync(email, "Test@Pass123", new[] { Permissions.QuickLinkWrite, Permissions.QuickLinkRead });
        await AuthenticateAsync(email, "Test@Pass123");
        var id = await CreateQuickLinkAsync($"Before-{Guid.NewGuid():N}");

        // Act
        var title = $"After-{Guid.NewGuid():N}";
        var response = await Client.PutAsJsonAsync($"/api/quick-links/{id}", ValidRequest(title));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var listResponse = await Client.GetAsync("/api/quick-links/admin");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var items = await listResponse.Content.ReadFromJsonAsync<List<QuickLinkResponse>>(JsonOptions);
        items.Should().ContainSingle(x => x.Id == id && x.Title == title);
    }

    [Fact]
    public async Task UpdateQuickLink_WithUnknownId_ShouldReturnNotFound()
    {
        // Arrange
        var email = $"quick-links-update-missing-{Guid.NewGuid():N}@thaix.test";
        await CreateUserWithPermissionsAsync(email, "Test@Pass123", new[] { Permissions.QuickLinkWrite });
        await AuthenticateAsync(email, "Test@Pass123");

        // Act
        var response = await Client.PutAsJsonAsync($"/api/quick-links/{Guid.NewGuid()}", ValidRequest());

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateQuickLink_WithInvalidUrl_ShouldReturnBadRequest()
    {
        // Arrange
        var email = $"quick-links-update-invalid-{Guid.NewGuid():N}@thaix.test";
        await CreateUserWithPermissionsAsync(email, "Test@Pass123", new[] { Permissions.QuickLinkWrite });
        await AuthenticateAsync(email, "Test@Pass123");
        var id = await CreateQuickLinkAsync($"Update-{Guid.NewGuid():N}");

        // Act
        var response = await Client.PutAsJsonAsync($"/api/quick-links/{id}", new
        {
            Title = "Invalid URL",
            Url = "javascript:alert(1)",
            Description = (string?)null,
            IsActive = true
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ReorderQuickLinks_WithValidIds_ShouldReturnNoContentAndPersistOrder()
    {
        // Arrange
        var email = $"quick-links-reorder-{Guid.NewGuid():N}@thaix.test";
        await CreateUserWithPermissionsAsync(email, "Test@Pass123", new[] { Permissions.QuickLinkWrite, Permissions.QuickLinkRead });
        await AuthenticateAsync(email, "Test@Pass123");
        var firstId = await CreateQuickLinkAsync($"First-{Guid.NewGuid():N}");
        var secondId = await CreateQuickLinkAsync($"Second-{Guid.NewGuid():N}");

        // Act
        var beforeResponse = await Client.GetAsync("/api/quick-links/admin");
        var beforeItems = await beforeResponse.Content.ReadFromJsonAsync<List<QuickLinkResponse>>(JsonOptions);
        var orderedIds = beforeItems!.Select(x => x.Id).ToList();
        orderedIds.Remove(firstId);
        orderedIds.Remove(secondId);
        orderedIds.Insert(0, secondId);
        orderedIds.Insert(1, firstId);
        var response = await Client.PutAsJsonAsync("/api/quick-links/reorder", new
        {
            OrderedIds = orderedIds
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var listResponse = await Client.GetAsync("/api/quick-links/admin");
        var items = await listResponse.Content.ReadFromJsonAsync<List<QuickLinkResponse>>(JsonOptions);
        items.Should().NotBeNull();
        var firstIndex = items!.ToList().FindIndex(x => x.Id == firstId);
        var secondIndex = items.ToList().FindIndex(x => x.Id == secondId);
        secondIndex.Should().BeLessThan(firstIndex);
    }

    [Fact]
    public async Task ReorderQuickLinks_WithUnknownId_ShouldReturnConflict()
    {
        // Arrange
        var email = $"quick-links-reorder-conflict-{Guid.NewGuid():N}@thaix.test";
        await CreateUserWithPermissionsAsync(email, "Test@Pass123", new[] { Permissions.QuickLinkWrite });
        await AuthenticateAsync(email, "Test@Pass123");
        await CreateQuickLinkAsync($"Existing-{Guid.NewGuid():N}");

        // Act
        var response = await Client.PutAsJsonAsync("/api/quick-links/reorder", new
        {
            OrderedIds = new[] { Guid.NewGuid() }
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ReorderQuickLinks_WithEmptyIds_ShouldReturnBadRequest()
    {
        // Arrange
        var email = $"quick-links-reorder-invalid-{Guid.NewGuid():N}@thaix.test";
        await CreateUserWithPermissionsAsync(email, "Test@Pass123", new[] { Permissions.QuickLinkWrite });
        await AuthenticateAsync(email, "Test@Pass123");

        // Act
        var response = await Client.PutAsJsonAsync("/api/quick-links/reorder", new
        {
            OrderedIds = Array.Empty<Guid>()
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task ReorderQuickLinks_WithDuplicateIds_ShouldReturnBadRequest()
    {
        // Arrange
        var email = $"quick-links-reorder-duplicate-{Guid.NewGuid():N}@thaix.test";
        await CreateUserWithPermissionsAsync(email, "Test@Pass123", new[] { Permissions.QuickLinkWrite });
        await AuthenticateAsync(email, "Test@Pass123");
        var id = await CreateQuickLinkAsync($"Duplicate-{Guid.NewGuid():N}");

        // Act
        var response = await Client.PutAsJsonAsync("/api/quick-links/reorder", new
        {
            OrderedIds = new[] { id, id }
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task DeleteQuickLink_WhenNotAuthenticated_ShouldReturnUnauthorized()
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;

        // Act
        var response = await Client.DeleteAsync($"/api/quick-links/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteQuickLink_WithoutDeletePermission_ShouldReturnForbidden()
    {
        // Arrange
        var email = $"quick-links-no-delete-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(email);
        await AuthenticateAsync(email);

        // Act
        var response = await Client.DeleteAsync($"/api/quick-links/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteQuickLink_WithDeletePermission_ShouldSoftDeleteLink()
    {
        // Arrange
        var email = $"quick-links-deleter-{Guid.NewGuid():N}@thaix.test";
        await CreateUserWithPermissionsAsync(email, "Test@Pass123", new[] { Permissions.QuickLinkDelete, Permissions.QuickLinkWrite });
        await AuthenticateAsync(email, "Test@Pass123");
        var id = await CreateQuickLinkAsync($"Delete-{Guid.NewGuid():N}");

        // Act
        var response = await Client.DeleteAsync($"/api/quick-links/{id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        Client.DefaultRequestHeaders.Authorization = null;
        var publicResponse = await Client.GetAsync("/api/quick-links");
        var publicItems = await publicResponse.Content.ReadFromJsonAsync<List<QuickLinkResponse>>(JsonOptions);
        publicItems.Should().NotContain(x => x.Id == id);
    }

    [Fact]
    public async Task UpdateQuickLink_WhenNotAuthenticated_ShouldReturnUnauthorized()
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;

        // Act
        var response = await Client.PutAsJsonAsync($"/api/quick-links/{Guid.NewGuid()}", ValidRequest());

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task UpdateQuickLink_WithoutWritePermission_ShouldReturnForbidden()
    {
        // Arrange
        var email = $"quick-links-update-no-write-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(email);
        await AuthenticateAsync(email);

        // Act
        var response = await Client.PutAsJsonAsync($"/api/quick-links/{Guid.NewGuid()}", ValidRequest());

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ReorderQuickLinks_WhenNotAuthenticated_ShouldReturnUnauthorized()
    {
        // Arrange
        Client.DefaultRequestHeaders.Authorization = null;

        // Act
        var response = await Client.PutAsJsonAsync("/api/quick-links/reorder", new
        {
            OrderedIds = new[] { Guid.NewGuid() }
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ReorderQuickLinks_WithoutWritePermission_ShouldReturnForbidden()
    {
        // Arrange
        var email = $"quick-links-reorder-no-write-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(email);
        await AuthenticateAsync(email);

        // Act
        var response = await Client.PutAsJsonAsync("/api/quick-links/reorder", new
        {
            OrderedIds = new[] { Guid.NewGuid() }
        });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task DeleteQuickLink_WithUnknownId_ShouldReturnNoContent()
    {
        // Arrange
        var email = $"quick-links-delete-missing-{Guid.NewGuid():N}@thaix.test";
        await CreateUserWithPermissionsAsync(email, "Test@Pass123", new[] { Permissions.QuickLinkDelete });
        await AuthenticateAsync(email, "Test@Pass123");

        // Act
        var response = await Client.DeleteAsync($"/api/quick-links/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private async Task<Guid> CreateQuickLinkAsync(string title, bool isActive = true)
    {
        var response = await Client.PostAsJsonAsync("/api/quick-links", ValidRequest(title, isActive));
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return document.RootElement.GetProperty("id").GetGuid();
    }

    private static object ValidRequest(string? title = null, bool isActive = true) => new
    {
        Title = title ?? $"QuickLink-{Guid.NewGuid():N}",
        Url = "https://example.com",
        Description = "Integration test quick link",
        IsActive = isActive
    };

    private sealed record QuickLinkResponse(
        Guid Id,
        string Title,
        string Url,
        string? Description,
        int SortOrder,
        bool IsActive);
}
