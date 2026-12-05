using PixelDungeon.Core;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Mechanics;
using PixelDungeon.Core.World;

namespace PixelDungeon.Core.Actors;

public enum Intent
{
    None,
    Move,
    Attack,
    Descend,
    Ascend,
    Throw,
}

public sealed class Hero : Actor
{
    public const int PackSize = 20;

    private bool[] _walk;
    private Item? _pendingUse;

    public Hero(Level level, int position)
    {
        Level = level;
        Pos = position;
        Facing = position;
        _walk = new bool[level.Length];
        WeaponTier = 1;
        ArmorTier = 1;
    }

    public Level Level { get; private set; }

    public int Pos { get; private set; }

    public int Facing { get; private set; }

    public int? Destination { get; private set; }

    public Intent Intent { get; private set; }

    public Mob? Target { get; private set; }

    public bool Waiting { get; private set; }

    public bool ArmingThrow { get; private set; }

    public float Speed { get; set; } = 1f;

    public int HitPoints { get; private set; } = 20;

    public int MaxHitPoints { get; private set; } = 20;

    public int Strength { get; private set; } = 10;

    public int LevelNumber { get; private set; } = 1;

    public int Experience { get; private set; }

    public int Gold { get; private set; }

    public int WeaponTier { get; private set; }

    public int ArmorTier { get; private set; }

    public bool Alive { get; private set; } = true;

    public List<Item> Pack { get; } = new();

    public int Defense
    {
        get
        {
            if (ArmorTier <= 0)
                return 0;

            var dr = Item.ArmorDr(ArmorTier);
            if (Strength < Item.StrengthNeeded(ArmorTier))
                dr /= 2;
            return dr;
        }
    }

    public bool IsReady => Alive && Destination == null && Intent == Intent.None && _pendingUse == null
        && !Waiting && !IsVisualBusy && Current != this;

    public event Action<int, int>? Moved;

    public event Action? Swung;

    public event Action? Damaged;

    public void Restore(
        int pos,
        int hp,
        int maxHp,
        int strength,
        int level,
        int experience,
        int gold,
        int weapon,
        int armor,
        IEnumerable<Item> pack)
    {
        Pos = pos;
        Facing = pos;
        HitPoints = hp;
        MaxHitPoints = maxHp;
        Strength = strength;
        LevelNumber = level;
        Experience = experience;
        Gold = gold;
        WeaponTier = weapon;
        ArmorTier = armor;
        Alive = hp > 0;
        Pack.Clear();
        Pack.AddRange(pack);
    }

    public void Enter(Level level, int position)
    {
        Level = level;
        Pos = position;
        Facing = position;
        Destination = null;
        Intent = Intent.None;
        Target = null;
        Waiting = false;
        ArmingThrow = false;
        _pendingUse = null;
        IsVisualBusy = false;
        _walk = new bool[level.Length];
    }

    public void MoveToward(int cell)
    {
        if (!Alive || cell < 0 || cell >= Level.Length)
            return;

        ArmingThrow = false;
        _pendingUse = null;
        Target = null;
        if (cell == Pos)
        {
            Intent = Intent.None;
            Destination = null;
            Waiting = true;
            return;
        }

        Waiting = false;
        Intent = Intent.Move;
        Destination = cell;
    }

    public void Handle(int cell)
    {
        if (!Alive || cell < 0 || cell >= Level.Length)
            return;

        if (!Level.Visited[cell] && !Level.IsAdjacent(Pos, cell))
        {
            Journal.Write("你還沒探索那裡。");
            return;
        }

        if (ArmingThrow)
        {
            ArmingThrow = false;
            if (!Level.FieldOfView[cell])
            {
                Journal.Write("你看不到那裡。");
                return;
            }

            Intent = Intent.Throw;
            Destination = cell;
            Waiting = false;
            Target = null;
            return;
        }

        var mob = Mob.At(cell);
        if (mob != null && (Level.FieldOfView[cell] || Level.IsAdjacent(Pos, cell)))
        {
            Waiting = false;
            Intent = Intent.Attack;
            Target = mob;
            Destination = mob.Pos;
            return;
        }

        if (cell == Level.Exit)
        {
            Waiting = false;
            Intent = Intent.Descend;
            Destination = cell;
            Target = null;
            return;
        }

        if (cell == Level.Entrance && Level.Depth > 1)
        {
            Waiting = false;
            Intent = Intent.Ascend;
            Destination = cell;
            Target = null;
            return;
        }

        MoveToward(cell);
    }

    public void Use(Item item)
    {
        if (!Alive)
            return;

        Destination = null;
        Intent = Intent.None;
        Target = null;
        Waiting = false;
        if (item.Kind == ItemKind.ToxicPotion)
        {
            ArmingThrow = true;
            Journal.Write("點一格丟出毒氣藥水。");
            return;
        }

        ArmingThrow = false;
        _pendingUse = item;
    }

