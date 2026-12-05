using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using PixelDungeon.Core;
using PixelDungeon.Core.Actors;
using PixelDungeon.Core.Items;
using PixelDungeon.Core.Levels;
using PixelDungeon.Render;

namespace PixelDungeon.Game;

public sealed class PlayScene : Scene, IDisposable
{
    private readonly PixelDungeonGame _game;
    private readonly Texture2D _pixel;
    private readonly Camera _camera = new();
    private readonly List<string> _log = new();
    private readonly List<Floater> _floats = new();
    private readonly Dictionary<Mob, MobSprite> _mobs = new();
    private readonly Dictionary<MobKind, Texture2D> _mobTextures = new();
    private Texture2D[] _sheets = Array.Empty<Texture2D>();
    private Tilemap _tiles = null!;
    private PropLayer _props = null!;
    private GasLayer _gas = null!;
    private HeroSprite _avatar = null!;
    private TextCache _text = null!;
    private Sfx _sfx = null!;
    private Hero _hero = null!;
    private Level _level = null!;
    private KeyboardState _previousKeys;
    private bool _mouseWasDown;
    private bool _inventory;
    private int _hover = -1;

    public PlayScene(PixelDungeonGame game, Texture2D pixel)
    {
        _game = game;
        _pixel = pixel;
        Camera.Main = _camera;
    }

    public Camera Camera => _camera;

    public override void Create()
    {
        _sheets = new[]
        {
            _game.Content.Load<Texture2D>("tiles0"),
            _game.Content.Load<Texture2D>("tiles1"),
            _game.Content.Load<Texture2D>("tiles2"),
            _game.Content.Load<Texture2D>("tiles3"),
            _game.Content.Load<Texture2D>("tiles4"),
        };
        _mobTextures[MobKind.Rat] = _game.Content.Load<Texture2D>("rat");
        _mobTextures[MobKind.Gnoll] = _game.Content.Load<Texture2D>("gnoll");
        _mobTextures[MobKind.Crab] = _game.Content.Load<Texture2D>("crab");
        _mobTextures[MobKind.Skeleton] = _game.Content.Load<Texture2D>("skeleton");
        _mobTextures[MobKind.Bat] = _game.Content.Load<Texture2D>("bat");
        _mobTextures[MobKind.Brute] = _game.Content.Load<Texture2D>("brute");

        var items = _game.Content.Load<Texture2D>("items");
        var plants = _game.Content.Load<Texture2D>("plants");
        _tiles = new Tilemap
        {
            Texture = _sheets[0],
            Frames = TextureFilm.Grid(_sheets[0].Width, _sheets[0].Height, HeroSprite.TileSize, HeroSprite.TileSize),
            CellSize = HeroSprite.TileSize,
        };
        _props = new PropLayer { Items = items, Plants = plants };
        _props.Bind();
        _gas = new GasLayer(_pixel);
        _avatar = new HeroSprite(_game.Content.Load<Texture2D>("warrior"));
        _avatar.Arrived += () =>
        {
            if (_hero != null)
                _hero.IsVisualBusy = false;
        };
        _text = new TextCache(_game.GraphicsDevice);
        _sfx = new Sfx();
        _sfx.Load(Path.Combine(AppContext.BaseDirectory, "Content", "sfx"));

        Add(_tiles);
        Add(_props);
        Add(_gas);
        Add(_avatar);

        Journal.Logged += OnLog;
        Journal.Floated += OnFloat;
        Dungeon.Sound += _sfx.Play;
        Dungeon.Changed += OnChanged;
        Dungeon.StartNewGame(seed: null);
    }

    public override void Update(float dt)
    {
        var viewport = _game.GraphicsDevice.Viewport;
        _camera.Fit(viewport.Width, viewport.Height);
        base.Update(dt);
        for (var i = _floats.Count - 1; i >= 0; i--)
        {
            _floats[i].Life -= dt;
            _floats[i].Y -= dt * 14f;
            if (_floats[i].Life <= 0f)
                _floats.RemoveAt(i);
        }

        ReadInput();
        Actor.Process();
        foreach (var (mob, sprite) in _mobs)
        {
            sprite.HitPoints = mob.HitPoints;
            sprite.MaxHitPoints = mob.MaxHitPoints;
            sprite.Visible = mob.Alive && (uint)mob.Pos < (uint)_level.Length && _level.FieldOfView[mob.Pos];
        }

        var focusX = _avatar.X + _avatar.Width / 2f;
        var focusY = _avatar.Y + _avatar.Height / 2f;
        _camera.LookAt(focusX, focusY, _level.Width * HeroSprite.TileSize, _level.Height * HeroSprite.TileSize);
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        base.Draw(spriteBatch);
        DrawFog(spriteBatch);
        if (_hero.Alive && _hero.Destination is int destination)
            DrawCell(spriteBatch, destination, Premultiply(255, 210, 40, 120));
        if (_hover >= 0)
            DrawCell(spriteBatch, _hover, Premultiply(255, 255, 255, 50));
    }

