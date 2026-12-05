namespace PixelDungeon.Core.Levels;

/// <summary>
/// Tile ids are also the frames in tiles0.png. Flag bits match the original game.
/// </summary>
public static class Terrain
{
    public const int Chasm = 0;
    public const int Empty = 1;
    public const int Grass = 2;
    public const int EmptyWell = 3;
    public const int Wall = 4;
    public const int Door = 5;
    public const int OpenDoor = 6;
    public const int Entrance = 7;
    public const int Exit = 8;
    public const int Embers = 9;
    public const int LockedDoor = 10;
    public const int Pedestal = 11;
    public const int WallDeco = 12;
    public const int Barricade = 13;
    public const int EmptySp = 14;
    public const int HighGrass = 15;
    public const int SecretDoor = 16;
    public const int ToxicTrap = 17;
    public const int SecretToxicTrap = 18;
    public const int FireTrap = 19;
    public const int SecretFireTrap = 20;
    public const int ParalyticTrap = 21;
    public const int SecretParalyticTrap = 22;
    public const int InactiveTrap = 23;
    public const int EmptyDeco = 24;
    public const int LockedExit = 25;
    public const int UnlockedExit = 26;
    public const int PoisonTrap = 27;
    public const int SecretPoisonTrap = 28;
    public const int Sign = 29;
    public const int AlarmTrap = 30;
    public const int SecretAlarmTrap = 31;
    public const int LightningTrap = 32;
    public const int SecretLightningTrap = 33;
    public const int Well = 34;
    public const int Statue = 35;
    public const int StatueSp = 36;
    public const int GrippingTrap = 37;
    public const int SecretGrippingTrap = 38;
    public const int SummoningTrap = 39;
    public const int SecretSummoningTrap = 40;
    public const int Bookshelf = 41;
    public const int Alchemy = 42;
    public const int ChasmFloor = 43;
    public const int ChasmFloorSp = 44;
    public const int ChasmWall = 45;
    public const int ChasmWater = 46;

    public const int WaterTiles = 48;
    public const int Water = 63;

    public const int Passable = 0x01;
    public const int LosBlocking = 0x02;
    public const int Flamable = 0x04;
    public const int Secret = 0x08;
    public const int Solid = 0x10;
    public const int Avoid = 0x20;
    public const int Liquid = 0x40;
    public const int Pit = 0x80;
    public const int Unstitchable = 0x100;

    public static readonly int[] Flags = BuildFlags();

    public static int Discover(int terrain) => terrain switch
    {
        SecretDoor => Door,
        SecretFireTrap => FireTrap,
        SecretParalyticTrap => ParalyticTrap,
        SecretToxicTrap => ToxicTrap,
        SecretPoisonTrap => PoisonTrap,
        SecretAlarmTrap => AlarmTrap,
        SecretLightningTrap => LightningTrap,
        SecretGrippingTrap => GrippingTrap,
        SecretSummoningTrap => SummoningTrap,
        _ => terrain,
    };

    private static int[] BuildFlags()
    {
        var flags = new int[256];
        flags[Chasm] = Avoid | Pit | Unstitchable;
        flags[Empty] = Passable;
        flags[Grass] = Passable | Flamable;
        flags[EmptyWell] = Passable;
        flags[Water] = Passable | Liquid | Unstitchable;
        flags[Wall] = LosBlocking | Solid | Unstitchable;
        flags[Door] = Passable | LosBlocking | Flamable | Solid | Unstitchable;
        flags[OpenDoor] = Passable | Flamable | Unstitchable;
        flags[Entrance] = Passable;
        flags[Exit] = Passable;
        flags[Embers] = Passable;
        flags[LockedDoor] = LosBlocking | Solid | Unstitchable;
        flags[Pedestal] = Passable | Unstitchable;
        flags[WallDeco] = flags[Wall];
        flags[Barricade] = Flamable | Solid | LosBlocking;
        flags[EmptySp] = flags[Empty] | Unstitchable;
        flags[HighGrass] = Passable | LosBlocking | Flamable;
        flags[EmptyDeco] = flags[Empty];
        flags[LockedExit] = Solid;
        flags[UnlockedExit] = Passable;
        flags[Sign] = Passable | Flamable;
        flags[Well] = Avoid;
        flags[Statue] = Solid;
        flags[StatueSp] = flags[Statue] | Unstitchable;
        flags[Bookshelf] = flags[Barricade] | Unstitchable;
        flags[Alchemy] = Passable;
        flags[ChasmWall] = flags[Chasm];
        flags[ChasmFloor] = flags[Chasm];
        flags[ChasmFloorSp] = flags[Chasm];
        flags[ChasmWater] = flags[Chasm];
        flags[SecretDoor] = flags[Wall] | Secret | Unstitchable;
        flags[ToxicTrap] = Avoid;
        flags[SecretToxicTrap] = flags[Empty] | Secret;
        flags[FireTrap] = Avoid;
        flags[SecretFireTrap] = flags[Empty] | Secret;
        flags[ParalyticTrap] = Avoid;
        flags[SecretParalyticTrap] = flags[Empty] | Secret;
        flags[PoisonTrap] = Avoid;
        flags[SecretPoisonTrap] = flags[Empty] | Secret;
        flags[AlarmTrap] = Avoid;
        flags[SecretAlarmTrap] = flags[Empty] | Secret;
        flags[LightningTrap] = Avoid;
        flags[SecretLightningTrap] = flags[Empty] | Secret;
        flags[GrippingTrap] = Avoid;
        flags[SecretGrippingTrap] = flags[Empty] | Secret;
        flags[SummoningTrap] = Avoid;
        flags[SecretSummoningTrap] = flags[Empty] | Secret;
        flags[InactiveTrap] = flags[Empty];

        for (var i = WaterTiles; i < WaterTiles + 16; i++)
            flags[i] = flags[Water];

        return flags;
    }
}
