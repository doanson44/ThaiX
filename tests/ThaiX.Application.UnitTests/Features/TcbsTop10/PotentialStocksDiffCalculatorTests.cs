using ThaiX.Application.Common.Interfaces;
using ThaiX.Application.Features.TcbsTop10.Commands.ManualSyncPotentialStocks;
using ThaiX.Domain.Aggregates.TcbsTop10;

namespace ThaiX.Application.UnitTests.Features.TcbsTop10;

public sealed class PotentialStocksDiffCalculatorTests
{
    [Fact]
    public void Calculate_WithAddedAndRemovedTickers_ShouldReturnSortedDiff()
    {
        // Arrange
        var history = TcbsTop10Portfolio.Create(
            null, new DateOnly(2026, 11, 30), new DateOnly(2026, 11, 30),
            TcbsPortfolioSource.TcbsPotentialStocks);
        history.AddTicker("AAA", TcbsPortfolioChangeType.Added);
        history.AddTicker("OLD", TcbsPortfolioChangeType.Added);
        var fetched = new[]
        {
            new TcbsPotentialStockEntry("AAA", "https://static.tcbs.com.vn/oneclick/AAA.pdf"),
            new TcbsPotentialStockEntry("NEW", "https://static.tcbs.com.vn/oneclick/NEW.pdf")
        };

        // Act
        var result = PotentialStocksDiffCalculator.Calculate(fetched, [history]);

        // Assert
        result.AddedTickers.Should().Equal("NEW");
        result.RemovedTickers.Should().Equal("OLD");
        result.Unchanged.Should().BeFalse();
    }

    [Fact]
    public void Calculate_WithSameTickers_ShouldReturnUnchanged()
    {
        // Arrange
        var history = TcbsTop10Portfolio.Create(
            null, new DateOnly(2026, 11, 30), new DateOnly(2026, 11, 30),
            TcbsPortfolioSource.TcbsPotentialStocks);
        history.AddTicker("AAA", TcbsPortfolioChangeType.Added);
        var fetched = new[]
        {
            new TcbsPotentialStockEntry("AAA", "https://static.tcbs.com.vn/oneclick/AAA.pdf")
        };

        // Act
        var result = PotentialStocksDiffCalculator.Calculate(fetched, [history]);

        // Assert
        result.AddedTickers.Should().BeEmpty();
        result.RemovedTickers.Should().BeEmpty();
        result.Unchanged.Should().BeTrue();
    }
}
