using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.World;

namespace PixelDungeon.Core.Levels;

public static class Populator
{
    public static void Fill(Level level, Random rng)
    {
        var spots = OpenSpots(level);
        Shuffle(spots, rng);

        var mobs = Math.Clamp(2 + level.Depth / 2, 2, 8);
        for (var i = 0; i < mobs && spots.Count > 0; i++)
        {
            var cell = spots[^1];
            spots.RemoveAt(spots.Count - 1);
            var mob = new Mob(level, PickMob(rng, level.Depth), cell);
            level.Mobs.Add(mob);
        }

        PlaceItems(level, rng, spots);
        if (level.Depth >= 25)
            Drop(level, level.Exit, new Item { Kind = ItemKind.Amulet });
    }

    private static void PlaceItems(Level level, Random rng, List<int> spots)
    {
        var tier = Math.Clamp(1 + (level.Depth - 1) / 5, 1, 5);
        var piles = Math.Clamp(2 + level.Depth / 4, 2, 6);
        for (var i = 0; i < piles && spots.Count > 0; i++)
        {
            var cell = Take(spots);
            var roll = rng.Next(100);
            if (roll < 34)
                Drop(level, cell, new Item { Kind = ItemKind.Ration });
            else if (roll < 58)
                Drop(level, cell, new Item { Kind = ItemKind.HealingPotion });
            else if (roll < 70)
                Drop(level, cell, new Item { Kind = ItemKind.ToxicPotion });
            else
                Drop(level, cell, new Item { Kind = ItemKind.Gold, Count = rng.Next(2, 8 + level.Depth) });
        }

        if (rng.Next(100) < 55 && spots.Count > 0)
            Drop(level, Take(spots), new Item { Kind = ItemKind.Weapon, Tier = tier });
        if (rng.Next(100) < 55 && spots.Count > 0)
            Drop(level, Take(spots), new Item { Kind = ItemKind.Armor, Tier = tier });

        var plants = 1 + rng.Next(2);
        for (var i = 0; i < plants && spots.Count > 0; i++)
        {
            var cell = Take(spots);
            var kind = rng.Next(2) == 0 ? PlantKind.Dewcatcher : PlantKind.Sungrass;
            level.Plants[cell] = new Plant(kind, cell);
        }
    }

    private static List<int> OpenSpots(Level level)
    {
        var spots = new List<int>();
        var width = level.Width;
        var entranceX = level.Entrance % width;
        var entranceY = level.Entrance / width;
        for (var cell = 0; cell < level.Length; cell++)
        {
            if (!IsFloor(level.Map[cell]) || cell == level.Entrance || cell == level.Exit)
                continue;

            var x = cell % width;
            var y = cell / width;
            if (Math.Max(Math.Abs(x - entranceX), Math.Abs(y - entranceY)) <= 4)
                continue;
            if (OpenNeighbors(level, x, y) < 3)
                continue;

            spots.Add(cell);
        }

        return spots;
    }

    private static int OpenNeighbors(Level level, int x, int y)
    {
        var count = 0;
        if (IsRoomFloor(level, x - 1, y)) count++;
        if (IsRoomFloor(level, x + 1, y)) count++;
        if (IsRoomFloor(level, x, y - 1)) count++;
        if (IsRoomFloor(level, x, y + 1)) count++;
        return count;
    }

    private static bool IsRoomFloor(Level level, int x, int y)
    {
        if (!level.InBounds(x, y))
            return false;

        return IsFloor(level.Map[level.Index(x, y)]);
    }

    private static bool IsFloor(int terrain) => terrain is Terrain.Empty or Terrain.Grass or Terrain.EmptyDeco
        or Terrain.HighGrass or Terrain.EmptySp or Terrain.EmptyWell or Terrain.Embers;

    private static MobKind PickMob(Random rng, int depth)
    {
        var roll = rng.Next(100);
        if (depth >= 15 && roll < 40)
            return MobKind.Brute;
        if (depth >= 10 && roll < 55)
            return MobKind.Bat;
        if (depth >= 7 && roll < 60)
            return MobKind.Skeleton;
        if (depth >= 4 && roll < 65)
            return MobKind.Crab;
        if (depth >= 2 && roll < 70)
            return MobKind.Gnoll;
        return MobKind.Rat;
    }

    private static void Drop(Level level, int cell, Item item)
    {
        if (!level.Heaps.TryGetValue(cell, out var heap))
        {
            heap = new List<Item>();
            level.Heaps[cell] = heap;
        }

        heap.Add(item);
    }

    private static int Take(List<int> spots)
    {
        var cell = spots[^1];
        spots.RemoveAt(spots.Count - 1);
        return cell;
    }

    private static void Shuffle(List<int> values, Random rng)
    {
        for (var i = values.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (values[i], values[j]) = (values[j], values[i]);
        }
    }
}
