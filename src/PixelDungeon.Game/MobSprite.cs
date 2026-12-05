using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PixelDungeon.Core.Actors;
using PixelDungeon.Render;

namespace PixelDungeon.Game;

public sealed class MobSprite : MovieClip
{
    private readonly Texture2D _pixel;
    private readonly Animation _idle;
    private readonly Animation _run;
    private readonly int _frameHeight;
    private float _fromX;
    private float _fromY;
    private float _toX;
    private float _toY;
    private float _elapsed;
    private bool _walking;
    private float _flash;

    public MobSprite(Texture2D texture, Texture2D pixel, MobKind kind)
    {
        Texture = texture;
        _pixel = pixel;
        var film = Art.MobFilm(kind);
        var frameHeight = texture.Height >= film.Height ? film.Height : Math.Max(1, texture.Height);
        var frameWidth = film.Width;
        var frames = TextureFilm.Grid(texture.Width, frameHeight * Math.Max(1, texture.Height / frameHeight), frameWidth, frameHeight);
        if (frames.Length == 0)
            frames = new[] { new Rectangle(0, 0, Math.Min(frameWidth, texture.Width), Math.Min(frameHeight, texture.Height)) };

        _frameHeight = frames[0].Height;
        _idle = new Animation(2f, true, Pick(frames, film.Idle));
        _run = new Animation(8f, true, Pick(frames, film.Run));
        Play(_idle);
    }

    public int HitPoints { get; set; }

    public int MaxHitPoints { get; set; }

    public void Place(int cell, int mapWidth)
    {
        _walking = false;
        var origin = Origin(cell, mapWidth);
        X = origin.X;
        Y = origin.Y;
        Play(_idle);
    }

    public void Walk(int from, int to, int mapWidth)
    {
        var start = Origin(from, mapWidth);
        var end = Origin(to, mapWidth);
        _fromX = start.X;
        _fromY = start.Y;
        _toX = end.X;
        _toY = end.Y;
        X = _fromX;
        Y = _fromY;
        _elapsed = 0f;
        _walking = true;
        if (to % mapWidth < from % mapWidth)
            Effects = SpriteEffects.FlipHorizontally;
        else if (to % mapWidth > from % mapWidth)
            Effects = SpriteEffects.None;
        Play(_run);
    }

    public void Flash() => _flash = 0.12f;

    public override void Update(float dt)
    {
        base.Update(dt);
        if (_flash > 0f)
        {
            _flash -= dt;
            Tint = new Color(255, 90, 90);
        }
        else
        {
            Tint = Color.White;
        }

        if (!_walking)
            return;

        _elapsed += dt;
        var t = Math.Clamp(_elapsed / HeroSprite.StepSeconds, 0f, 1f);
        X = MathHelper.Lerp(_fromX, _toX, t);
        Y = MathHelper.Lerp(_fromY, _toY, t);
        if (t < 1f)
            return;

        _walking = false;
        Play(_idle);
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        base.Draw(spriteBatch);
        if (!Visible || MaxHitPoints <= 0 || HitPoints >= MaxHitPoints)
            return;

        var width = 14;
        var filled = Math.Clamp(HitPoints * width / MaxHitPoints, 0, width);
        var x = (int)MathF.Round(X);
        var y = (int)MathF.Round(Y) - 3;
        spriteBatch.Draw(_pixel, new Rectangle(x, y, width, 2), new Color((byte)40, (byte)0, (byte)0, (byte)255));
        if (filled > 0)
            spriteBatch.Draw(_pixel, new Rectangle(x, y, filled, 2), new Color((byte)40, (byte)180, (byte)40, (byte)255));
    }

    private Vector2 Origin(int cell, int mapWidth)
    {
        var x = cell % mapWidth;
        var y = cell / mapWidth;
        return new Vector2(
            x * HeroSprite.TileSize + (HeroSprite.TileSize - Width) / 2f,
            y * HeroSprite.TileSize + (HeroSprite.TileSize - _frameHeight));
    }

    private static Rectangle[] Pick(Rectangle[] frames, int[] indices)
    {
        var picked = new Rectangle[indices.Length];
        for (var i = 0; i < indices.Length; i++)
        {
            var index = indices[i];
            if ((uint)index >= (uint)frames.Length)
                index %= frames.Length;
            picked[i] = frames[index];
        }

        return picked;
    }
}
