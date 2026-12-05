using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.World;

namespace PixelDungeon.Core;

public static class Dungeon
{
    public static Level Level { get; private set; } = null!;

    public static Hero Hero { get; private set; } = null!;

    public static int Seed { get; private set; }

    public static bool Over { get; private set; }

    public static bool Won { get; private set; }

    public static event Action? Changed;

    public static event Action<string>? Sound;

    public static void Cue(string name) => Sound?.Invoke(name);

    public static void End(bool won)
    {
        Over = true;
        Won = won;
        Actor.Halted = true;
    }

    public static void StartNewGame(int? seed = null)
    {
        Actor.Clear();
        Over = false;
        Won = false;
        Seed = seed ?? Random.Shared.Next();
        Level = SimpleLevel.Build(Seed, 1);
        Hero = new Hero(Level, Level.Entrance);
        Hero.Give(new Item { Kind = ItemKind.Ration });
        Hero.Give(new Item { Kind = ItemKind.HealingPotion });
        BindFloor(Hero);
        Journal.Write("你走進了地牢。");
        Changed?.Invoke();
    }

    public static void UseStairs(bool down)
    {
        if (Over || Hero == null || !Hero.Alive)
            return;

        var next = Level.Depth + (down ? 1 : -1);
        if (next < 1)
        {
            Journal.Write("上面是地面。");
            return;
        }

        if (next > 25)
        {
            Journal.Write("下面沒有路了。");
            return;
        }

        var hero = Hero;
        var keep = Keep(hero);
        Actor.Retain(keep);
        Level = SimpleLevel.Build(Seed, next);
        hero.Enter(Level, down ? Level.Entrance : Level.Exit);
        BindActors(hero);
        Level.UpdateFov(hero.Pos);
        Journal.Write(down ? $"你下降到第 {next} 層。" : $"你回到第 {next} 層。");
        Cue("descend");
        SaveGame.Write();
        Changed?.Invoke();
    }

    public static bool Load()
    {
        var data = SaveGame.Read();
        if (data == null)
        {
            Journal.Write("沒有存檔。");
            return false;
        }

        Actor.Clear();
        Over = data.Over;
        Won = data.Won;
        Seed = data.Seed;
        Level = SaveGame.LevelFrom(data);
        Hero = SaveGame.HeroFrom(data, Level);
        BindActors(Hero);
        Level.UpdateFov(Hero.Pos);
        Actor.Halted = Over;
        Journal.Write(Over ? (Won ? "你已經帶著護身符離開了。" : "這份存檔停在死亡。按 R 重新開始。") : "讀取存檔。");
        Changed?.Invoke();
        return true;
    }

    public static void Save() => SaveGame.Write();

    private static void BindFloor(Hero hero)
    {
        BindActors(hero);
        Level.UpdateFov(hero.Pos);
    }

    private static void BindActors(Hero hero)
    {
        Actor.Add(hero);
        if (Hunger.Of(hero) == null)
            Actor.Add(new Hunger(hero));
        if (Regeneration.Of(hero) == null)
            Actor.Add(new Regeneration(hero));
        Level.Gas ??= new ToxicGas(Level);
        Level.Gas.Bind(Level);
        Actor.Add(Level.Gas);
        foreach (var mob in Level.Mobs)
            Actor.Add(mob);
    }

    private static List<Actor> Keep(Hero hero)
    {
        var keep = new List<Actor> { hero };
        if (Hunger.Of(hero) is { } hunger)
            keep.Add(hunger);
        if (Regeneration.Of(hero) is { } regen)
            keep.Add(regen);
        if (Poison.Of(hero) is { } poison)
            keep.Add(poison);
        return keep;
    }
}
