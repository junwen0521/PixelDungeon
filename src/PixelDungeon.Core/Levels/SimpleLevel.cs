using System.Text;
using PixelDungeon.Core.Mechanics;

namespace PixelDungeon.Core.Levels;

/// <summary>
/// BSP rooms that keep their own walls. A connection punches exactly one door
/// into the shared wall. Corridor stubs stay inside the room's plot and do not
/// eat neighbouring walls.
/// </summary>
public static class SimpleLevel
{
    private const int MinLeaf = 6;

    public static Level Build(int seed, int depth = 1)
    {
        var rng = new Random(unchecked(seed + depth * 104729));
        var level = new Level(Level.DefaultWidth, Level.DefaultHeight);
        Array.Fill(level.Map, Terrain.Wall);

        var root = new Leaf
        {
            Left = 1,
            Top = 1,
            Right = level.Width - 2,
            Bottom = level.Height - 2,
        };
        Split(root, rng, 0);

        var leaves = new List<Leaf>();
        CollectLeaves(root, leaves);
        foreach (var leaf in leaves)
            leaf.Room = MakeRoom(leaf, rng);

        var links = new List<Link>();
        CollectLinks(root, links, rng);

        foreach (var leaf in leaves)
            CarveRoom(level, leaf.Room!);

        var doors = new HashSet<int>();
        foreach (var link in links)
        {
            Dig(level, link.First, link.X, link.Y);
            Dig(level, link.Second, link.X, link.Y);
            var cell = level.Index(link.X, link.Y);
            if (level.Map[cell] != Terrain.Wall)
                Fail(level, seed, $"Door at {link.X},{link.Y} was already {level.Map[cell]}.");

            level.Map[cell] = Terrain.Door;
            doors.Add(cell);
        }

        Decorate(level, leaves, rng);

        var entranceRoom = leaves[0].Room!;
        var exitRoom = Farthest(leaves, entranceRoom);
        level.Entrance = level.Index(entranceRoom.CenterX, entranceRoom.CenterY);
        level.Exit = exitRoom == entranceRoom
            ? level.Index(entranceRoom.Right, entranceRoom.Bottom)
            : level.Index(exitRoom.CenterX, exitRoom.CenterY);
        level.Map[level.Entrance] = Terrain.Entrance;
        level.Map[level.Exit] = Terrain.Exit;
        level.BuildFlags();
        Validate(level, leaves, doors, seed);

        if (!PathFinder.Reaches(level.Entrance, level.Exit, level.Passable, level.Width, level.Height))
            Fail(level, seed, "Entrance cannot reach the exit.");

        level.Depth = depth;
        Populator.Fill(level, rng);
        return level;
    }

    private static void Split(Leaf node, Random rng, int depth)
    {
        var width = node.Right - node.Left + 1;
        var height = node.Bottom - node.Top + 1;
        var canVertical = width >= MinLeaf * 2;
        var canHorizontal = height >= MinLeaf * 2;
        if (!canVertical && !canHorizontal)
            return;
        if (depth >= 6)
            return;

        var force = width >= 16 || height >= 16;
        if (!force && rng.Next(4) == 0)
            return;

        var vertical = canVertical && (!canHorizontal || width >= height);
        if (canVertical && canHorizontal && width == height)
            vertical = rng.Next(2) == 0;

        if (vertical)
        {
            var cut = rng.Next(node.Left + MinLeaf - 1, node.Right - MinLeaf + 2);
            node.Vertical = true;
            node.Cut = cut;
            node.ChildA = new Leaf { Left = node.Left, Top = node.Top, Right = cut, Bottom = node.Bottom };
            node.ChildB = new Leaf { Left = cut, Top = node.Top, Right = node.Right, Bottom = node.Bottom };
        }
        else
        {
            var cut = rng.Next(node.Top + MinLeaf - 1, node.Bottom - MinLeaf + 2);
            node.Vertical = false;
            node.Cut = cut;
            node.ChildA = new Leaf { Left = node.Left, Top = node.Top, Right = node.Right, Bottom = cut };
            node.ChildB = new Leaf { Left = node.Left, Top = cut, Right = node.Right, Bottom = node.Bottom };
        }

        Split(node.ChildA, rng, depth + 1);
        Split(node.ChildB, rng, depth + 1);
    }

