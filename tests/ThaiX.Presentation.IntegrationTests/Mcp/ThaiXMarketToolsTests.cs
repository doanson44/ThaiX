using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Moq;
using ThaiX.Application.Features.Trading.Queries.GetTradeSuggestion;
using ThaiX.Domain.Common.Constants;
using ThaiX.Presentation.Authentication;
using ThaiX.Presentation.Mcp;

namespace ThaiX.Presentation.IntegrationTests.Mcp;

public sealed class ThaiXMarketToolsTests
{
    [Fact]
    public async Task AnalyzeMarketSymbol_WhenStockWeeklyTimeframe_ShouldEnableLongTermAggregation()
    {
        // Arrange
        var mediator = new Mock<IMediator>();
        mediator
            .Setup(x => x.Send(It.IsAny<GetTradeSuggestionQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TradeSuggestionDto
            {
                Trend = "Up",
                Momentum = "Strong",
                Setup = "Breakout",
                Signal = "Long"
            });

        var authorization = new Mock<IAuthorizationService>();
        authorization
            .Setup(x => x.AuthorizeAsync(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<object?>(),
                Permissions.AiMarketRead))
            .ReturnsAsync(AuthorizationResult.Success());

        var tools = new ThaiXMarketTools(
            mediator.Object,
            authorization.Object,
            Options.Create(new OAuthServerOptions()));

        // Act
        await tools.AnalyzeMarketSymbolAsync(
            new ClaimsPrincipal(new ClaimsIdentity()),
            "VNM",
            "Stock",
            "Week1",
            CancellationToken.None);

        // Assert
        mediator.Verify(x => x.Send(
            It.Is<GetTradeSuggestionQuery>(query =>
                query.MarketType == ThaiX.Application.Trading.MarketType.Stock &&
                query.Timeframe == "Week1" &&
                query.UseLongTermTimeframe),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AnalyzeMarketSymbol_WithoutMarketPermission_ShouldReturnOAuthChallenge()
    {
        // Arrange
        var authorization = new Mock<IAuthorizationService>();
        authorization
            .Setup(x => x.AuthorizeAsync(
                It.IsAny<ClaimsPrincipal>(),
                It.IsAny<object?>(),
                Permissions.AiMarketRead))
            .ReturnsAsync(AuthorizationResult.Failed());

        var tools = new ThaiXMarketTools(
            Mock.Of<IMediator>(),
            authorization.Object,
            Options.Create(new OAuthServerOptions
            {
                Issuer = "https://api.thaix.example/"
            }));

        // Act
        var result = await tools.AnalyzeMarketSymbolAsync(
            new ClaimsPrincipal(new ClaimsIdentity()),
            "VNM",
            "Stock",
            "Day1",
            CancellationToken.None);

        // Assert
        result.IsError.Should().BeTrue();
        result.Meta.Should().NotBeNull();
        result.Meta!["mcp/www_authenticate"].Should().NotBeNull();
    }
}
