using Content.Shared.Alert;
using Content.Shared.Radiation.Components;
using Robust.Shared.Prototypes;

namespace Content.Server._WG.Moyo;

/// <summary>
/// What a body made for the abyss feels on a station: radiation as a flutter in the antennae, the press and the
/// warmth of whatever surrounds it, and the field of an artifact close by, which can reach back into the deep-core.
/// Driven by WGMoyoSensesSystem.
/// </summary>
[RegisterComponent]
public sealed partial class WGMoyoSensesComponent : Component
{
    /// <summary>Alert shown while the body stands in radiation; its severity is the Geiger danger level, 1 to 4.</summary>
    [DataField]
    public ProtoId<AlertPrototype> RadiationAlert = "WGMoyoRadiationSense";

    /// <summary>Tiles within which the strongest source is named when the field rises.</summary>
    [DataField]
    public float SourceRange = 20f;

    /// <summary>The action that reads pressure, temperature and a nearby artifact.</summary>
    [DataField]
    public EntProtoId Action = "WGActionMoyoSense";

    [DataField]
    public EntityUid? ActionEntity;

    /// <summary>Tiles within which an artifact is felt, and within which its unlocking can shake the deep-core.</summary>
    [DataField]
    public float ArtifactRange = 3f;

    /// <summary>Chance that a node unlocking nearby destabilises the deep-core, before the artifact's own state adds to it.</summary>
    [DataField]
    public float FlareChance = 0.05f;

    /// <summary>Added to the chance for every node the artifact already had unlocked.</summary>
    [DataField]
    public float FlareChancePerNode = 0.03f;

    /// <summary>Added to the chance for every level of depth of the node that unlocked.</summary>
    [DataField]
    public float FlareChancePerDepth = 0.05f;

    /// <summary>The most the chance can reach.</summary>
    [DataField]
    public float FlareChanceMax = 0.6f;

    /// <summary>Joules a flare dumps into the body: about seven kelvin, past the burn line.</summary>
    [DataField]
    public float FlareHeat = 20000f;

    /// <summary>Seconds a flare leaves the body paralysed.</summary>
    [DataField]
    public float FlareStun = 3f;

    /// <summary>The danger level the alert shows now.</summary>
    [ViewVariables]
    public GeigerDangerLevel Level;
}