    private static Room MakeRoom(Leaf leaf, Random rng)
    {
        var innerLeft = leaf.Left + 1;
        var innerTop = leaf.Top + 1;
        var innerRight = leaf.Right - 1;
        var innerBottom = leaf.Bottom - 1;
        var maxWidth = innerRight - innerLeft + 1;
        var maxHeight = innerBottom - innerTop + 1;
        var width = maxWidth <= 3 ? maxWidth : rng.Next(3, maxWidth + 1);
        var height = maxHeight <= 3 ? maxHeight : rng.Next(3, maxHeight + 1);
        var x = rng.Next(innerLeft, innerRight - width + 2);
        var y = rng.Next(innerTop, innerBottom - height + 2);
        return new Room(x, y, x + width - 1, y + height - 1);
    }

    private static void CollectLinks(Leaf node, List<Link> links, Random rng)
    {
        if (node.ChildA == null || node.ChildB == null)
            return;

        CollectLinks(node.ChildA, links, rng);
        CollectLinks(node.ChildB, links, rng);

        var candidates = new List<int>();
        var relaxed = new List<int>();
        if (node.Vertical)
        {
            for (var y = node.Top + 1; y <= node.Bottom - 1; y++)
            {
                if (!SidesExist(node.ChildA, node.Cut - 1, y, node.ChildB, node.Cut + 1, y))
                    continue;

                relaxed.Add(y);
                if (y >= node.Top + 2 && y <= node.Bottom - 2)
                    candidates.Add(y);
            }
        }
        else
        {
            for (var x = node.Left + 1; x <= node.Right - 1; x++)
            {
                if (!SidesExist(node.ChildA, x, node.Cut - 1, node.ChildB, x, node.Cut + 1))
                    continue;

                relaxed.Add(x);
                if (x >= node.Left + 2 && x <= node.Right - 2)
                    candidates.Add(x);
            }
        }

        var pool = candidates.Count > 0 ? candidates : relaxed;
        if (pool.Count == 0)
            throw new InvalidOperationException("A split has no cell that can hold a single door.");

        var preferred = pool.Where(value => OverlapsRooms(node, value)).ToList();
        if (preferred.Count > 0)
            pool = preferred;

        var at = pool[rng.Next(pool.Count)];
        Leaf first;
        Leaf second;
        int doorX;
        int doorY;
        if (node.Vertical)
        {
            doorX = node.Cut;
            doorY = at;
            first = FindLeaf(node.ChildA, doorX - 1, doorY)!;
            second = FindLeaf(node.ChildB, doorX + 1, doorY)!;
        }
        else
        {
            doorX = at;
            doorY = node.Cut;
            first = FindLeaf(node.ChildA, doorX, doorY - 1)!;
            second = FindLeaf(node.ChildB, doorX, doorY + 1)!;
        }

        links.Add(new Link { First = first, Second = second, X = doorX, Y = doorY });
    }

    private static bool SidesExist(Leaf firstRoot, int x1, int y1, Leaf secondRoot, int x2, int y2)
    {
        return FindLeaf(firstRoot, x1, y1) != null && FindLeaf(secondRoot, x2, y2) != null;
    }

    private static bool OverlapsRooms(Leaf split, int coordinate)
    {
        if (split.Vertical)
        {
            var left = FindLeaf(split.ChildA!, split.Cut - 1, coordinate)!;
            var right = FindLeaf(split.ChildB!, split.Cut + 1, coordinate)!;
            return coordinate >= left.Room!.Top && coordinate <= left.Room.Bottom
                && coordinate >= right.Room!.Top && coordinate <= right.Room.Bottom;
        }

        var top = FindLeaf(split.ChildA!, coordinate, split.Cut - 1)!;
        var bottom = FindLeaf(split.ChildB!, coordinate, split.Cut + 1)!;
        return coordinate >= top.Room!.Left && coordinate <= top.Room.Right
            && coordinate >= bottom.Room!.Left && coordinate <= bottom.Room.Right;
    }

    private static void Dig(Level level, Leaf leaf, int doorX, int doorY)
    {
        var room = leaf.Room!;
        var insideX = doorX == leaf.Left ? doorX + 1 : doorX == leaf.Right ? doorX - 1 : doorX;
        var insideY = doorY == leaf.Top ? doorY + 1 : doorY == leaf.Bottom ? doorY - 1 : doorY;
        var startX = Math.Clamp(insideX, room.Left, room.Right);
        var startY = Math.Clamp(insideY, room.Top, room.Bottom);
        CarveLine(level, leaf, startX, startY, insideX, startY);
        CarveLine(level, leaf, insideX, startY, insideX, insideY);
    }