    public void DrawHud(SpriteBatch spriteBatch)
    {
        if (_hero == null || _level == null)
            return;

        var hunger = Hunger.Of(_hero);
        var hungerText = hunger == null ? "飽足" : hunger.Value >= 80 ? "飢餓" : hunger.Value >= 40 ? "有點餓" : "飽足";
        var poison = Poison.Of(_hero) != null ? "　中毒" : "";
        var weapon = WeaponName(_hero.WeaponTier);
        var armor = ArmorName(_hero.ArmorTier);
        var status = Dungeon.Won
            ? "你拿到護身符，走出了地牢。"
            : _hero.Alive
                ? $"第 {_level.Depth} 層　生命 {_hero.HitPoints}/{_hero.MaxHitPoints}　力量 {_hero.Strength}　等級 {_hero.LevelNumber}　金幣 {_hero.Gold}"
                : "你死了。按 R 重新開始。";
        DrawText(spriteBatch, status, 12, 10, 255, 230, 200);
        if (_hero.Alive && !Dungeon.Won)
        {
            DrawText(spriteBatch, $"武器 {weapon}　護甲 {armor}　{hungerText}{poison}", 12, 32, 220, 220, 220);
            DrawText(spriteBatch, _hero.ArmingThrow ? "點一格丟出毒氣藥水" : "WASD 移動　點地行走　空白等待　Enter 樓梯　I 背包　F5 存　F9 讀　R 新遊戲", 12, _camera.ScreenHeight - 28, 180, 180, 180);
        }

        var logY = 58;
        foreach (var line in _log)
        {
            DrawText(spriteBatch, line, 12, logY, 200, 210, 190);
            logY += 20;
        }

        foreach (var floater in _floats)
        {
            var screenX = _camera.OffsetX + (floater.X - _camera.ScrollX) * _camera.Zoom;
            var screenY = _camera.OffsetY + (floater.Y - _camera.ScrollY) * _camera.Zoom;
            if (floater.Harm)
                DrawText(spriteBatch, floater.Text, (int)screenX, (int)screenY, 255, 90, 80);
            else
                DrawText(spriteBatch, floater.Text, (int)screenX, (int)screenY, 255, 230, 120);
        }

        if (!_inventory || !_hero.Alive)
            return;

        var panel = Panel();
        spriteBatch.Draw(_pixel, panel, Premultiply(16, 16, 20, 220));
        DrawText(spriteBatch, "背包", panel.X + 10, panel.Y + 8, 255, 220, 140);
        if (_hero.Pack.Count == 0)
        {
            DrawText(spriteBatch, "空的", panel.X + 10, panel.Y + 34, 180, 180, 180);
            return;
        }

        for (var i = 0; i < _hero.Pack.Count; i++)
        {
            var item = _hero.Pack[i];
            var label = item.Count > 1 ? $"{i + 1}. {item.Name} x{item.Count}" : $"{i + 1}. {item.Name}";
            DrawText(spriteBatch, label, panel.X + 10, panel.Y + 34 + i * 22, 230, 230, 230);
        }
    }

    public void Dispose()
    {
        _text.Dispose();
        _sfx.Dispose();
    }

    private void OnChanged()
    {
        if (_hero != null)
        {
            _hero.Moved -= OnMoved;
            _hero.Swung -= OnSwung;
            _hero.Damaged -= _avatar.Flash;
        }

        _level = Dungeon.Level;
        _hero = Dungeon.Hero;
        _hero.Moved += OnMoved;
        _hero.Swung += OnSwung;
        _hero.Damaged += _avatar.Flash;
        _props.Level = _level;
        _gas.Level = _level;
        _tiles.Map = _level.Map;
        _tiles.MapWidth = _level.Width;
        _tiles.MapHeight = _level.Height;
        var sheet = Math.Clamp((_level.Depth - 1) / 5, 0, _sheets.Length - 1);
        _tiles.Texture = _sheets[sheet];
        _tiles.Frames = TextureFilm.Grid(_sheets[sheet].Width, _sheets[sheet].Height, HeroSprite.TileSize, HeroSprite.TileSize);

        foreach (var sprite in _mobs.Values)
            Remove(sprite);
        _mobs.Clear();
        Remove(_avatar);
        foreach (var mob in _level.Mobs)
        {
            if (!mob.Alive || !_mobTextures.TryGetValue(mob.Kind, out var texture))
                continue;

            var sprite = new MobSprite(texture, _pixel, mob.Kind);
            sprite.Place(mob.Pos, _level.Width);
            var bound = mob;
            bound.Moved += (from, to) =>
            {
                if (_mobs.TryGetValue(bound, out var view))
                    view.Walk(from, to, _level.Width);
            };
            bound.Damaged += () =>
            {
                if (_mobs.TryGetValue(bound, out var view))
                    view.Flash();
            };
            bound.Died += () =>
            {
                if (_mobs.Remove(bound, out var view))
                    Remove(view);
            };
            _mobs[mob] = sprite;
            Add(sprite);
        }

        Add(_avatar);
        _avatar.Place(_hero.Pos, _level.Width);
        _game.Window.Title = Dungeon.Won
            ? "Pixel Dungeon — 護身符"
            : $"Pixel Dungeon — 第 {_level.Depth} 層 — seed {Dungeon.Seed}";
    }

