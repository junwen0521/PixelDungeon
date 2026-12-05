namespace PixelDungeon.Core.Items;

public enum ItemKind
{
    Gold,
    Ration,
    HealingPotion,
    ToxicPotion,
    Dewdrop,
    Weapon,
    Armor,
    Amulet,
}

public sealed class Item
{
    public ItemKind Kind { get; set; }

    public int Tier { get; set; } = 1;

    public int Count { get; set; } = 1;

    public bool Stacks => Kind is ItemKind.Ration or ItemKind.HealingPotion or ItemKind.ToxicPotion or ItemKind.Gold;

    public string Name => Kind switch
    {
        ItemKind.Gold => "金幣",
        ItemKind.Ration => "口糧",
        ItemKind.HealingPotion => "治療藥水",
        ItemKind.ToxicPotion => "毒氣藥水",
        ItemKind.Dewdrop => "露水",
        ItemKind.Weapon => WeaponName(Tier),
        ItemKind.Armor => ArmorName(Tier),
        ItemKind.Amulet => "護身符",
        _ => "物品",
    };

    public static int WeaponMin(int tier) => 1 + tier;

    public static int WeaponMax(int tier) => 4 + tier * 3;

    public static int ArmorDr(int tier) => tier * 2;

    public static int StrengthNeeded(int tier) => 8 + tier * 2;

    private static string WeaponName(int tier) => tier switch
    {
        1 => "短劍",
        2 => "手斧",
        3 => "戰鎚",
        4 => "巨斧",
        _ => "大劍",
    };

    private static string ArmorName(int tier) => tier switch
    {
        1 => "布甲",
        2 => "皮甲",
        3 => "鎖甲",
        4 => "鱗甲",
        _ => "板甲",
    };
}
