namespace PixelDungeon.Core.Mechanics;

/// <summary>
/// 8-direction distance map. Diagonal steps cost the same as orthogonal ones,
/// matching the original pathfinder.
/// </summary>
public static class PathFinder
{
    private static int[] _distance = Array.Empty<int>();
    private static int[] _queue = Array.Empty<int>();

    public static int GetStep(int from, int to, bool[] passable, int width, int height)
    {
        if (from == to || !BuildDistanceMap(from, to, passable, width, height))
            return -1;

        var best = from;
        var bestDistance = _distance[from];
        var sx = from % width;
        var sy = from / width;
        for (var dy = -1; dy <= 1; dy++)
        {
            for (var dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0)
                    continue;

                var nx = sx + dx;
                var ny = sy + dy;
                if ((uint)nx >= (uint)width || (uint)ny >= (uint)height)
                    continue;

                var neighbor = ny * width + nx;
                if (_distance[neighbor] < bestDistance)
                {
                    bestDistance = _distance[neighbor];
                    best = neighbor;
                }
            }
        }

        return best == from ? -1 : best;
    }

    public static bool Reaches(int from, int to, bool[] passable, int width, int height)
    {
        if (from == to)
            return true;

        return BuildDistanceMap(from, to, passable, width, height);
    }

    private static bool BuildDistanceMap(int from, int to, bool[] passable, int width, int height)
    {
        var length = width * height;
        if (_distance.Length != length)
        {
            _distance = new int[length];
            _queue = new int[length];
        }

        Array.Fill(_distance, int.MaxValue);
        var head = 0;
        var tail = 0;
        _queue[tail++] = to;
        _distance[to] = 0;

        while (head < tail)
        {
            var step = _queue[head++];
            if (step == from)
                return true;

            var nextDistance = _distance[step] + 1;
            var sx = step % width;
            var sy = step / width;
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0)
                        continue;

                    var nx = sx + dx;
                    var ny = sy + dy;
                    if ((uint)nx >= (uint)width || (uint)ny >= (uint)height)
                        continue;

                    var neighbor = ny * width + nx;
                    if (neighbor != from && !passable[neighbor])
                        continue;
                    if (_distance[neighbor] <= nextDistance)
                        continue;

                    _distance[neighbor] = nextDistance;
                    _queue[tail++] = neighbor;
                }
            }
        }

        return false;
    }
}
