using System.Text.Json;
using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.World;

namespace PixelDungeon.Core;

public static class SaveGame
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = false };

    public static string Path => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PixelDungeon",
        "save.json");

    public static void Write()
    {
        if (Dungeon.Hero == null || Dungeon.Level == null)
            return;

        var hero = Dungeon.Hero;
        var level = Dungeon.Level;
        var data = new SaveData
        {
            Seed = Dungeon.Seed,
            Depth = level.Depth,
            Won = Dungeon.Won,
            Over = Dungeon.Over,
            Entrance = level.Entrance,
            Exit = level.Exit,
            Map = level.Map.ToArray(),
            Visited = level.Visited.ToArray(),
            Hero = new HeroData
            {
                Pos = hero.Pos,
                Hp = hero.HitPoints,
                MaxHp = hero.MaxHitPoints,
                Strength = hero.Strength,
                Level = hero.LevelNumber,
                Experience = hero.Experience,
                Gold = hero.Gold,
                Hunger = Hunger.Of(hero)?.Value ?? 0,
                Poison = Poison.Of(hero)?.Left ?? 0,
                Weapon = hero.WeaponTier,
                Armor = hero.ArmorTier,
                Pack = hero.Pack.Select(item => new ItemData { Kind = item.Kind, Tier = item.Tier, Count = item.Count }).ToList(),
            },
        };

        foreach (var mob in level.Mobs)
        {
            if (!mob.Alive)
                continue;

            data.Mobs.Add(new MobData
            {
                Kind = mob.Kind,
                Pos = mob.Pos,
                Hp = mob.HitPoints,
                State = mob.State,
                LastSeen = mob.LastSeen,
            });
        }

        foreach (var (cell, heap) in level.Heaps)
        {
            data.Heaps.Add(new HeapData
            {
                Cell = cell,
                Items = heap.Select(item => new ItemData { Kind = item.Kind, Tier = item.Tier, Count = item.Count }).ToList(),
            });
        }

        foreach (var plant in level.Plants.Values)
            data.Plants.Add(new PlantData { Cell = plant.Cell, Kind = plant.Kind });

        if (level.Gas != null)
        {
            foreach (var (cell, amount) in level.Gas.Cells)
                data.Gas.Add(new GasData { Cell = cell, Amount = amount });
        }

        var directory = System.IO.Path.GetDirectoryName(Path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        File.WriteAllText(Path, JsonSerializer.Serialize(data, Options));
    }

    public static SaveData? Read()
    {
        if (!File.Exists(Path))
            return null;

        var data = JsonSerializer.Deserialize<SaveData>(File.ReadAllText(Path), Options);
        if (data == null || data.Version != 1 || data.Map == null || data.Visited == null
            || data.Map.Length != Level.DefaultWidth * Level.DefaultHeight
            || data.Visited.Length != data.Map.Length)
            return null;

        return data;
    }

    public static Level LevelFrom(SaveData data)
    {
        var level = new Level(Level.DefaultWidth, Level.DefaultHeight)
        {
            Depth = data.Depth,
            Entrance = data.Entrance,
            Exit = data.Exit,
        };
        Array.Copy(data.Map, level.Map, level.Map.Length);
        Array.Copy(data.Visited, level.Visited, level.Visited.Length);
        level.BuildFlags();

        foreach (var mob in data.Mobs)
        {
            var actor = new Mob(level, mob.Kind, mob.Pos);
            actor.RestoreVitals(mob.Hp, mob.State, mob.LastSeen);
            level.Mobs.Add(actor);
        }

        foreach (var heap in data.Heaps)
        {
            level.Heaps[heap.Cell] = heap.Items
                .Select(item => new Item { Kind = item.Kind, Tier = item.Tier, Count = item.Count })
                .ToList();
        }

        foreach (var plant in data.Plants)
            level.Plants[plant.Cell] = new Plant(plant.Kind, plant.Cell);

        var gas = new ToxicGas(level);
        gas.Restore(data.Gas.Select(cell => (cell.Cell, cell.Amount)));
        level.Gas = gas;
        return level;
    }

    public static Hero HeroFrom(SaveData data, Level level)
    {
        var hero = new Hero(level, data.Hero.Pos);
        hero.Restore(
            data.Hero.Pos,
            data.Hero.Hp,
            data.Hero.MaxHp,
            data.Hero.Strength,
            data.Hero.Level,
            data.Hero.Experience,
            data.Hero.Gold,
            data.Hero.Weapon,
            data.Hero.Armor,
            data.Hero.Pack.Select(item => new Item { Kind = item.Kind, Tier = item.Tier, Count = item.Count }));
        Actor.Add(hero);
        var hunger = new Hunger(hero) { Value = data.Hero.Hunger };
        Actor.Add(hunger);
        if (data.Hero.Poison > 0)
            Actor.Add(new Poison(hero, data.Hero.Poison));
        return hero;
    }
}

public sealed class SaveData
{
    public int Version { get; set; } = 1;

    public int Seed { get; set; }

    public int Depth { get; set; }

    public bool Won { get; set; }

    public bool Over { get; set; }

    public int Entrance { get; set; }

    public int Exit { get; set; }

    public int[] Map { get; set; } = Array.Empty<int>();

    public bool[] Visited { get; set; } = Array.Empty<bool>();

    public HeroData Hero { get; set; } = new();

    public List<MobData> Mobs { get; set; } = new();

    public List<HeapData> Heaps { get; set; } = new();

    public List<PlantData> Plants { get; set; } = new();

    public List<GasData> Gas { get; set; } = new();
}

public sealed class HeroData
{
    public int Pos { get; set; }

    public int Hp { get; set; }

    public int MaxHp { get; set; }

    public int Strength { get; set; }

    public int Level { get; set; }

    public int Experience { get; set; }

    public int Gold { get; set; }

    public int Hunger { get; set; }

    public int Poison { get; set; }

    public int Weapon { get; set; }

    public int Armor { get; set; }

    public List<ItemData> Pack { get; set; } = new();
}

public sealed class ItemData
{
    public ItemKind Kind { get; set; }

    public int Tier { get; set; }

    public int Count { get; set; }
}

public sealed class MobData
{
    public MobKind Kind { get; set; }

    public int Pos { get; set; }

    public int Hp { get; set; }

    public MobState State { get; set; }

    public int LastSeen { get; set; }
}

public sealed class HeapData
{
    public int Cell { get; set; }

    public List<ItemData> Items { get; set; } = new();
}

public sealed class PlantData
{
    public int Cell { get; set; }

    public PlantKind Kind { get; set; }
}

public sealed class GasData
{
    public int Cell { get; set; }

    public int Amount { get; set; }
}
