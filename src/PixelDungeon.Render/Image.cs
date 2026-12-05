using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PixelDungeon.Render;

public class Image : Visual
{
    public Texture2D? Texture { get; set; }

    public Rectangle Source { get; set; }

    public Color Tint { get; set; } = Color.White;

    public SpriteEffects Effects { get; set; } = SpriteEffects.None;

    public override void Draw(SpriteBatch spriteBatch)
    {
        if (!Visible || Texture == null || Source.Width <= 0 || Alpha <= 0f)
            return;

        var destination = new Rectangle(
            (int)MathF.Round(X),
            (int)MathF.Round(Y),
            Width > 0 ? Width : Source.Width,
            Height > 0 ? Height : Source.Height);

        spriteBatch.Draw(
            Texture,
            destination,
            Source,
            Modulate(Tint, Alpha),
            0f,
            Vector2.Zero,
            Effects,
            0f);
    }
}