    private static void CarveLine(Level level, Leaf leaf, int x0, int y0, int x1, int y1)
    {
        var x = x0;
        var y = y0;
        var stepX = Math.Sign(x1 - x0);
        var stepY = Math.Sign(y1 - y0);
        while (true)
        {
            if (x <= leaf.Left || x >= leaf.Right || y <= leaf.Top || y >= leaf.Bottom)
                throw new InvalidOperationException($"Corridor left its plot at {x},{y}.");

            var cell = level.Index(x, y);
            if (level.Map[cell] == Terrain.Wall)
                level.Map[cell] = Terrain.Empty;

            if (x == x1 && y == y1)
                break;

            x += stepX;
            y += stepY;
        }
    }

    private static void CarveRoom(Level level, Room room)
    {
        for (var y = room.Top; y <= room.Bottom; y++)
        {
            for (var x = room.Left; x <= room.Right; x++)
                level.Map[level.Index(x, y)] = Terrain.Empty;
        }
    }

    private static void Decorate(Level level, List<Leaf> leaves, Random rng)
    {
        foreach (var leaf in leaves.Skip(1))
        {
            var room = leaf.Room!;
            if (room.Right - room.Left < 4 || room.Bottom - room.Top < 4)
                continue;

            var left = room.CenterX - 1;
            var top = room.CenterY - 1;
            if (left < room.Left || top < room.Top || left + 2 > room.Right || top + 2 > room.Bottom)
                continue;

            var clear = true;
            for (var y = top; y <= top + 2 && clear; y++)
            {
                for (var x = left; x <= left + 2; x++)
                {
                    if (level.Map[level.Index(x, y)] != Terrain.Empty)
                        clear = false;
                }
            }

            if (!clear)
                continue;

            for (var y = top; y <= top + 2; y++)
            {
                for (var x = left; x <= left + 2; x++)
                    level.Map[level.Index(x, y)] = Terrain.Water;
            }

            break;
        }

        for (var y = 1; y < level.Height - 1; y++)
        {
            for (var x = 1; x < level.Width - 1; x++)
            {
                var cell = level.Index(x, y);
                if (level.Map[cell] == Terrain.Empty && rng.Next(100) < 8)
                    level.Map[cell] = rng.Next(100) < 65 ? Terrain.Grass : Terrain.EmptyDeco;
                else if (level.Map[cell] == Terrain.Wall && rng.Next(100) < 12 && TouchesOpen(level, x, y))
                    level.Map[cell] = Terrain.WallDeco;
            }
        }
    }

    private static Room Farthest(List<Leaf> leaves, Room origin)
    {
        Room best = origin;
        var bestDistance = -1;
        foreach (var leaf in leaves)
        {
            var room = leaf.Room!;
            var dx = room.CenterX - origin.CenterX;
            var dy = room.CenterY - origin.CenterY;
            var distance = dx * dx + dy * dy;
            if (distance > bestDistance)
            {
                bestDistance = distance;
                best = room;
            }
        }

        return best;
    }

