namespace ThaiX.Client.Services.Games.MilitaryTowerDefense;

public sealed record MilitaryLevelRoute(
    MilitaryGridPoint Start,
    MilitaryGridPoint End,
    MilitaryPath Path);

public sealed class MilitaryLevelRouteFactory(MilitaryGridPathfinder pathfinder)
{
    private readonly MilitaryGridPathfinder _pathfinder =
        pathfinder ?? throw new ArgumentNullException(nameof(pathfinder));

    public bool TryCreateRandomRoute(
        MilitaryLevelMapDefinition level,
        Random random,
        out MilitaryLevelRoute? route)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(random);

        route = null;
        if (level.StartPoints.Count == 0 || level.EndPoints.Count == 0)
            return false;

        var reachableRoutes = new List<MilitaryLevelRoute>();
        foreach (var start in level.StartPoints)
        {
            foreach (var end in level.EndPoints)
            {
                var gridPath = _pathfinder.FindPath(level.CreateGridMap(), start, end);
                if (gridPath is null || gridPath.Count < 2)
                    continue;

                reachableRoutes.Add(new MilitaryLevelRoute(
                    start,
                    end,
                    MilitaryPath.FromGridPath(gridPath)));
            }
        }

        if (reachableRoutes.Count == 0)
            return false;

        route = reachableRoutes[random.Next(reachableRoutes.Count)];
        return true;
    }

    public MilitaryPath CreateDefaultPath(MilitaryLevelMapDefinition level)
    {
        ArgumentNullException.ThrowIfNull(level);
        if (level.StartPoints.Count == 0 || level.EndPoints.Count == 0)
            throw new MilitaryRouteUnavailableException(level.Id);

        foreach (var start in level.StartPoints)
        {
            foreach (var end in level.EndPoints)
            {
                var gridPath = _pathfinder.FindPath(level.CreateGridMap(), start, end);
                if (gridPath is not null && gridPath.Count >= 2)
                    return MilitaryPath.FromGridPath(gridPath);
            }
        }

        throw new MilitaryRouteUnavailableException(level.Id);
    }

    private MilitaryPath CreatePath(
        MilitaryLevelMapDefinition level,
        MilitaryGridPoint start,
        MilitaryGridPoint end)
    {
        var gridPath = _pathfinder.FindPath(level.CreateGridMap(), start, end);
        if (gridPath is not null && gridPath.Count >= 2)
            return MilitaryPath.FromGridPath(gridPath);

        var startPosition = new MilitaryPoint(
            start.X * MilitaryPath.DefaultGridCellSize + MilitaryPath.DefaultGridCellSize * 0.5,
            start.Y * MilitaryPath.DefaultGridCellSize + MilitaryPath.DefaultGridCellSize * 0.5);
        if (gridPath is { Count: 1 })
        {
            return new MilitaryPath([startPosition, startPosition])
            {
                UsesGridMovement = true
            };
        }

        return new MilitaryPath(
        [
            startPosition,
            new MilitaryPoint(double.NaN, double.NaN)
        ])
        {
            UsesGridMovement = true
        };
    }
}