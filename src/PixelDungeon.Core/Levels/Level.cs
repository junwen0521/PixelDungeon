using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.Mechanics;
using PixelDungeon.Core.World;

namespace PixelDungeon.Core.Levels;

public class Level
{
    public const int DefaultWidth = 32;
    public const int DefaultHeight = 32;

    public Level(int width, int height)
    {
        Width = width;
        Height = height;
        Length = width * height;
        Map = new int[Length];
        Visited = new bool[Length];
        FieldOfView = new bool[Length];
        Passable = new bool[Length];
        LosBlocking = new bool[Length];
        Avoid = new bool[Length];
    }

    public int Width { get; }

    public int Height { get; }

    public int Length { get; }

    public int[] Map { get; }

    public bool[] Visited { get; }

    public bool[] FieldOfView { get; }

    public bool[] Passable { get; }

    public bool[] LosBlocking { get; }

    public bool[] Avoid { get; }

    public int Entrance { get; set; }

    public int Exit { get; set; }

    public int Depth { get; set; } = 1;

    public int ViewDistance { get; set; } = 8;

    public List<Mob> Mobs { get; } = new();

    public Dictionary<int, List<Item>> Heaps { get; } = new();

    public Dictionary<int, Plant> Plants { get; } = new();

    public ToxicGas? Gas { get; set; }

    public int Index(int x, int y) => y * Width + x;

    public bool InBounds(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;

    public bool IsAdjacent(int a, int b)
    {
        var ax = a % Width;
        var ay = a / Width;
        var bx = b % Width;
        var by = b / Width;
        var dx = Math.Abs(ax - bx);
        var dy = Math.Abs(ay - by);
        return dx <= 1 && dy <= 1 && (dx | dy) != 0;
    }

    public void BuildFlags()
    {
        for (var i = 0; i < Length; i++)
            ApplyFlags(i);

        SealBorder();
    }

    public void SetTerrain(int cell, int terrain)
    {
        Map[cell] = terrain;
        ApplyFlags(cell);
    }

    public void UpdateFov(int origin)
    {
        var x = origin % Width;
        var y = origin / Width;
        ShadowCaster.Cast(x, y, FieldOfView, LosBlocking, Width, Height, ViewDistance);
        for (var i = 0; i < Length; i++)
        {
            if (FieldOfView[i])
                Visited[i] = true;
        }
    }

    private void ApplyFlags(int cell)
    {
        var flags = Terrain.Flags[Map[cell]];
        Passable[cell] = (flags & Terrain.Passable) != 0;
        LosBlocking[cell] = (flags & Terrain.LosBlocking) != 0;
        Avoid[cell] = (flags & Terrain.Avoid) != 0;
    }

    private void SealBorder()
    {
        for (var x = 0; x < Width; x++)
        {
            Block(x);
            Block((Height - 1) * Width + x);
        }

        for (var y = 0; y < Height; y++)
        {
            Block(y * Width);
            Block(y * Width + Width - 1);
        }
    }

    private void Block(int cell)
    {
        Passable[cell] = false;
        Avoid[cell] = false;
    }
}
