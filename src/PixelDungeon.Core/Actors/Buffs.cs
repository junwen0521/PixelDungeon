using PixelDungeon.Core;

namespace PixelDungeon.Core.Actors;

public sealed class Hunger : Actor
{
    public Hunger(Hero hero)
    {
        Hero = hero;
    }

    public Hero Hero { get; }

    public int Value { get; set; }

    public bool Starving => Value >= 80;

    public static Hunger? Of(Hero hero)
    {
        foreach (var actor in Roster)
        {
            if (actor is Hunger hunger && hunger.Hero == hero)
                return hunger;
        }

        return null;
    }

    protected override bool Act()
    {
        if (!Hero.Alive)
        {
            Spend(Tick);
            return true;
        }

        if (Value < 100)
            Value++;

        if (Value == 80)
            Journal.Write("你餓了。");

        if (Value >= 90 && Value % 4 == 0)
            Hero.Hurt(1, "飢餓");

        Spend(Tick);
        return true;
    }
}

public sealed class Regeneration : Actor
{
    private int _cooldown = 8;

    public Regeneration(Hero hero)
    {
        Hero = hero;
    }

    public Hero Hero { get; }

    public static Regeneration? Of(Hero hero)
    {
        foreach (var actor in Roster)
        {
            if (actor is Regeneration regen && regen.Hero == hero)
                return regen;
        }

        return null;
    }

    protected override bool Act()
    {
        var hunger = Hunger.Of(Hero);
        if (Hero.Alive && Hero.HitPoints < Hero.MaxHitPoints && (hunger == null || hunger.Value < 60))
            Hero.Heal(1);

        Spend(_cooldown);
        return true;
    }
}

public sealed class Poison : Actor
{
    public Poison(Hero hero, int turns)
    {
        Hero = hero;
        Left = turns;
    }

    public Hero Hero { get; }

    public int Left { get; set; }

    public static Poison? Of(Hero hero)
    {
        foreach (var actor in Roster)
        {
            if (actor is Poison poison && poison.Hero == hero)
                return poison;
        }

        return null;
    }

    public static void Apply(Hero hero, int turns)
    {
        var current = Of(hero);
        if (current == null)
        {
            Add(new Poison(hero, turns));
            Journal.Write("你中毒了。");
            return;
        }

        current.Left = Math.Max(current.Left, turns);
    }

    public static void Cure(Hero hero)
    {
        var current = Of(hero);
        if (current != null)
            Remove(current);
    }

    protected override bool Act()
    {
        if (!Hero.Alive || Left <= 0)
        {
            Remove(this);
            return true;
        }

        Hero.Hurt(1 + Math.Max(0, Dungeon.Level.Depth / 8), "毒素");
        Left--;
        if (Left <= 0)
        {
            Remove(this);
            return true;
        }

        Spend(Tick);
        return true;
    }
}
