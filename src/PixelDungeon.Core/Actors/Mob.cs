using PixelDungeon.Core;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Mechanics;

namespace PixelDungeon.Core.Actors;

public enum MobKind
{
    Rat,
    Gnoll,
    Crab,
    Skeleton,
    Bat,
    Brute,
}

public enum MobState
{
    Sleep,
    Hunt,
    Wander,
}

public sealed class Mob : Actor
{
    private readonly bool[] _walk;

    public Mob(Level level, MobKind kind, int position)
    {
        Level = level;
        Kind = kind;
        Pos = position;
        var stats = StatsFor(kind, level.Depth);
        MaxHitPoints = stats.Hp;
        HitPoints = stats.Hp;
        _walk = new bool[level.Length];
    }

    public Level Level { get; }

    public MobKind Kind { get; }

    public int Pos { get; private set; }

    public int HitPoints { get; private set; }

    public int MaxHitPoints { get; }

    public bool Alive { get; private set; } = true;

    public MobState State { get; set; } = MobState.Sleep;

    public int LastSeen { get; set; } = -1;

    public int Facing { get; private set; }

    public string Name => Kind switch
    {
        MobKind.Rat => "老鼠",
        MobKind.Gnoll => "豺狼人",
        MobKind.Crab => "螃蟹",
        MobKind.Skeleton => "骷髏",
        MobKind.Bat => "蝙蝠",
        MobKind.Brute => "蠻兵",
        _ => "怪物",
    };

    public event Action<int, int>? Moved;

    public event Action? Damaged;

    public event Action? Died;

    public static Mob? At(int cell)
    {
        foreach (var actor in Roster)
        {
            if (actor is Mob mob && mob.Alive && mob.Pos == cell)
                return mob;
        }

        return null;
    }

    public void RestoreVitals(int hp, MobState state, int lastSeen)
    {
        HitPoints = Math.Clamp(hp, 1, MaxHitPoints);
        State = state;
        LastSeen = lastSeen;
    }

    public void Hurt(int amount, string source)
    {
        if (!Alive || amount <= 0)
            return;

        HitPoints -= amount;
        Journal.Float(Pos, amount.ToString(), harm: true);
        Damaged?.Invoke();
        if (HitPoints > 0)
            return;

        HitPoints = 0;
        Alive = false;
        var xp = Experience();
        var gold = Random.Shared.Next(1, 4 + Level.Depth / 2);
        Drop(gold);
        Level.Mobs.Remove(this);
        Remove(this);
        Journal.Write($"{Name}死了。");
        Dungeon.Hero.GainExperience(xp);
        Died?.Invoke();
    }

    protected override bool Act()
    {
        if (!Alive || !Dungeon.Hero.Alive)
        {
            Spend(Tick);
            return true;
        }

        var hero = Dungeon.Hero;
        if (CanSee(hero.Pos))
        {
            State = MobState.Hunt;
            LastSeen = hero.Pos;
        }

        if (State == MobState.Sleep)
        {
            Spend(Tick);
            return true;
        }

        if (State == MobState.Hunt && Level.IsAdjacent(Pos, hero.Pos))
        {
            Attack(hero);
            Spend(Tick);
            return true;
        }

        var goal = State == MobState.Hunt && LastSeen >= 0 ? LastSeen : -1;
        if (goal == Pos)
            State = MobState.Wander;

        if (State == MobState.Hunt && goal >= 0 && StepToward(goal))
        {
            Spend(Tick);
            return true;
        }

        State = MobState.Wander;
        if (Random.Shared.Next(3) == 0)
            StepRandom();

        Spend(Tick);
        return true;
    }

    private void Attack(Hero hero)
    {
        var stats = StatsFor(Kind, Level.Depth);
        var roll = Random.Shared.Next(stats.Min, stats.Max + 1);
        var damage = Math.Max(0, roll - hero.Defense);
        Face(hero.Pos);
        if (damage <= 0)
        {
            Journal.Float(hero.Pos, "格擋");
            Journal.Write($"你擋下了{Name}的攻擊。");
            Dungeon.Cue("miss");
            return;
        }

        Dungeon.Cue("hit");
        hero.Hurt(damage, Name);
    }

    private bool StepToward(int target)
    {
        if (target == Pos)
            return false;

        for (var i = 0; i < _walk.Length; i++)
            _walk[i] = Level.Passable[i] && !Occupied(i);

        var step = PathFinder.GetStep(Pos, target, _walk, Level.Width, Level.Height);
        if (step < 0 || Occupied(step))
            return false;

        Move(step);
        return true;
    }

    private void StepRandom()
    {
        var width = Level.Width;
        var x = Pos % width;
        var y = Pos / width;
        var dir = Random.Shared.Next(8);
        int[] dx = { 1, -1, 0, 0, 1, 1, -1, -1 };
        int[] dy = { 0, 0, 1, -1, 1, -1, 1, -1 };
        var nx = x + dx[dir];
        var ny = y + dy[dir];
        if (!Level.InBounds(nx, ny))
            return;

        var step = Level.Index(nx, ny);
        if (!Level.Passable[step] || Occupied(step))
            return;

        Move(step);
    }

    private void Move(int step)
    {
        var from = Pos;
        if (Level.Map[step] == Terrain.Door)
            Level.SetTerrain(step, Terrain.OpenDoor);

        Pos = step;
        Moved?.Invoke(from, step);
    }

    private bool Occupied(int cell)
    {
        if (Dungeon.Hero.Alive && Dungeon.Hero.Pos == cell)
            return true;

        foreach (var other in Level.Mobs)
        {
            if (other != this && other.Alive && other.Pos == cell)
                return true;
        }

        return false;
    }

    private bool CanSee(int cell)
    {
        var width = Level.Width;
        var dx = Math.Abs(Pos % width - cell % width);
        var dy = Math.Abs(Pos / width - cell / width);
        if (Math.Max(dx, dy) > 8)
            return false;

        var trace = new List<int>();
        return Ballistica.Cast(Level, Pos, cell, magic: false, trace) == cell;
    }

    private void Face(int cell) => Facing = cell;

    private void Drop(int gold)
    {
        if (!Level.Heaps.TryGetValue(Pos, out var heap))
        {
            heap = new List<Item>();
            Level.Heaps[Pos] = heap;
        }

        heap.Add(new Item { Kind = ItemKind.Gold, Count = gold });
        if (Random.Shared.Next(100) < 12)
            heap.Add(new Item { Kind = ItemKind.Ration });
    }

    private int Experience() => Kind switch
    {
        MobKind.Rat => 1,
        MobKind.Gnoll => 2,
        MobKind.Crab => 3,
        MobKind.Skeleton => 5,
        MobKind.Bat => 6,
        MobKind.Brute => 8,
        _ => 1,
    };

    public static (int Hp, int Min, int Max) StatsFor(MobKind kind, int depth)
    {
        var bonus = Math.Max(0, depth / 5);
        return kind switch
        {
            MobKind.Rat => (8 + bonus, 1, 4 + bonus),
            MobKind.Gnoll => (12 + bonus * 2, 2, 6 + bonus),
            MobKind.Crab => (15 + bonus * 2, 1, 7 + bonus),
            MobKind.Skeleton => (22 + bonus * 3, 3, 9 + bonus),
            MobKind.Bat => (28 + bonus * 3, 4, 12 + bonus),
            MobKind.Brute => (40 + bonus * 4, 7, 16 + bonus),
            _ => (8, 1, 4),
        };
    }
}
