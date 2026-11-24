using Content.Shared.Alert;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Server._WG.Moyo;

/// <summary>
/// A Moyo's membrane seals against low pressure: the body then spends water instead of heat, and freezes only once
/// it has dried out. Driven by WGSealedMembraneSystem.
/// </summary>
[RegisterComponent]
public sealed partial class WGSealedMembraneComponent : Component
{
    /// <summary>Felt pressure, in kPa, under which the membrane seals. A suit that holds pressure keeps it open.</summary>
    [DataField]
    public float SealPressure = 20f;

    /// <summary>Thirst lost a second while sealed and hydrated.</summary>
    [DataField]
    public float ThirstPerSecond = 1f;

    /// <summary>Multiplier on the water loss while the macrochondria is impaired.</summary>
    [DataField]
    public float ImpairedMacrochondriaFactor = 2f;

    /// <summary>Share of the heat exchange with the surroundings that still gets through a sealed, hydrated membrane.</summary>
    [DataField]
    public float SealedHeatFactor = 0.02f;

    /// <summary>The share once the body is Parched: the seal is failing and the cold comes in.</summary>
    [DataField]
    public float ParchedHeatFactor = 0.25f;

    /// <summary>Alert shown while sealed: severity 0 holding, 1 drying out.</summary>
    [DataField]
    public ProtoId<AlertPrototype> Alert = "WGMoyoMembrane";

    /// <summary>Whether the membrane is sealed right now.</summary>
    [ViewVariables]
    public bool Sealed;

    /// <summary>Whether the body still has the water to hold the seal (not Parched).</summary>
    [ViewVariables]
    public bool Hydrated = true;

    /// <summary>When the body last got an atmosphere reading; a stale seal is opened.</summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer))]
    public TimeSpan LastExposed;
}
