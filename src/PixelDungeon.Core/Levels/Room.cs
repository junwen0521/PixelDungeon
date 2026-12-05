namespace PixelDungeon.Core.Levels;

public sealed class Room
{
    public Room(int left, int top, int right, int bottom)
    {
        Left = left;
        Top = top;
        Right = right;
        Bottom = bottom;
    }

    public int Left { get; }

    public int Top { get; }

    public int Right { get; }

    public int Bottom { get; }

    public int CenterX => (Left + Right) / 2;

    public int CenterY => (Top + Bottom) / 2;

    public bool Contains(int x, int y) => x >= Left && x <= Right && y >= Top && y <= Bottom;
}