    private void OnMoved(int from, int to) => _avatar.Walk(from, to, _level.Width);

    private void OnSwung() => _avatar.Attack(_hero.Pos, _hero.Facing, _level.Width);

    private void OnLog(string message)
    {
        _log.Add(message);
        while (_log.Count > 4)
            _log.RemoveAt(0);
    }

    private void OnFloat(int cell, string text, bool harm)
    {
        if (_level == null)
            return;

        _floats.Add(new Floater
        {
            Text = text,
            X = (cell % _level.Width) * HeroSprite.TileSize,
            Y = (cell / _level.Width) * HeroSprite.TileSize,
            Harm = harm,
        });
    }

    private void ReadInput()
    {
        var keyboard = Keyboard.GetState();
        var mouse = Mouse.GetState();
        var clicked = mouse.LeftButton == ButtonState.Pressed && !_mouseWasDown;
        _mouseWasDown = mouse.LeftButton == ButtonState.Pressed;

        if (Pressed(keyboard, Keys.Escape))
            _game.Exit();

        if (Pressed(keyboard, Keys.R))
        {
            _log.Clear();
            _floats.Clear();
            _inventory = false;
            Dungeon.StartNewGame(seed: null);
            _previousKeys = keyboard;
            return;
        }

        if (Pressed(keyboard, Keys.F9))
        {
            Dungeon.Load();
            _previousKeys = keyboard;
            return;
        }

        _hover = CellAt(mouse.X, mouse.Y);
        if (!_hero.Alive || Dungeon.Over)
        {
            _previousKeys = keyboard;
            return;
        }

        if (Pressed(keyboard, Keys.F5))
        {
            Dungeon.Save();
            Journal.Write("已存檔。");
        }

        if (Pressed(keyboard, Keys.I))
            _inventory = !_inventory;

        if (clicked && _inventory && TryUseSlot(mouse.X, mouse.Y))
        {
            _previousKeys = keyboard;
            return;
        }

        if (!_hero.IsVisualBusy && TryPackKey(keyboard, out var index))
            _hero.Use(_hero.Pack[index]);
        else if (clicked && _hover >= 0 && !PointerInPanel(mouse.X, mouse.Y))
            _hero.Handle(_hover);
        else if (!_hero.IsVisualBusy && Pressed(keyboard, Keys.Enter))
            _hero.Handle(_hero.Pos);
        else if (!_hero.IsVisualBusy && Pressed(keyboard, Keys.Space))
            _hero.Handle(_hero.Pos);
        else if (!_hero.IsVisualBusy && TryDirection(keyboard, out var dx, out var dy))
        {
            var x = _hero.Pos % _level.Width + dx;
            var y = _hero.Pos / _level.Width + dy;
            if (_level.InBounds(x, y))
                _hero.Handle(_level.Index(x, y));
        }

        _previousKeys = keyboard;
    }

    private bool TryUseSlot(int x, int y)
    {
        var panel = Panel();
        if (!panel.Contains(x, y))
            return false;

        var index = (y - panel.Y - 34) / 22;
        if (index < 0 || index >= _hero.Pack.Count)
            return true;

        _hero.Use(_hero.Pack[index]);
        Dungeon.Cue("click");
        return true;
    }

    private bool PointerInPanel(int x, int y) => _inventory && Panel().Contains(x, y);

    private Rectangle Panel()
    {
        var rows = Math.Max(1, _hero.Pack.Count);
        var height = 42 + rows * 22;
        return new Rectangle(_camera.ScreenWidth - 252, 12, 240, height);
    }

    private bool TryPackKey(KeyboardState keyboard, out int index)
    {
        Keys[] keys = { Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.D6, Keys.D7, Keys.D8, Keys.D9 };
        for (var i = 0; i < keys.Length; i++)
        {
            if (i < _hero.Pack.Count && Pressed(keyboard, keys[i]))
            {
                index = i;
                return true;
            }
        }

        index = -1;
        return false;
    }

