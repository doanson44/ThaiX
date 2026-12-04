using MediatR;
using Moq;
using ThaiX.Application.Features.Trading.Queries.GetTradeSuggestion;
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
        var tools = new ThaiXMarketTools(mediator.Object);

        // Act
        await tools.AnalyzeMarketSymbolAsync("VNM", "Stock", "Week1", CancellationToken.None);

        // Assert
        mediator.Verify(x => x.Send(
            It.Is<GetTradeSuggestionQuery>(query =>
                query.MarketType == ThaiX.Application.Trading.MarketType.Stock &&
                query.Timeframe == "Week1" &&
                query.UseLongTermTimeframe),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
