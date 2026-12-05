using PixelDungeon.Core.Levels;

namespace PixelDungeon.Core.Mechanics;

/// <summary>
/// Bresenham bolt. Stops on the cell before a non-walkable tile, or on a
/// sight-blocking tile. <paramref name="trace"/> receives every cell up to
/// and including the one where the bolt lands.
/// </summary>
public static class Ballistica
{
    public static int Cast(Level level, int from, int to, bool magic, List<int> trace, Func<int, bool>? hitsChar = null)
    {
        trace.Clear();
        trace.Add(from);
        if (from == to)
            return to;

        var width = level.Width;
        var height = level.Height;
        var x = from % width;
        var y = from / width;
        var x1 = to % width;
        var y1 = to / width;
        var dx = x1 - x;
        var dy = y1 - y;
        var stepX = dx > 0 ? 1 : -1;
        var stepY = dy > 0 ? 1 : -1;
        dx = Math.Abs(dx);
        dy = Math.Abs(dy);

        var majorIsX = dx > dy;
        var dA = majorIsX ? dx : dy;
        var dB = majorIsX ? dy : dx;
        var err = dA / 2;
        var guard = 0;
        var maxSteps = width + height + 2;

        while ((x != x1 || y != y1 || magic) && guard++ < maxSteps)
        {
            if (majorIsX)
            {
                x += stepX;
                err += dB;
                if (err >= dA)
                {
                    err -= dA;
                    y += stepY;
                }
            }
            else
            {
                y += stepY;
                err += dB;
                if (err >= dA)
                {
                    err -= dA;
                    x += stepX;
                }
            }

            if ((uint)x >= (uint)width || (uint)y >= (uint)height)
                return trace[^1];

            var cell = y * width + x;
            trace.Add(cell);

            if (!level.Passable[cell] && !level.Avoid[cell])
            {
                trace.RemoveAt(trace.Count - 1);
                return trace[^1];
            }

            if (level.LosBlocking[cell] || (hitsChar != null && hitsChar(cell)))
                return cell;

            if (!magic && x == x1 && y == y1)
                return to;
        }

        return to;
    }
}
