using Microsoft.Xna.Framework;

namespace PixelDungeon.Render;

/// <summary>
/// Pixel-perfect view. World pixels are scaled by an integer zoom and the
/// scroll is snapped so tiles stay on texel boundaries.
/// </summary>
public sealed class Camera
{
    public static Camera? Main { get; set; }

    public float ScrollX { get; private set; }

    public float ScrollY { get; private set; }

    public int Zoom { get; private set; } = 1;

    public int ViewWidth { get; private set; }

    public int ViewHeight { get; private set; }

    public int ScreenWidth { get; private set; }

    public int ScreenHeight { get; private set; }

    public int OffsetX { get; private set; }

    public int OffsetY { get; private set; }

    public Matrix View =>
        Matrix.CreateTranslation(-ScrollX, -ScrollY, 0f)
        * Matrix.CreateScale(Zoom, Zoom, 1f)
        * Matrix.CreateTranslation(OffsetX, OffsetY, 0f);

    public void Fit(int screenWidth, int screenHeight, int minViewWidth = 320, int minViewHeight = 180)
    {
        ScreenWidth = Math.Max(1, screenWidth);
        ScreenHeight = Math.Max(1, screenHeight);
        var zoomX = minViewWidth > 0 ? ScreenWidth / minViewWidth : 1;
        var zoomY = minViewHeight > 0 ? ScreenHeight / minViewHeight : 1;
        Zoom = Math.Max(1, Math.Min(zoomX, zoomY));
        ViewWidth = ScreenWidth / Zoom;
        ViewHeight = ScreenHeight / Zoom;
        OffsetX = (ScreenWidth - ViewWidth * Zoom) / 2;
        OffsetY = (ScreenHeight - ViewHeight * Zoom) / 2;
    }

    public void LookAt(float worldX, float worldY, int worldWidth, int worldHeight)
    {
        var x = worldX - ViewWidth / 2f;
        var y = worldY - ViewHeight / 2f;
        var maxX = Math.Max(0, worldWidth - ViewWidth);
        var maxY = Math.Max(0, worldHeight - ViewHeight);
        ScrollX = MathF.Round(Math.Clamp(x, 0, maxX));
        ScrollY = MathF.Round(Math.Clamp(y, 0, maxY));
    }

    public Vector2 ScreenToWorld(int screenX, int screenY)
    {
        return new Vector2(
            (screenX - OffsetX) / (float)Zoom + ScrollX,
            (screenY - OffsetY) / (float)Zoom + ScrollY);
    }
}
