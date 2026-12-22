using Content.Shared._WG.Psionics.Lab;

namespace Content.Server._WG.Psionics.Lab;

/// <summary>A hand-held fork that reads how loud the room is. Anyone can use it; it says nothing about people.</summary>
[RegisterComponent]
public sealed partial class WGSurveyForkComponent : Component
{
    [DataField]
    public TimeSpan Delay = TimeSpan.FromSeconds(1.5);

    public TimeSpan Next;

    /// <summary>Last band read, 0 (silent) to 3 (loud); -1 before the first strike.</summary>
    public int Reading = -1;

    /// <summary>The interference it last read.</summary>
    public WGEsperInterferenceLevel Interference;
}

/// <summary>
/// A chair that records a seated Esper's baseline. A full, uninterrupted session of Being Still prints a research disk.
/// It needs power and sweeps for anyone seated, so the sweep alone shows nothing about who is in it.
/// </summary>
[RegisterComponent]
public sealed partial class WGMindScannerComponent : Component
{
    /// <summary>Seconds of unbroken stillness a session takes.</summary>
    [DataField]
    public float Session = 60f;

    [DataField]
    public int BasePoints = 1500;

    /// <summary>Extra points for each Hold the Esper can carry, so stronger Espers give a larger record.</summary>
    [DataField]
    public int PointsPerHold = 250;

    /// <summary>How long one Esper must wait before their next record is worth taking.</summary>
    [DataField]
    public TimeSpan Cooldown = TimeSpan.FromMinutes(10);

    [DataField]
    public string Record = "WGEsperScanRecord";

    public EntityUid? Subject;
    public float Progress;
    public bool Warned;
}

/// <summary>When an Esper may next give a scanner record. Survives changing chairs, not rounds.</summary>
[RegisterComponent]
public sealed partial class WGMindScannedComponent : Component
{
    public TimeSpan Next;
}

/// <summary>
/// One of a pair of sealed cradles that keeps a single small specimen in both until someone looks.
/// Cradles pair with the nearest free anchored cradle on the same grid.
/// </summary>
[RegisterComponent]
public sealed partial class WGSuperpositionCradleComponent : Component
{
    /// <summary>Furthest apart, in tiles, two cradles can pair and hold a superposition.</summary>
    [DataField]
    public float Range = 12f;

    public EntityUid? Partner;

    /// <summary>The cradle that physically holds the specimen while it is superposed.</summary>
    public bool Origin;

    public bool Superposed;

    public int Here;
    public int There;
}
