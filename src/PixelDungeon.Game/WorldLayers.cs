using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PixelDungeon.Core.Levels;
using PixelDungeon.Render;

namespace PixelDungeon.Game;

public sealed class PropLayer : Visual
{
    private Rectangle[] _items = Array.Empty<Rectangle>();
    private Rectangle[] _plants = Array.Empty<Rectangle>();

    public Level? Level { get; set; }

    public Texture2D? Items { get; set; }

    public Texture2D? Plants { get; set; }

    public void Bind()
    {
        if (Items != null)
            _items = TextureFilm.Grid(Items.Width, Items.Height, 16, 16);
        if (Plants != null)
            _plants = TextureFilm.Grid(Plants.Width, Plants.Height, 16, 16);
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        var level = Level;
        if (level == null)
            return;

        foreach (var plant in level.Plants.Values)
        {
            if (!level.Visited[plant.Cell] || Plants == null)
                continue;

            DrawFrame(spriteBatch, Plants, _plants, Art.PlantFrame(plant.Kind), plant.Cell, level.Width);
        }

        foreach (var (cell, heap) in level.Heaps)
        {
            if (heap.Count == 0 || !level.Visited[cell] || Items == null)
                continue;

            DrawFrame(spriteBatch, Items, _items, Art.ItemFrame(heap[^1]), cell, level.Width);
        }
    }

    private static void DrawFrame(SpriteBatch spriteBatch, Texture2D texture, Rectangle[] frames, int index, int cell, int mapWidth)
    {
        if (frames.Length == 0)
            return;

        if ((uint)index >= (uint)frames.Length)
            index %= frames.Length;

        var x = cell % mapWidth;
        var y = cell / mapWidth;
        spriteBatch.Draw(texture, new Rectangle(x * 16, y * 16, 16, 16), frames[index], Color.White);
    }
}

public sealed class GasLayer : Visual
{
    private readonly Texture2D _pixel;

    public GasLayer(Texture2D pixel)
    {
        _pixel = pixel;
    }

    public Level? Level { get; set; }

    public override void Draw(SpriteBatch spriteBatch)
    {
        var level = Level;
        if (level?.Gas == null)
            return;

        foreach (var (cell, amount) in level.Gas.Cells)
        {
            if ((uint)cell >= (uint)level.Length || !level.FieldOfView[cell] || amount <= 0)
                continue;

            var alpha = (byte)Math.Clamp(50 + amount * 12, 50, 170);
            var color = new Color((byte)(30 * alpha / 255), (byte)(150 * alpha / 255), (byte)(40 * alpha / 255), alpha);
            var x = cell % level.Width;
            var y = cell / level.Width;
            spriteBatch.Draw(_pixel, new Rectangle(x * 16, y * 16, 16, 16), color);
        }
    }
}
