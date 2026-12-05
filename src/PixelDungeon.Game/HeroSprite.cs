using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PixelDungeon.Render;

namespace PixelDungeon.Game;

public sealed class HeroSprite : MovieClip
{
    public const int TileSize = 16;
    public const int FrameWidth = 12;
    public const int FrameHeight = 15;
    public const int ArmorTier = 1;
    public const float StepSeconds = 0.1f;

    private readonly Animation _idle;
    private readonly Animation _run;
    private readonly Animation _attack;
    private float _fromX;
    private float _fromY;
    private float _toX;
    private float _toY;
    private float _elapsed;
    private bool _walking;
    private bool _attacking;
    private float _attackTime;
    private float _flash;

    public HeroSprite(Texture2D texture)
    {
        Texture = texture;
        var row = TextureFilm.Row(ArmorTier * FrameHeight, FrameWidth, FrameHeight, 21);
        _idle = new Animation(1f, true, new[]
        {
            row[0], row[0], row[0], row[1], row[0], row[0], row[1], row[1],
        });
        _run = new Animation(20f, true, new[]
        {
            row[2], row[3], row[4], row[5], row[6], row[7],
        });
        _attack = new Animation(15f, false, new[]
        {
            row[13], row[14], row[15], row[0],
        });
        Play(_idle);
    }

    public event Action? Arrived;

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

        var toX = to % mapWidth;
        var fromX = from % mapWidth;
        if (toX < fromX)
            Effects = SpriteEffects.FlipHorizontally;
        else if (toX > fromX)
            Effects = SpriteEffects.None;

        Play(_run);
    }

    public void Attack(int from, int toward, int mapWidth)
    {
        _walking = false;
        _attacking = true;
        _attackTime = 0f;
        if (toward % mapWidth < from % mapWidth)
            Effects = SpriteEffects.FlipHorizontally;
        else if (toward % mapWidth > from % mapWidth)
            Effects = SpriteEffects.None;
        Play(_attack, restart: true);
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

        if (_attacking)
        {
            _attackTime += dt;
            if (_attackTime < 4f / 15f)
                return;

            _attacking = false;
            Play(_idle);
            Arrived?.Invoke();
            return;
        }

        if (!_walking)
            return;

        _elapsed += dt;
        var t = Math.Clamp(_elapsed / StepSeconds, 0f, 1f);
        X = MathHelper.Lerp(_fromX, _toX, t);
        Y = MathHelper.Lerp(_fromY, _toY, t);
        if (t < 1f)
            return;

        _walking = false;
        Play(_idle);
        Arrived?.Invoke();
    }

    private static Vector2 Origin(int cell, int mapWidth)
    {
        var x = cell % mapWidth;
        var y = cell / mapWidth;
        return new Vector2(
            x * TileSize + (TileSize - FrameWidth) / 2f,
            y * TileSize + (TileSize - FrameHeight));
    }
}
