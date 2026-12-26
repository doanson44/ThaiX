using ModelContextProtocol.Client;
using ThaiX.Presentation.IntegrationTests.Infrastructure;

namespace ThaiX.Presentation.IntegrationTests.Endpoints;

[Collection(IntegrationTestCollection.Name)]
public sealed class MarketDataMcpEndpointsTests(ThaiXWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task ListTools_WithoutAuthentication_ShouldExposePublicMarketDataTools()
    {
        // Arrange
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        await using var transport = new HttpClientTransport(
            new HttpClientTransportOptions
            {
                Endpoint = new Uri(Client.BaseAddress!, "/mcp"),
                TransportMode = HttpTransportMode.StreamableHttp,
                EnableStandaloneGetStream = false
            },
            Client);

        // Act
        await using var mcpClient = await McpClient.CreateAsync(
            transport,
            cancellationToken: timeout.Token);
        var tools = await mcpClient.ListToolsAsync(cancellationToken: timeout.Token);

        // Assert
        tools.Select(tool => tool.Name).Should().BeEquivalentTo(
        [
            "get_market_overview",
            "get_vietnam_market_indices",
            "get_vn_index_technical_analysis",
            "get_volatility_index",
            "get_cryptocurrency_prices",
            "get_commodity_prices",
            "get_currency_rates",
            "get_mexc_spot_market_ranking",
            "get_mexc_contract_ticker",
            "get_mexc_spot_ticker"
        ]);
    }

    [Fact]
    public async Task McpEndpoint_WithUntrustedOrigin_ShouldReturnForbidden()
    {
        // Arrange
        using var request = new HttpRequestMessage(HttpMethod.Get, "/mcp");
        request.Headers.Add("Origin", "https://untrusted.example");

        // Act
        var response = await Client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(System.Net.HttpStatusCode.Forbidden);
    }
}
