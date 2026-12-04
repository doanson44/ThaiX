using System.Net;
using System.Net.Http.Json;
using ThaiX.Domain.Common.Constants;
using ThaiX.Presentation.IntegrationTests.Infrastructure;

namespace ThaiX.Presentation.IntegrationTests.Endpoints;

[Collection(IntegrationTestCollection.Name)]
public sealed class McpEndpointsTests(ThaiXWebApplicationFactory factory) : IntegrationTestBase(factory)
{
    [Fact]
    public async Task McpEndpoint_WithoutAuthentication_ShouldReturnUnauthorized()
    {
        // Arrange
        using var request = CreateInitializeRequest();

        // Act
        using var response = await Client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task McpEndpoint_WithoutMarketPermission_ShouldReturnForbidden()
    {
        // Arrange
        var email = $"mcp-{Guid.NewGuid():N}@thaix.test";
        await CreateTestUserAsync(email, "Test@Pass123");
        await AuthenticateAsync(email, "Test@Pass123");
        using var request = CreateInitializeRequest();

        // Act
        using var response = await Client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task McpEndpoint_WithMarketPermission_ShouldPassAuthorization()
    {
        // Arrange
        var email = $"mcp-read-{Guid.NewGuid():N}@thaix.test";
        await CreateUserWithPermissionsAsync(email, "Test@Pass123", [Permissions.AiMarketRead]);
        await AuthenticateAsync(email, "Test@Pass123");
        using var request = CreateInitializeRequest();

        // Act
        using var response = await Client.SendAsync(request);

        // Assert
        response.StatusCode.Should().NotBe(HttpStatusCode.Unauthorized);
        response.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
    }

    private static HttpRequestMessage CreateInitializeRequest()
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/mcp")
        {
            Content = JsonContent.Create(new
            {
                jsonrpc = "2.0",
                id = 1,
                method = "initialize",
                @params = new
                {
                    protocolVersion = "2025-03-26",
                    capabilities = new { },
                    clientInfo = new { name = "ThaiX.IntegrationTests", version = "1.0.0" }
                }
            })
        };
        request.Headers.Accept.ParseAdd("application/json, text/event-stream");
        return request;
    }
}
