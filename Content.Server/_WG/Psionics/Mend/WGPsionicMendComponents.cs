using Content.Shared.Damage;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Server._WG.Psionics.Mend;

/// <summary>A psion looking a body over with Sounding.</summary>
[RegisterComponent]
public sealed partial class WGPsionicSoundingComponent : Component
{
    [DataField]
    public EntityUid Patient;
}

/// <summary>A body with bleeds psions are holding shut.</summary>
[RegisterComponent]
public sealed partial class WGPsionicStaunchedComponent : Component
{
    /// <summary>Each part held, and who holds it.</summary>
    [DataField]
    public Dictionary<EntityUid, EntityUid> Held = new();
}

/// <summary>A wound somebody has put something on since it last got worse, which is what Knit waits for.</summary>
[RegisterComponent]
public sealed partial class WGPsionicTendedComponent : Component;

/// <summary>Raised on a body part when a dressing, pack or ointment has done something for it.</summary>
[ByRefEvent]
public readonly record struct WGPartTendedEvent(DamageSpecifier Treated);

/// <summary>A body healing faster than it could by itself, and paying for it in food and water.</summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class WGPsionicQuickenedComponent : Component
{
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan Until;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan Next;

    /// <summary>How many times over the body does what it would do anyway: 1 is one more of it.</summary>
    [DataField]
    public float Extra = 3f;

    /// <summary>How much severity it takes off small wounds each second.</summary>
    [DataField]
    public float Closes = 0.125f;

    /// <summary>What each second costs the body, in food and in water.</summary>
    [DataField]
    public float Appetite = 0.25f;
}

/// <summary>A body inside a Harbour. It can't die there.</summary>
[RegisterComponent]
public sealed partial class WGPsionicHarbouredComponent : Component
{
    /// <summary>Whose Harbours it is in.</summary>
    [DataField]
    public HashSet<EntityUid> Psions = new();

    /// <summary>It had a brain when it came in, so losing it there still kills it afterwards.</summary>
    [DataField]
    public bool HadBrain;
}
