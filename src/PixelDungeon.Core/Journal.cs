namespace PixelDungeon.Core;

public static class Journal
{
    public static event Action<string>? Logged;

    public static event Action<int, string, bool>? Floated;

    public static void Write(string message) => Logged?.Invoke(message);

    public static void Float(int cell, string text, bool harm = false) => Floated?.Invoke(cell, text, harm);
}
