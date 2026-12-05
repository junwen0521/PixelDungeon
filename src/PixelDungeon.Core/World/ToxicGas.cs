using PixelDungeon.Core;
using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Levels;

namespace PixelDungeon.Core.World;

public sealed class ToxicGas : Actor
{
    private readonly Dictionary<int, int> _cells = new();

    public ToxicGas(Level level)
    {
        Level = level;
    }

    public Level Level { get; private set; }

    public IReadOnlyDictionary<int, int> Cells => _cells;

    public void Bind(Level level) => Level = level;

    public void Seed(int cell, int amount)
    {
        if (cell < 0 || cell >= Level.Length || !Level.Passable[cell])
            return;

        _cells[cell] = Math.Min(12, (_cells.TryGetValue(cell, out var current) ? current : 0) + amount);
    }

    public void Restore(IEnumerable<(int Cell, int Amount)> cells)
    {
        _cells.Clear();
        foreach (var (cell, amount) in cells)
        {
            if (amount > 0)
                _cells[cell] = amount;
        }
    }

    protected override bool Act()
    {
        if (_cells.Count == 0)
        {
            Spend(Tick);
            return true;
        }

        var snapshot = _cells.ToArray();
        foreach (var (cell, amount) in snapshot)
        {
            if (Dungeon.Hero.Alive && Dungeon.Hero.Pos == cell)
                Poison.Apply(Dungeon.Hero, 4);

            var mob = Mob.At(cell);
            if (mob != null)
                mob.Hurt(1 + Level.Depth / 6, "毒氣");

            if (amount <= 1)
            {
                _cells.Remove(cell);
                continue;
            }

            _cells[cell] = amount - 1;
            if (amount < 4)
                continue;

            var width = Level.Width;
            var x = cell % width;
            var y = cell / width;
            var dir = Random.Shared.Next(4);
            var nx = x + (dir == 0 ? -1 : dir == 1 ? 1 : 0);
            var ny = y + (dir == 2 ? -1 : dir == 3 ? 1 : 0);
            if (Level.InBounds(nx, ny))
                Seed(Level.Index(nx, ny), 1);
        }

        Spend(Tick);
        return true;
    }
}
