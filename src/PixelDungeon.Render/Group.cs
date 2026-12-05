using Microsoft.Xna.Framework.Graphics;

namespace PixelDungeon.Render;

public class Group : Visual
{
    private readonly List<Visual> _children = new();

    public IReadOnlyList<Visual> Children => _children;

    public void Add(Visual child)
    {
        child.Parent = this;
        _children.Add(child);
    }

    public void Remove(Visual child)
    {
        if (_children.Remove(child) && child.Parent == this)
            child.Parent = null;
    }

    public override void Update(float dt)
    {
        for (var i = 0; i < _children.Count; i++)
            _children[i].Update(dt);
    }

    public override void Draw(SpriteBatch spriteBatch)
    {
        for (var i = 0; i < _children.Count; i++)
        {
            var child = _children[i];
            if (child.Visible && child.Alive)
                child.Draw(spriteBatch);
        }
    }
}
