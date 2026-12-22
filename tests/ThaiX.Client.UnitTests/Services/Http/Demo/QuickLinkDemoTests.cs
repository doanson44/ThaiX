using System.Net;
using System.Text.Json;
using ThaiX.Client.Models.QuickLinks;
using ThaiX.Client.Services.Http.Demo;

namespace ThaiX.Client.UnitTests.Services.Http.Demo;

public sealed class QuickLinkDemoTests
{
    [Fact]
    public async Task QuickLinkEndpoints_ShouldSupportPublicListCreateAndReorder()
    {
        var factory = new DemoResponseFactory(new DemoSessionStore());
        using var publicRequest = CreateRequest(HttpMethod.Get, "api/quick-links");
        using var publicResponse = await factory.CreateAsync(publicRequest);
        using var publicJson = await JsonDocument.ParseAsync(await publicResponse.Content.ReadAsStreamAsync());

        Assert.Equal(JsonValueKind.Array, publicJson.RootElement.ValueKind);
        Assert.True(publicJson.RootElement.GetArrayLength() > 0);

        using var createRequest = CreateRequest(
            HttpMethod.Post,
            "api/quick-links",
            JsonContent.Create(new QuickLinkInput("Example", "https://example.com", null, true)));
        using var createResponse = await factory.CreateAsync(createRequest);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var adminRequest = CreateRequest(HttpMethod.Get, "api/quick-links/admin");
        using var adminResponse = await factory.CreateAsync(adminRequest);
        using var adminJson = await JsonDocument.ParseAsync(await adminResponse.Content.ReadAsStreamAsync());
        var ids = adminJson.RootElement.EnumerateArray()
            .Select(x => x.GetProperty("id").GetGuid()).Reverse().ToArray();

        using var reorderRequest = CreateRequest(
            HttpMethod.Put,
            "api/quick-links/reorder",
            JsonContent.Create(new { orderedIds = ids }));
        using var reorderResponse = await factory.CreateAsync(reorderRequest);

        Assert.Equal(HttpStatusCode.OK, reorderResponse.StatusCode);
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string path, HttpContent? content = null) =>
        new(method, new Uri($"https://localhost/{path}")) { Content = content };
}