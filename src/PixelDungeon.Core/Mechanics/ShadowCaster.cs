namespace PixelDungeon.Core.Mechanics;

/// <summary>
/// Sector shadow-casting used by the original field of view.
/// </summary>
public static class ShadowCaster
{
    private const int MaxDistance = 8;

    private static readonly int[][] Rounding = BuildRounding();

    public static void Cast(int x, int y, bool[] fieldOfView, bool[] losBlocking, int width, int height, int distance)
    {
        if (distance < 1)
            distance = 1;
        if (distance > MaxDistance)
            distance = MaxDistance;

        Array.Fill(fieldOfView, false);
        fieldOfView[y * width + x] = true;

        var caster = new Caster(fieldOfView, losBlocking, width, height, distance, Rounding[distance]);
        caster.Scan(x, y, +1, +1, 0, 0);
        caster.Scan(x, y, -1, +1, 0, 0);
        caster.Scan(x, y, +1, -1, 0, 0);
        caster.Scan(x, y, -1, -1, 0, 0);
        caster.Scan(x, y, 0, 0, +1, +1);
        caster.Scan(x, y, 0, 0, -1, +1);
        caster.Scan(x, y, 0, 0, +1, -1);
        caster.Scan(x, y, 0, 0, -1, -1);
    }

    private static int[][] BuildRounding()
    {
        var rounding = new int[MaxDistance + 1][];
        for (var i = 1; i <= MaxDistance; i++)
        {
            rounding[i] = new int[i + 1];
            for (var j = 1; j <= i; j++)
            {
                var value = i * Math.Cos(Math.Asin(j / (i + 0.5)));
                var rounded = (int)Math.Floor(value + 0.5);
                rounding[i][j] = Math.Min(j, rounded);
            }
        }

        return rounding;
    }

    private sealed class Caster
    {
        private readonly bool[] _fieldOfView;
        private readonly bool[] _losBlocking;
        private readonly int _width;
        private readonly int _height;
        private readonly int _distance;
        private readonly int[] _limits;
        private readonly Obstacles _obstacles = new();

        public Caster(bool[] fieldOfView, bool[] losBlocking, int width, int height, int distance, int[] limits)
        {
            _fieldOfView = fieldOfView;
            _losBlocking = losBlocking;
            _width = width;
            _height = height;
            _distance = distance;
            _limits = limits;
        }

        public void Scan(int cx, int cy, int m1, int m2, int m3, int m4)
        {
            _obstacles.Reset();
            for (var p = 1; p <= _distance; p++)
            {
                var dq2 = 0.5f / p;
                var pp = _limits[p];
                for (var q = 0; q <= pp; q++)
                {
                    var x = cx + q * m1 + p * m3;
                    var y = cy + p * m2 + q * m4;
                    if ((uint)x >= (uint)_width || (uint)y >= (uint)_height)
                        continue;

                    var a0 = (float)q / p;
                    var a1 = a0 - dq2;
                    var a2 = a0 + dq2;
                    var pos = y * _width + x;
                    if (!_obstacles.IsBlocked(a0) || !_obstacles.IsBlocked(a1) || !_obstacles.IsBlocked(a2))
                        _fieldOfView[pos] = true;

                    if (_losBlocking[pos])
                        _obstacles.Add(a1, a2);
                }

                _obstacles.NextRow();
            }
        }
    }

    private sealed class Obstacles
    {
        private const int Size = (MaxDistance + 1) * (MaxDistance + 1);
        private readonly float[] _a1 = new float[Size];
        private readonly float[] _a2 = new float[Size];
        private int _length;
        private int _limit;

        public void Reset()
        {
            _length = 0;
            _limit = 0;
        }

        public void Add(float o1, float o2)
        {
            if (_length > _limit && o1 <= _a2[_length - 1])
            {
                _a2[_length - 1] = o2;
                return;
            }

            _a1[_length] = o1;
            _a2[_length++] = o2;
        }

        public bool IsBlocked(float a)
        {
            for (var i = 0; i < _limit; i++)
            {
                if (a >= _a1[i] && a <= _a2[i])
                    return true;
            }

            return false;
        }

        public void NextRow() => _limit = _length;
    }
}
