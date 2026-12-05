namespace PixelDungeon.Core.Actors;

/// <summary>
/// Turn scheduler. Each actor has a timestamp; <see cref="Process"/> always
/// runs the earliest one. <see cref="Spend"/> pushes that timestamp forward.
/// Returning false from <see cref="Act"/> yields until the next call (the hero
/// waiting for input). A visually busy actor is left in place so the animation
/// can finish before the next action.
/// </summary>
public abstract class Actor
{
    public const float Tick = 1f;

    private static readonly List<Actor> All = new();
    private static Actor? _current;
    private static float _now;
    private static int _nextId = 1;

    protected Actor()
    {
        Id = _nextId++;
    }

    public int Id { get; }

    public float Time { get; private set; }

    /// <summary>
    /// Set by the presentation layer while a step animation is playing.
    /// The scheduler will not start this actor's next action until it clears.
    /// </summary>
    public bool IsVisualBusy { get; set; }

    public static float Now => _now;

    public static Actor? Current => _current;

    public static bool Halted { get; set; }

    public float Cooldown => Time - _now;

    protected abstract bool Act();

    protected void Spend(float time)
    {
        Time += time;
    }

    protected void Postpone(float time)
    {
        if (Time < _now + time)
            Time = _now + time;
    }

    protected void Deactivate()
    {
        Time = float.MaxValue;
    }

    public void Next()
    {
        if (_current == this)
            _current = null;
    }

    protected virtual void OnAdd()
    {
    }

    protected virtual void OnRemove()
    {
    }

    public static void Clear()
    {
        All.Clear();
        _current = null;
        _now = 0;
        _nextId = 1;
        Halted = false;
    }

    public static void Add(Actor actor) => Add(actor, _now);

    public static void AddDelayed(Actor actor, float delay) => Add(actor, _now + delay);

    public static IReadOnlyList<Actor> Roster => All;

    public static void Remove(Actor actor)
    {
        if (!All.Remove(actor))
            return;

        actor.OnRemove();
        if (_current == actor)
            _current = null;
    }

    public static void Retain(IEnumerable<Actor> keep)
    {
        var held = new HashSet<Actor>(keep);
        for (var i = All.Count - 1; i >= 0; i--)
        {
            if (held.Contains(All[i]))
                continue;

            var actor = All[i];
            All.RemoveAt(i);
            actor.OnRemove();
        }

        _current = null;
        _now = 0;
        foreach (var actor in All)
            actor.Time = 0;
    }

    public static void Process()
    {
        if (_current != null)
            return;

        var guard = 0;
        while (guard++ < 10_000)
        {
            Actor? next = null;
            foreach (var actor in All)
            {
                if (next == null || actor.Time < next.Time || (actor.Time == next.Time && actor.Id < next.Id))
                    next = actor;
            }

            if (next == null || next.IsVisualBusy)
                return;

            var timeBefore = next.Time;
            if (Halted)
                return;

            _now = next.Time;
            _current = next;
            var again = next.Act();
            if (Halted)
            {
                _current = null;
                return;
            }
            if (!again)
                return;

            _current = null;
            if (next.IsVisualBusy || next.Time <= timeBefore)
                return;
        }
    }

    private static void Add(Actor actor, float time)
    {
        if (All.Contains(actor))
            return;

        All.Add(actor);
        actor.Time += time;
        actor.OnAdd();
    }
}
