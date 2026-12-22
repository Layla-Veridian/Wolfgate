namespace Content.Server._WG.Psionics.Lab;

/// <summary>
/// Where the control console and its machines stand in the test room, by tile from its middle. The room is 23 by 15
/// tiles with its walls, split at x 1 by an observation divider that has one opening, at (1, 0). The console is on the
/// Handler's side and everything it tests with is on the Esper's.
/// </summary>
public static class WGEsperLabRoomKit
{
    public static readonly (string Prototype, int X, int Y)[] Fixtures =
    {
        ("WGEsperLabControl", -1, 2),
        ("WGEsperLabBlastDoor", 1, 0),
        ("WGEsperInterference", 4, 6),
        ("WGEsperInterference", 8, 6),
        ("WGEsperLabLamp", 3, 6),
        ("WGEsperLabLamp", 9, 6),
        ("WGEsperLabLamp", 3, -6),
        ("WGEsperLabLamp", 9, -6),
        ("WGEsperTestPlate", 4, 2),
        ("WGEsperTestPlate", 8, 2),
        ("WGEsperTestPlate", 4, -2),
        ("WGEsperTestPlate", 8, -2),
        ("WGEsperLabCat", 6, -4),
    };
}
