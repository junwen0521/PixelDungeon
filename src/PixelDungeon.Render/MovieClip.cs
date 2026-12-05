using Microsoft.Xna.Framework;

namespace PixelDungeon.Render;

public sealed class Animation
{
    public Animation(float fps, bool loop, Rectangle[] frames)
    {
        Fps = fps;
        Loop = loop;
        Frames = frames;
    }

    public float Fps { get; }

    public bool Loop { get; }

    public Rectangle[] Frames { get; }
}

public class MovieClip : Image
{
    private Animation? _animation;
    private float _time;
    private int _frame;

    public void Play(Animation animation) => Play(animation, restart: false);

    public void Play(Animation animation, bool restart)
    {
        if (!restart && ReferenceEquals(_animation, animation))
            return;

        _animation = animation;
        _time = 0f;
        _frame = 0;
        ApplyFrame();
    }

    public override void Update(float dt)
    {
        if (_animation == null || _animation.Frames.Length == 0 || _animation.Fps <= 0f)
            return;

        var frameTime = 1f / _animation.Fps;
        _time += dt;
        while (_time >= frameTime)
        {
            _time -= frameTime;
            _frame++;
            if (_frame < _animation.Frames.Length)
                continue;

            if (_animation.Loop)
            {
                _frame = 0;
                continue;
            }

            _frame = _animation.Frames.Length - 1;
            _time = 0f;
            break;
        }

        ApplyFrame();
    }

    private void ApplyFrame()
    {
        if (_animation == null)
            return;

        Source = _animation.Frames[_frame];
        Width = Source.Width;
        Height = Source.Height;
    }
}
