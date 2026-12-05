using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PixelDungeon.Render;

public sealed class Tilemap : Visual
{
    public Texture2D? Texture { get; set; }

    public Rectangle[] Frames { get; set; } = Array.Empty<Rectangle>();

    public int[]? Map { get; set; }

    public int MapWidth { get; set; }

    public int MapHeight { get; set; }

    public int CellSize { get; set; } = 16;

    public override void Draw(SpriteBatch spriteBatch)
    {
        if (Texture == null || Map == null || Frames.Length == 0 || CellSize <= 0)
            return;

        var camera = Camera.Main;
        var x0 = 0;
        var y0 = 0;
        var x1 = MapWidth;
        var y1 = MapHeight;
        if (camera != null)
        {
            x0 = Math.Clamp((int)camera.ScrollX / CellSize, 0, MapWidth);
            y0 = Math.Clamp((int)camera.ScrollY / CellSize, 0, MapHeight);
            x1 = Math.Clamp(((int)camera.ScrollX + camera.ViewWidth) / CellSize + 1, 0, MapWidth);
            y1 = Math.Clamp(((int)camera.ScrollY + camera.ViewHeight) / CellSize + 1, 0, MapHeight);
        }

        for (var y = y0; y < y1; y++)
        {
            var row = y * MapWidth;
            for (var x = x0; x < x1; x++)
            {
                var tile = Map[row + x];
                if ((uint)tile >= (uint)Frames.Length)
                    continue;

                spriteBatch.Draw(
                    Texture,
                    new Rectangle(x * CellSize, y * CellSize, CellSize, CellSize),
                    Frames[tile],
                    Color.White);
            }
        }
    }
}
