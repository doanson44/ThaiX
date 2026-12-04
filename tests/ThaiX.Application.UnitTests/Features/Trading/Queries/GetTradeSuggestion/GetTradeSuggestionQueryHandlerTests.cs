using ThaiX.Application.Common.Interfaces;
using ThaiX.Application.Features.Trading.Queries.GetTradeSuggestion;
using ThaiX.Application.Trading;

namespace ThaiX.Application.UnitTests.Features.Trading.Queries.GetTradeSuggestion;

public sealed class GetTradeSuggestionQueryHandlerTests
{
    [Fact]
    public async Task Handle_WhenTooFewBars_ReturnsLatestCandleWithoutSuggestion()
    {
        // Arrange
        var latestCandle = new Kline
        {
            Time = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc),
            Open = 30000m,
            High = 30010m,
            Low = 29900m,
            Close = 30005m,
            Volume = 1m
        };

        var externalMock = new Mock<IExternalMarketDataService>();
        externalMock.Setup(x => x.GetKlinesAsync(
                "BTCUSDT",
                MarketType.CryptoSpot,
                "Min1",
                false,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { latestCandle });

        var indicatorMock = new Mock<IIndicatorService>();
        indicatorMock.Setup(x => x.GetMinimumBars(It.IsAny<KlineExecutionContext>())).Returns(5);

        var engineMock = new Mock<IKlineExecutionEngine>();
        var handler = new GetTradeSuggestionQueryHandler(
            engineMock.Object,
            externalMock.Object,
            indicatorMock.Object);

        // Act
        var result = await handler.Handle(new GetTradeSuggestionQuery
        {
            Symbol = "BTCUSDT",
            MarketType = MarketType.CryptoSpot,
            Timeframe = "Min1",
            UseLongTermTimeframe = false,
            MarketRegime = MarketRegime.RiskOn,
            EventRisk = EventRisk.Low
        }, CancellationToken.None);

        // Assert
        result.Signal.Should().Be("None");
        result.EntryPrice.Should().BeNull();
        result.Confidence.Should().Be(0m);
        result.LatestCandleTime.Should().Be(latestCandle.Time);
        result.LatestClose.Should().Be(latestCandle.Close);
        result.LatestVolume.Should().Be(latestCandle.Volume);
        result.HistoricalHigh.Should().Be(latestCandle.High);
        result.HistoricalLow.Should().Be(latestCandle.Low);
        engineMock.Verify(x => x.Execute(
            It.IsAny<KlineExecutionContext>(),
            It.IsAny<IReadOnlyList<Kline>>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenEnoughBars_ReturnsEngineResultAndLatestCandle()
    {
        // Arrange
        var klines = new[]
        {
            new Kline
            {
                Time = new DateTime(2026, 12, 4, 9, 58, 0, DateTimeKind.Utc),
                Open = 30000m,
                High = 30010m,
                Low = 29900m,
                Close = 30005m,
                Volume = 1m
            },
            new Kline
            {
                Time = new DateTime(2026, 12, 4, 9, 59, 0, DateTimeKind.Utc),
                Open = 30005m,
                High = 30015m,
                Low = 30000m,
                Close = 30010m,
                Volume = 2m
            },
            new Kline
            {
                Time = new DateTime(2026, 12, 4, 10, 0, 0, DateTimeKind.Utc),
                Open = 30010m,
                High = 30020m,
                Low = 30005m,
                Close = 30015m,
                Volume = 3m
            }
        };

        var externalMock = new Mock<IExternalMarketDataService>();
        externalMock.Setup(x => x.GetKlinesAsync(
                "BTCUSDT",
                MarketType.CryptoSpot,
                "Min1",
                false,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(klines);

        var indicatorMock = new Mock<IIndicatorService>();
        indicatorMock.Setup(x => x.GetMinimumBars(It.IsAny<KlineExecutionContext>())).Returns(3);

        var executionResult = new KlineExecutionResult
        {
            Trend = TrendDirection.Up,
            Momentum = MomentumStrength.Strong,
            Setup = SetupType.Pullback,
            Signal = SignalType.Long,
            Trade = new TradePlan
            {
                Side = SignalType.Long,
                Entry = 30015m,
                StopLoss = 29900m,
                TakeProfit1 = 30100m,
                TakeProfit2 = 30200m
            },
            Confidence = 0.88m
        };

        var engineMock = new Mock<IKlineExecutionEngine>();
        engineMock
            .Setup(x => x.Execute(
                It.IsAny<KlineExecutionContext>(),
                It.IsAny<IReadOnlyList<Kline>>()))
            .Returns(executionResult);

        var handler = new GetTradeSuggestionQueryHandler(
            engineMock.Object,
            externalMock.Object,
            indicatorMock.Object);

        // Act
        var result = await handler.Handle(new GetTradeSuggestionQuery
        {
            Symbol = "BTCUSDT",
            MarketType = MarketType.CryptoSpot,
            Timeframe = "Min1",
            UseLongTermTimeframe = false,
            MarketRegime = MarketRegime.RiskOn,
            EventRisk = EventRisk.Low
        }, CancellationToken.None);

        // Assert
        result.Signal.Should().Be("Long");
        result.Trend.Should().Be("Up");
        result.EntryPrice.Should().Be(30015m);
        result.Confidence.Should().Be(0.88m);
        result.LatestCandleTime.Should().Be(klines[^1].Time);
        result.LatestOpen.Should().Be(klines[^1].Open);
        result.LatestHigh.Should().Be(klines[^1].High);
        result.LatestLow.Should().Be(klines[^1].Low);
        result.LatestClose.Should().Be(klines[^1].Close);
        result.LatestVolume.Should().Be(klines[^1].Volume);
    }
}
