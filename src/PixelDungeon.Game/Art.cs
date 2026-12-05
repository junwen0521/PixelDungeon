using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.World;

namespace PixelDungeon.Game;

public static class Art
{
    public static int ItemFrame(Item item) => item.Kind switch
    {
        ItemKind.Gold => 14,
        ItemKind.Ration => 4,
        ItemKind.HealingPotion => 57,
        ItemKind.ToxicPotion => 59,
        ItemKind.Dewdrop => 81,
        ItemKind.Amulet => 87,
        ItemKind.Weapon => item.Tier switch
        {
            1 => 2,
            2 => 22,
            3 => 23,
            4 => 30,
            _ => 21,
        },
        ItemKind.Armor => 23 + Math.Clamp(item.Tier, 1, 5),
        _ => 0,
    };

    public static int PlantFrame(PlantKind kind) => kind == PlantKind.Sungrass ? 4 : 0;

    public static (int Width, int Height, int[] Idle, int[] Run) MobFilm(MobKind kind) => kind switch
    {
        MobKind.Rat => (16, 15, new[] { 0, 0, 0, 1 }, new[] { 6, 7, 8, 9, 10 }),
        MobKind.Gnoll => (12, 15, new[] { 0, 0, 0, 1, 0, 0, 1, 1 }, new[] { 4, 5, 6, 7 }),
        MobKind.Crab => (16, 16, new[] { 0, 1, 0, 2 }, new[] { 3, 4, 5, 6 }),
        MobKind.Skeleton => (12, 15, new[] { 0, 0, 0, 1, 2, 3 }, new[] { 4, 5, 6, 7, 8, 9 }),
        MobKind.Bat => (15, 15, new[] { 0, 1 }, new[] { 0, 1 }),
        MobKind.Brute => (12, 16, new[] { 0, 0, 0, 1, 0, 0, 1, 1 }, new[] { 4, 5, 6, 7 }),
        _ => (16, 16, new[] { 0 }, new[] { 0 }),
    };
}
