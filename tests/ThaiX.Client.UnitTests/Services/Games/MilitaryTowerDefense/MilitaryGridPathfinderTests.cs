using ThaiX.Client.Services.Games.MilitaryTowerDefense;

namespace ThaiX.Client.UnitTests.Services.Games.MilitaryTowerDefense;

public sealed class MilitaryGridPathfinderTests
{
    private readonly MilitaryGridPathfinder _pathfinder = new();

    [Fact]
    public void FindPath_WithOpenDiagonal_CanMoveDiagonally()
    {
        var map = new MilitaryGridMap(new bool[,]
        {
            { true, true },
            { true, true }
        });

        var path = _pathfinder.FindPath(map, new MilitaryGridPoint(0, 0), new MilitaryGridPoint(1, 1));

        path.Should().NotBeNull();
        path.Should().Equal(
            new MilitaryGridPoint(0, 0),
            new MilitaryGridPoint(1, 1));
    }

    [Fact]
    public void FindPath_WhenBothOrthogonalCellsAreBlocked_RejectsDiagonal()
    {
        var map = new MilitaryGridMap(new bool[,]
        {
            { true, false },
            { false, true }
        });

        var path = _pathfinder.FindPath(map, new MilitaryGridPoint(0, 0), new MilitaryGridPoint(1, 1));

        path.Should().BeNull();
    }

    [Fact]
    public void FindPath_WhenRouteIsBlocked_ReturnsNull()
    {
        var map = new MilitaryGridMap(new bool[,]
        {
            { true, true, true },
            { false, false, false },
            { true, true, true }
        });

        var path = _pathfinder.FindPath(map, new MilitaryGridPoint(0, 0), new MilitaryGridPoint(2, 0));

        path.Should().BeNull();
    }

    [Fact]
    public void FindPath_WhenStartEqualsEnd_ReturnsSingleCell()
    {
        var map = new MilitaryGridMap(new bool[,] { { true } });

        var path = _pathfinder.FindPath(map, new MilitaryGridPoint(0, 0), new MilitaryGridPoint(0, 0));

        path.Should().ContainSingle().Which.Should().Be(new MilitaryGridPoint(0, 0));
    }

    [Fact]
    public void FromGridPath_MapsCellsToWorldSpaceCenters()
    {
        var gridPath = new[]
        {
            new MilitaryGridPoint(0, 0),
            new MilitaryGridPoint(1, 1)
        };

        var path = MilitaryPath.FromGridPath(gridPath);

        path.Points.Should().Equal(
            new MilitaryPoint(16, 16),
            new MilitaryPoint(48, 48));
    }

    [Fact]
    public void FindPath_WhenStartIsOutsideGrid_CanEnterWalkablePath()
    {
        var map = new MilitaryGridMap(new bool[,]
        {
            { false, false },
            { true, false }
        });

        var path = _pathfinder.FindPath(map, new MilitaryGridPoint(1, -1), new MilitaryGridPoint(1, 0));

        path.Should().Equal(
            new MilitaryGridPoint(1, -1),
            new MilitaryGridPoint(1, 0));
    }

    [Fact]
    public void FindPath_WhenStartCellIsBlocked_CanLeaveStartCell()
    {
        var map = new MilitaryGridMap(new bool[,] { { false }, { true } });

        var path = _pathfinder.FindPath(map, new MilitaryGridPoint(0, 0), new MilitaryGridPoint(1, 0));

        path.Should().Equal(
            new MilitaryGridPoint(0, 0),
            new MilitaryGridPoint(1, 0));
    }
}