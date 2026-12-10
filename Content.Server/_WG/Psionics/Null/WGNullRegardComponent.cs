namespace Content.Server._WG.Psionics.Null;

/// <summary>What Null has noticed of someone this round: the time they have spent in company, and whether she has made her offer.</summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class WGNullRegardComponent : Component
{
    /// <summary>Time in company, counted once for every stretch of talk or emoting with someone else close by.</summary>
    [DataField]
    public float Company;

    /// <summary>When talking next counts.</summary>
    [DataField, AutoPausedField]
    public TimeSpan NextCredit;

    /// <summary>Null has already made her offer, whatever the answer was.</summary>
    [DataField]
    public bool Offered;
}

/// <summary>The fleet is looking through this psion: black eyes and a full hex, until the Stilling that pays for it.</summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class WGNullLookedThroughComponent : Component
{
    [DataField, AutoPausedField]
    public TimeSpan Until;

    /// <summary>The colour their eyes were, to give back.</summary>
    [DataField]
    public Color? Eyes;
}