    public void Hurt(int amount, string source)
    {
        if (!Alive || amount <= 0)
            return;

        HitPoints -= amount;
        Journal.Float(Pos, amount.ToString(), harm: true);
        Journal.Write($"{source}對你造成 {amount} 點傷害。");
        Damaged?.Invoke();
        if (HitPoints > 0)
            return;

        HitPoints = 0;
        Alive = false;
        Journal.Write("你死了。按 R 重新開始。");
        Dungeon.Cue("death");
        Dungeon.End(won: false);
    }

    public void Heal(int amount)
    {
        if (!Alive || amount <= 0)
            return;

        var before = HitPoints;
        HitPoints = Math.Min(MaxHitPoints, HitPoints + amount);
        var gained = HitPoints - before;
        if (gained > 0)
            Journal.Float(Pos, $"+{gained}", harm: false);
    }

    public void GainExperience(int amount)
    {
        if (!Alive || amount <= 0)
            return;

        Experience += amount;
        var need = 5 + LevelNumber * 5;
        while (Experience >= need)
        {
            Experience -= need;
            LevelNumber++;
            MaxHitPoints += 5;
            HitPoints += 5;
            Strength++;
            need = 5 + LevelNumber * 5;
            Journal.Write($"你升到 {LevelNumber} 級。生命與力量提升了。");
            Dungeon.Cue("level");
        }
    }

    protected override bool Act()
    {
        if (!Alive)
        {
            Next();
            return false;
        }

        if (_pendingUse != null)
        {
            var item = _pendingUse;
            _pendingUse = null;
            Apply(item);
            Spend(Tick / Speed);
            Next();
            return false;
        }

        if (Waiting)
        {
            Waiting = false;
            Spend(Tick / Speed);
            Next();
            return false;
        }

        if (Destination is not int target)
        {
            Next();
            return false;
        }

        if ((Intent == Intent.Descend || Intent == Intent.Ascend) && Pos == target)
        {
            Spend(Tick / Speed);
            var down = Intent == Intent.Descend;
            ClearOrder();
            Dungeon.UseStairs(down);
            Next();
            return false;
        }

        if (Intent == Intent.Throw)
        {
            ThrowAt(target);
            ClearOrder();
            Spend(Tick / Speed);
            Next();
            return false;
        }

        if (Intent == Intent.Attack)
        {
            if (Target == null || !Target.Alive)
            {
                ClearOrder();
                Next();
                return false;
            }

            target = Target.Pos;
            Destination = target;
            if (Level.IsAdjacent(Pos, target))
            {
                Strike(Target);
                Spend(Tick / Speed);
                IsVisualBusy = true;
                Swung?.Invoke();
                if (!Target.Alive)
                    ClearOrder();
                return true;
            }
        }

        if (GetCloser(target, allowEnter: Intent != Intent.Attack))
            return true;

        if (Intent == Intent.Move && !Level.IsAdjacent(Pos, target))
            Journal.Write("這裡沒有路。");

        ClearOrder();
        Next();
        return false;
    }

    private void Strike(Mob mob)
    {
        Facing = mob.Pos;
        var tier = Math.Max(1, WeaponTier);
        var min = Item.WeaponMin(tier);
        var max = Item.WeaponMax(tier);
        if (Strength < Item.StrengthNeeded(tier))
        {
            min = 1;
            max = Math.Max(1, max / 2);
        }

        var roll = Random.Shared.Next(min, max + 1);
        var defense = mob.Kind switch
        {
            MobKind.Crab => 3,
            MobKind.Brute => 2,
            _ => 0,
        };
        defense += Math.Max(0, Level.Depth / 8);
        var damage = Math.Max(0, roll - defense);
        if (damage <= 0)
        {
            Journal.Float(mob.Pos, "未中");
            Journal.Write($"你沒有打中{mob.Name}。");
            Dungeon.Cue("miss");
            return;
        }

        Dungeon.Cue("hit");
        Journal.Write($"你對{mob.Name}造成 {damage} 點傷害。");
        mob.Hurt(damage, "你");
    }

    private void ThrowAt(int cell)
    {
        var potion = Pack.FirstOrDefault(item => item.Kind == ItemKind.ToxicPotion && item.Count > 0);
        if (potion == null)
            return;

        Consume(potion);
        var trace = new List<int>();
        var hit = Ballistica.Cast(Level, Pos, cell, magic: false, trace, candidate => Mob.At(candidate) != null);
        Level.Gas?.Seed(hit, 8);
        Journal.Write("毒氣散開了。");
        Dungeon.Cue("plant");
    }

