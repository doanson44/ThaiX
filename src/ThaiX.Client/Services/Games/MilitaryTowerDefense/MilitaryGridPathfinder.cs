namespace ThaiX.Client.Services.Games.MilitaryTowerDefense;

public readonly record struct MilitaryGridPoint(int X, int Y);

public sealed class MilitaryGridMap
{
    private readonly bool[,] _walkable;

    public MilitaryGridMap(bool[,] walkable)
    {
        ArgumentNullException.ThrowIfNull(walkable);
        if (walkable.GetLength(0) == 0 || walkable.GetLength(1) == 0)
            throw new ArgumentException("The grid must have at least one cell.", nameof(walkable));

        _walkable = (bool[,])walkable.Clone();
    }

    public int Width => _walkable.GetLength(0);
    public int Height => _walkable.GetLength(1);

    public bool IsWalkable(MilitaryGridPoint point) =>
        point.X >= 0 && point.X < Width
        && point.Y >= 0 && point.Y < Height
        && _walkable[point.X, point.Y];
}

public sealed class MilitaryGridPathfinder
{
    private static readonly MilitaryGridPoint[] OrthogonalNeighbors =
    [
        new(1, 0),
        new(-1, 0),
        new(0, 1),
        new(0, -1)
    ];

    private static readonly MilitaryGridPoint[] DiagonalNeighbors =
    [
        new(1, 1),
        new(-1, -1),
        new(-1, 1),
        new(1, -1)
    ];

    public IReadOnlyList<MilitaryGridPoint>? FindPath(
        MilitaryGridMap map,
        MilitaryGridPoint start,
        MilitaryGridPoint end)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (!map.IsWalkable(end))
            return null;

        var visited = new HashSet<MilitaryGridPoint> { start };
        var parents = new Dictionary<MilitaryGridPoint, MilitaryGridPoint>();
        var queue = new Queue<MilitaryGridPoint>();
        queue.Enqueue(start);

        while (queue.TryDequeue(out var current))
        {
            if (current == end)
                return ReconstructPath(parents, start, end);

            foreach (var offset in OrthogonalNeighbors)
                TryVisit(new MilitaryGridPoint(current.X + offset.X, current.Y + offset.Y));

            foreach (var offset in DiagonalNeighbors)
            {
                var next = new MilitaryGridPoint(current.X + offset.X, current.Y + offset.Y);
                var horizontal = new MilitaryGridPoint(next.X, current.Y);
                var vertical = new MilitaryGridPoint(current.X, next.Y);

                if (map.IsWalkable(horizontal) && map.IsWalkable(vertical))
                    TryVisit(next);
            }

            void TryVisit(MilitaryGridPoint next)
            {
                if (!map.IsWalkable(next) || !visited.Add(next))
                    return;

                parents[next] = current;
                queue.Enqueue(next);
            }
        }

        return null;
    }

    private static IReadOnlyList<MilitaryGridPoint> ReconstructPath(
        IReadOnlyDictionary<MilitaryGridPoint, MilitaryGridPoint> parents,
        MilitaryGridPoint start,
        MilitaryGridPoint end)
    {
        var path = new List<MilitaryGridPoint>();
        var current = end;

        while (current != start)
        {
            path.Add(current);
            current = parents.TryGetValue(current, out var parent)
                ? parent
                : throw new InvalidOperationException("The path parent chain is incomplete.");
        }

        path.Add(start);
        path.Reverse();
        return path;
    }
}