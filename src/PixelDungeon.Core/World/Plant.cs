namespace PixelDungeon.Core.World;

public enum PlantKind
{
    Dewcatcher,
    Sungrass,
}

public sealed class Plant
{
    public Plant(PlantKind kind, int cell)
    {
        Kind = kind;
        Cell = cell;
    }

    public PlantKind Kind { get; }

    public int Cell { get; }

    public string Name => Kind == PlantKind.Dewcatcher ? "露水草" : "太陽草";
}