    private void Apply(Item item)
    {
        switch (item.Kind)
        {
            case ItemKind.Ration:
                Consume(item);
                var hunger = Hunger.Of(this);
                if (hunger != null)
                    hunger.Value = 0;
                Journal.Write("你吃了口糧。");
                Dungeon.Cue("eat");
                break;
            case ItemKind.HealingPotion:
                Consume(item);
                Poison.Cure(this);
                Heal(MaxHitPoints);
                Journal.Write("你喝了治療藥水。");
                Dungeon.Cue("drink");
                break;
            case ItemKind.Weapon:
                Consume(item);
                if (WeaponTier > 0)
                    Give(new Item { Kind = ItemKind.Weapon, Tier = WeaponTier });
                WeaponTier = item.Tier;
                Journal.Write(Strength < Item.StrengthNeeded(item.Tier)
                    ? $"你裝備了{item.Name}，但它對你來說太重了。"
                    : $"你裝備了{item.Name}。");
                Dungeon.Cue("item");
                break;
            case ItemKind.Armor:
                Consume(item);
                if (ArmorTier > 0)
                    Give(new Item { Kind = ItemKind.Armor, Tier = ArmorTier });
                ArmorTier = item.Tier;
                Journal.Write(Strength < Item.StrengthNeeded(item.Tier)
                    ? $"你穿上了{item.Name}，但它對你來說太重了。"
                    : $"你穿上了{item.Name}。");
                Dungeon.Cue("item");
                break;
            case ItemKind.Dewdrop:
                Consume(item);
                Heal(2);
                Dungeon.Cue("drink");
                break;
        }
    }

    private bool GetCloser(int target, bool allowEnter)
    {
        if (target == Pos)
            return false;

        int step;
        if (Level.IsAdjacent(Pos, target))
        {
            if (!allowEnter)
                return false;

            step = (Level.Passable[target] || Level.Avoid[target]) && Mob.At(target) == null ? target : -1;
        }
        else
        {
            for (var i = 0; i < _walk.Length; i++)
                _walk[i] = Level.Passable[i] && (Level.Visited[i] || i == target) && Mob.At(i) == null;

            step = PathFinder.GetStep(Pos, target, _walk, Level.Width, Level.Height);
            if (step >= 0 && Mob.At(step) != null)
                step = -1;
        }

        if (step < 0 || step == Pos)
            return false;

        Step(step);
        Spend(Tick / Speed);
        return true;
    }

    private void Step(int step)
    {
        var from = Pos;
        if (Level.Map[step] == Terrain.Door)
        {
            Level.SetTerrain(step, Terrain.OpenDoor);
            Dungeon.Cue("door");
        }

        Pos = step;
        Facing = step;
        if (Level.Plants.TryGetValue(step, out var plant))
        {
            Level.Plants.Remove(step);
            TouchPlant(plant);
        }

        Pickup(step);
        Level.UpdateFov(Pos);
        IsVisualBusy = true;
        Dungeon.Cue("step");
        Moved?.Invoke(from, step);
    }

    private void TouchPlant(Plant plant)
    {
        Dungeon.Cue("plant");
        if (plant.Kind == PlantKind.Sungrass)
        {
            Poison.Cure(this);
            Heal(6);
            Journal.Write("太陽草治好了你。");
            return;
        }

        Heal(3);
        Journal.Write("你踩到露水草，傷口緩和了一些。");
    }

    private void Pickup(int cell)
    {
        if (!Level.Heaps.TryGetValue(cell, out var heap))
            return;

        for (var i = heap.Count - 1; i >= 0; i--)
        {
            var item = heap[i];
            if (item.Kind == ItemKind.Gold)
            {
                Gold += item.Count;
                heap.RemoveAt(i);
                Journal.Write($"你撿到 {item.Count} 枚金幣。");
                Journal.Float(cell, $"+{item.Count}");
                Dungeon.Cue("gold");
                continue;
            }

            if (item.Kind == ItemKind.Amulet)
            {
                heap.RemoveAt(i);
                Journal.Write("你拿到護身符。地牢的最深處已經沒有路了。");
                Dungeon.Cue("level");
                Dungeon.End(won: true);
                continue;
            }

            if (item.Kind == ItemKind.Dewdrop)
            {
                heap.RemoveAt(i);
                Heal(item.Count + 1);
                Dungeon.Cue("drink");
                continue;
            }

            if (!Give(item))
            {
                Journal.Write("背包滿了。");
                break;
            }

            heap.RemoveAt(i);
            Journal.Write($"你撿起了{item.Name}。");
            Dungeon.Cue("item");
        }

        if (heap.Count == 0)
            Level.Heaps.Remove(cell);
    }

    public bool Give(Item item)
    {
        if (item.Stacks)
        {
            var existing = Pack.FirstOrDefault(other => other.Kind == item.Kind && other.Tier == item.Tier);
            if (existing != null)
            {
                existing.Count += item.Count;
                return true;
            }
        }

        if (Pack.Count >= PackSize)
            return false;

        Pack.Add(item);
        return true;
    }

    private void Consume(Item item)
    {
        item.Count--;
        if (item.Count <= 0)
            Pack.Remove(item);
    }

    private void ClearOrder()
    {
        Intent = Intent.None;
        Destination = null;
        Target = null;
        Waiting = false;
    }
}
