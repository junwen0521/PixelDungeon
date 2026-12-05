using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PixelDungeon.Render;

public class Visual
{
    public float X { get; set; }

    public float Y { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }

    public bool Visible { get; set; } = true;

    public bool Alive { get; set; } = true;

    public float Alpha { get; set; } = 1f;

    public Group? Parent { get; internal set; }

    public virtual void Update(float dt)
    {
    }

    public virtual void Draw(SpriteBatch spriteBatch)
    {
    }

    protected static Color Modulate(Color tint, float alpha)
    {
        if (alpha >= 1f)
            return tint;

        var a = (byte)Math.Clamp((int)(tint.A * alpha), 0, 255);
        return new Color(
            (byte)(tint.R * a / 255),
            (byte)(tint.G * a / 255),
            (byte)(tint.B * a / 255),
            a);
    }
}
