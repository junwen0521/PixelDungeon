using Microsoft.Xna.Framework.Audio;

namespace PixelDungeon.Game;

public sealed class Sfx : IDisposable
{
    private readonly Dictionary<string, SoundEffect> _sounds = new();

    public void Load(string directory)
    {
        if (!Directory.Exists(directory))
            return;

        foreach (var path in Directory.EnumerateFiles(directory, "*.wav"))
        {
            var name = Path.GetFileNameWithoutExtension(path);
            try
            {
                using var stream = File.OpenRead(path);
                _sounds[name] = SoundEffect.FromStream(stream);
            }
            catch (Exception)
            {
                // A bad clip is skipped. The game still runs.
            }
        }
    }

    public void Play(string name)
    {
        if (!_sounds.TryGetValue(name, out var sound))
            return;

        var volume = name is "step" or "door" ? 0.35f : 0.7f;
        sound.Play(volume, 0f, 0f);
    }

    public void Dispose()
    {
        foreach (var sound in _sounds.Values)
            sound.Dispose();
        _sounds.Clear();
    }
}
