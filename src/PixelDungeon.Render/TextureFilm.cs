using Microsoft.Xna.Framework;

namespace PixelDungeon.Render;

public static class TextureFilm
{
    public static Rectangle[] Grid(int sheetWidth, int sheetHeight, int frameWidth, int frameHeight)
    {
        var columns = sheetWidth / frameWidth;
        var rows = sheetHeight / frameHeight;
        var frames = new Rectangle[columns * rows];
        for (var i = 0; i < frames.Length; i++)
        {
            var column = i % columns;
            var row = i / columns;
            frames[i] = new Rectangle(column * frameWidth, row * frameHeight, frameWidth, frameHeight);
        }

        return frames;
    }

    public static Rectangle[] Row(int originY, int frameWidth, int frameHeight, int count)
    {
        var frames = new Rectangle[count];
        for (var i = 0; i < count; i++)
            frames[i] = new Rectangle(i * frameWidth, originY, frameWidth, frameHeight);

        return frames;
    }
}
