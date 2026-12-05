using PixelDungeon.Core;
using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.Levels;
using PixelDungeon.Core.Mechanics;

namespace PixelDungeon.Game;

public static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--check")
        {
            RunCheck();
            return;
        }

        using var game = new PixelDungeonGame();
        game.Run();
    }

    private static void RunCheck()
    {
        for (var seed = 1; seed <= 200; seed++)
            WalkSeed(seed);

        Console.WriteLine("check ok seeds=1..200");
    }

    private static void WalkSeed(int seed)
    {
        Dungeon.StartNewGame(seed);
        var level = Dungeon.Level;
        var hero = Dungeon.Hero;
        if (level.Map[level.Entrance] != Terrain.Entrance)
            throw new InvalidOperationException($"Seed {seed}: entrance tile was not set.");
        if (!level.Passable[level.Exit])
            throw new InvalidOperationException($"Seed {seed}: exit is not walkable.");
        if (seed == 1 && level.Mobs.Count == 0)
            throw new InvalidOperationException("Seed 1 did not spawn a mob.");

        var seen = 0;
        for (var i = 0; i < level.Length; i++)
        {
            if (level.FieldOfView[i])
                seen++;
        }

        if (seen < 20)
            throw new InvalidOperationException($"Seed {seed}: field of view is too small ({seen}).");

        foreach (var actor in Actor.Roster.ToArray())
        {
            if (actor is not Hero)
                Actor.Remove(actor);
        }

        level.Mobs.Clear();
        Array.Fill(level.Visited, true);
        hero.MoveToward(level.Exit);
        var guard = 0;
        while (hero.Pos != level.Exit && guard < 400)
        {
            hero.IsVisualBusy = false;
            Actor.Process();
            guard++;
            if (hero.Destination == null && hero.Pos != level.Exit)
                throw new InvalidOperationException($"Seed {seed}: hero stopped at {hero.Pos} before the exit {level.Exit}.");
        }

        if (hero.Pos != level.Exit)
            throw new InvalidOperationException($"Seed {seed}: hero did not reach the exit.");

        if (seed != 1)
            return;

        var pos = hero.Pos;
        Dungeon.Save();
        if (!Dungeon.Load() || Dungeon.Hero.Pos != pos || Dungeon.Level.Depth != 1)
            throw new InvalidOperationException("Save and load did not restore the hero.");

        var deeper = SimpleLevel.Build(seed, 2);
        if (deeper.Depth != 2 || deeper.Mobs.Count == 0 || !PathFinder.Reaches(deeper.Entrance, deeper.Exit, deeper.Passable, deeper.Width, deeper.Height))
            throw new InvalidOperationException("Depth 2 did not connect or spawn.");

        var last = SimpleLevel.Build(seed, 25);
        if (!last.Heaps.TryGetValue(last.Exit, out var heap) || !heap.Exists(item => item.Kind == ItemKind.Amulet))
            throw new InvalidOperationException("Depth 25 is missing the amulet.");

        var trace = new List<int>();
        var landed = Ballistica.Cast(level, level.Entrance, level.Exit, magic: false, trace);
        if (trace.Count == 0 || trace[0] != level.Entrance || landed < 0)
            throw new InvalidOperationException("Ballistica did not start at the entrance.");
    }
}