    private bool Pressed(KeyboardState keyboard, Keys key)
    {
        return keyboard.IsKeyDown(key) && !_previousKeys.IsKeyDown(key);
    }

    private static bool TryDirection(KeyboardState keyboard, out int dx, out int dy)
    {
        dx = 0;
        dy = 0;
        if (keyboard.IsKeyDown(Keys.Left) || keyboard.IsKeyDown(Keys.A) || keyboard.IsKeyDown(Keys.NumPad4))
            dx--;
        if (keyboard.IsKeyDown(Keys.Right) || keyboard.IsKeyDown(Keys.D) || keyboard.IsKeyDown(Keys.NumPad6))
            dx++;
        if (keyboard.IsKeyDown(Keys.Up) || keyboard.IsKeyDown(Keys.W) || keyboard.IsKeyDown(Keys.NumPad8))
            dy--;
        if (keyboard.IsKeyDown(Keys.Down) || keyboard.IsKeyDown(Keys.S) || keyboard.IsKeyDown(Keys.NumPad2))
            dy++;
        if (keyboard.IsKeyDown(Keys.NumPad7) || keyboard.IsKeyDown(Keys.Q))
        {
            dx--;
            dy--;
        }

        if (keyboard.IsKeyDown(Keys.NumPad9) || keyboard.IsKeyDown(Keys.E))
        {
            dx++;
            dy--;
        }

        if (keyboard.IsKeyDown(Keys.NumPad1) || keyboard.IsKeyDown(Keys.Z))
        {
            dx--;
            dy++;
        }

        if (keyboard.IsKeyDown(Keys.NumPad3) || keyboard.IsKeyDown(Keys.C))
        {
            dx++;
            dy++;
        }

        dx = Math.Sign(dx);
        dy = Math.Sign(dy);
        return dx != 0 || dy != 0;
    }

    private int CellAt(int screenX, int screenY)
    {
        var world = _camera.ScreenToWorld(screenX, screenY);
        var x = (int)MathF.Floor(world.X / HeroSprite.TileSize);
        var y = (int)MathF.Floor(world.Y / HeroSprite.TileSize);
        if (!_level.InBounds(x, y))
            return -1;

        return _level.Index(x, y);
    }

    private void DrawFog(SpriteBatch spriteBatch)
    {
        var cell = HeroSprite.TileSize;
        var x0 = Math.Clamp((int)_camera.ScrollX / cell, 0, _level.Width);
        var y0 = Math.Clamp((int)_camera.ScrollY / cell, 0, _level.Height);
        var x1 = Math.Clamp(((int)_camera.ScrollX + _camera.ViewWidth) / cell + 1, 0, _level.Width);
        var y1 = Math.Clamp(((int)_camera.ScrollY + _camera.ViewHeight) / cell + 1, 0, _level.Height);
        var hidden = new Color((byte)0, (byte)0, (byte)0, (byte)255);
        var remembered = new Color((byte)0, (byte)0, (byte)0, (byte)170);

        for (var y = y0; y < y1; y++)
        {
            var row = y * _level.Width;
            for (var x = x0; x < x1; x++)
            {
                var index = row + x;
                if (_level.FieldOfView[index])
                    continue;

                spriteBatch.Draw(
                    _pixel,
                    new Rectangle(x * cell, y * cell, cell, cell),
                    _level.Visited[index] ? remembered : hidden);
            }
        }
    }

    private void DrawCell(SpriteBatch spriteBatch, int cell, Color color)
    {
        var size = HeroSprite.TileSize;
        var x = cell % _level.Width;
        var y = cell / _level.Width;
        spriteBatch.Draw(_pixel, new Rectangle(x * size, y * size, size, size), color);
    }

    private void DrawText(SpriteBatch spriteBatch, string text, int x, int y, byte r, byte g, byte b)
    {
        var texture = _text.Get(text, r, g, b);
        spriteBatch.Draw(texture, new Vector2(x, y), Color.White);
    }

    private static string WeaponName(int tier) => tier switch
    {
        1 => "短劍",
        2 => "手斧",
        3 => "戰鎚",
        4 => "巨斧",
        _ => "大劍",
    };

    private static string ArmorName(int tier) => tier switch
    {
        1 => "布甲",
        2 => "皮甲",
        3 => "鎖甲",
        4 => "鱗甲",
        _ => "板甲",
    };

    private static Color Premultiply(byte r, byte g, byte b, byte a)
    {
        return new Color((byte)(r * a / 255), (byte)(g * a / 255), (byte)(b * a / 255), a);
    }

    private sealed class Floater
    {
        public string Text { get; set; } = "";

        public float X { get; set; }

        public float Y { get; set; }

        public float Life { get; set; } = 0.7f;

        public bool Harm { get; set; }
    }
}
