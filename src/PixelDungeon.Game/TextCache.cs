using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Graphics;
using XnaColor = Microsoft.Xna.Framework.Color;

namespace PixelDungeon.Game;

public sealed class TextCache : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly Font _font;
    private readonly Dictionary<string, Texture2D> _cache = new();

    public TextCache(GraphicsDevice device)
    {
        _device = device;
        _font = CreateFont();
    }

    public Texture2D Get(string text, byte r, byte g, byte b)
    {
        if (string.IsNullOrEmpty(text))
            text = " ";

        var key = $"{r},{g},{b}:{text}";
        if (_cache.TryGetValue(key, out var existing))
            return existing;

        if (_cache.Count > 400)
        {
            foreach (var texture in _cache.Values)
                texture.Dispose();
            _cache.Clear();
        }

        var texture2D = Draw(text, r, g, b);
        _cache[key] = texture2D;
        return texture2D;
    }

    public void Dispose()
    {
        foreach (var texture in _cache.Values)
            texture.Dispose();
        _cache.Clear();
        _font.Dispose();
    }

    private Texture2D Draw(string text, byte r, byte g, byte b)
    {
        int width;
        int height;
        using (var measure = new Bitmap(1, 1))
        using (var graphics = Graphics.FromImage(measure))
        {
            var size = graphics.MeasureString(text, _font);
            width = Math.Max(1, (int)Math.Ceiling(size.Width) + 2);
            height = Math.Max(1, (int)Math.Ceiling(size.Height) + 2);
        }

        using var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.Transparent);
            graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using var shadow = new SolidBrush(Color.FromArgb(220, 0, 0, 0));
            using var brush = new SolidBrush(Color.FromArgb(255, r, g, b));
            graphics.DrawString(text, _font, shadow, 1f, 1f);
            graphics.DrawString(text, _font, brush, 0f, 0f);
        }

        var rect = new Rectangle(0, 0, width, height);
        var data = bitmap.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var colors = new XnaColor[width * height];
        try
        {
            var bytes = new byte[data.Stride * height];
            Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
            for (var y = 0; y < height; y++)
            {
                var row = y * data.Stride;
                for (var x = 0; x < width; x++)
                {
                    var i = row + x * 4;
                    var alpha = bytes[i + 3];
                    colors[y * width + x] = new XnaColor(
                        (byte)(bytes[i + 2] * alpha / 255),
                        (byte)(bytes[i + 1] * alpha / 255),
                        (byte)(bytes[i] * alpha / 255),
                        alpha);
                }
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        var texture = new Texture2D(_device, width, height);
        texture.SetData(colors);
        return texture;
    }

    private static Font CreateFont()
    {
        foreach (var name in new[] { "Microsoft JhengHei", "Microsoft JhengHei UI", "PMingLiU", "Segoe UI" })
        {
            try
            {
                var font = new Font(name, 16f, FontStyle.Regular, GraphicsUnit.Pixel);
                if (font.Name.Contains(name.Split(' ')[0], StringComparison.OrdinalIgnoreCase) || font.FontFamily.Name == name)
                    return font;
                font.Dispose();
            }
            catch (ArgumentException)
            {
            }
        }

        return new Font(FontFamily.GenericSansSerif, 16f, FontStyle.Regular, GraphicsUnit.Pixel);
    }
}