    private static void Validate(Level level, List<Leaf> leaves, HashSet<int> doors, int seed)
    {
        foreach (var cell in doors)
        {
            var x = cell % level.Width;
            var y = cell / level.Width;
            if (level.Map[cell] != Terrain.Door)
                Fail(level, seed, $"Door missing at {x},{y}.");
            if (!IsSingleDoor(level, x, y))
                Fail(level, seed, $"Door at {x},{y} does not sit in a one-tile doorway.");

            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0)
                        continue;
                    if (doors.Contains(level.Index(x + dx, y + dy)))
                        Fail(level, seed, $"Doors touch at {x},{y} and {x + dx},{y + dy}.");
                }
            }
        }

        foreach (var leaf in leaves)
        {
            foreach (var (x, y) in Boundary(leaf))
            {
                var cell = level.Index(x, y);
                if (doors.Contains(cell))
                    continue;

                var tile = level.Map[cell];
                if (tile != Terrain.Wall && tile != Terrain.WallDeco)
                    Fail(level, seed, $"Wall missing at {x},{y}.");
            }
        }
    }

    private static bool IsSingleDoor(Level level, int x, int y)
    {
        var north = IsWall(level, x, y - 1);
        var south = IsWall(level, x, y + 1);
        var west = IsWall(level, x - 1, y);
        var east = IsWall(level, x + 1, y);
        var floorNorth = IsFloor(level, x, y - 1);
        var floorSouth = IsFloor(level, x, y + 1);
        var floorWest = IsFloor(level, x - 1, y);
        var floorEast = IsFloor(level, x + 1, y);
        return (north && south && floorWest && floorEast)
            || (west && east && floorNorth && floorSouth);
    }

    private static bool IsWall(Level level, int x, int y)
    {
        var tile = level.Map[level.Index(x, y)];
        return tile == Terrain.Wall || tile == Terrain.WallDeco;
    }

    private static bool IsFloor(Level level, int x, int y)
    {
        var tile = level.Map[level.Index(x, y)];
        return tile is Terrain.Empty or Terrain.Grass or Terrain.EmptyDeco or Terrain.Water
            or Terrain.Entrance or Terrain.Exit;
    }

    private static bool TouchesOpen(Level level, int x, int y)
    {
        return IsOpen(level, x - 1, y)
            || IsOpen(level, x + 1, y)
            || IsOpen(level, x, y - 1)
            || IsOpen(level, x, y + 1);
    }

    private static bool IsOpen(Level level, int x, int y)
    {
        if (!level.InBounds(x, y))
            return false;

        var tile = level.Map[level.Index(x, y)];
        return tile != Terrain.Wall && tile != Terrain.WallDeco && tile != Terrain.Chasm;
    }

    private static IEnumerable<(int X, int Y)> Boundary(Leaf leaf)
    {
        for (var x = leaf.Left; x <= leaf.Right; x++)
        {
            yield return (x, leaf.Top);
            if (leaf.Bottom != leaf.Top)
                yield return (x, leaf.Bottom);
        }

        for (var y = leaf.Top + 1; y <= leaf.Bottom - 1; y++)
        {
            yield return (leaf.Left, y);
            yield return (leaf.Right, y);
        }
    }

    private static void CollectLeaves(Leaf node, List<Leaf> leaves)
    {
        if (node.ChildA == null || node.ChildB == null)
        {
            leaves.Add(node);
            return;
        }

        CollectLeaves(node.ChildA, leaves);
        CollectLeaves(node.ChildB, leaves);
    }

    private static Leaf? FindLeaf(Leaf node, int x, int y)
    {
        if (node.ChildA == null || node.ChildB == null)
        {
            return x > node.Left && x < node.Right && y > node.Top && y < node.Bottom
                ? node
                : null;
        }

        return FindLeaf(node.ChildA, x, y) ?? FindLeaf(node.ChildB, x, y);
    }

    private static void Fail(Level level, int seed, string message)
    {
        throw new InvalidOperationException($"Seed {seed}: {message}{Environment.NewLine}{Draw(level)}");
    }

    private static string Draw(Level level)
    {
        var text = new StringBuilder();
        for (var y = 0; y < level.Height; y++)
        {
            for (var x = 0; x < level.Width; x++)
            {
                text.Append(level.Map[level.Index(x, y)] switch
                {
                    Terrain.Wall => '#',
                    Terrain.WallDeco => '%',
                    Terrain.Door => '+',
                    Terrain.Empty => '.',
                    Terrain.Grass => '"',
                    Terrain.EmptyDeco => ',',
                    Terrain.Water => '~',
                    Terrain.Entrance => '<',
                    Terrain.Exit => '>',
                    _ => '?',
                });
            }

            text.AppendLine();
        }

        return text.ToString();
    }

    private sealed class Leaf
    {
        public int Left { get; init; }

        public int Top { get; init; }

        public int Right { get; init; }

        public int Bottom { get; init; }

        public Leaf? ChildA { get; set; }

        public Leaf? ChildB { get; set; }

        public bool Vertical { get; set; }

        public int Cut { get; set; }

        public Room? Room { get; set; }
    }

    private sealed class Link
    {
        public Leaf First { get; init; } = null!;

        public Leaf Second { get; init; } = null!;

        public int X { get; init; }

        public int Y { get; init; }
    }
}
