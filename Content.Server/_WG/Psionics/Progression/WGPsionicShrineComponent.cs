using Content.Shared._WG.Psionics.Progression;

namespace Content.Server._WG.Psionics.Progression;

/// <summary>A shrine: where a psion with enough behind them goes deeper, and where they choose what they are.</summary>
[RegisterComponent]
public sealed partial class WGPsionicShrineComponent : Component
{
    /// <summary>What this shrine asks.</summary>
    [DataField]
    public WGPsionicTrial Trial;

    /// <summary>When it will next answer each psion it has turned away.</summary>
    [DataField]
    public Dictionary<EntityUid, TimeSpan> TurnedAway = new();
}
