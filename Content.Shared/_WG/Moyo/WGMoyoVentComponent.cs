using Content.Shared.Damage;
using Content.Shared.FixedPoint;
using Robust.Shared.GameStates;

namespace Content.Shared._WG.Moyo;

/// <summary>
/// The vent on a Moyo's back: an organ that breathes radiation out of the body and sheds its heat into the air, and
/// the surgeries' marker for it.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class WGMoyoVentComponent : Component
{
    /// <summary>Systemic Radiation taken out of the body a second while the vent is healthy.</summary>
    [DataField]
    public float RadiationPerSecond = 0.5f;

    /// <summary>Multiplier on the rates while the vent is impaired; a failed vent clears and sheds nothing.</summary>
    [DataField]
    public float ImpairedFactor = 0.5f;

    /// <summary>Kelvin over the body's normal temperature past which the vent sheds heat: just under the Hot alert.</summary>
    [DataField]
    public float ExhaustAbove = 1.5f;

    /// <summary>Joules a second the skin sheds into the air on the body's tile, at most.</summary>
    [DataField]
    public float ExhaustWatts = 6000f;

    /// <summary>Seconds for the exhaust to close about two thirds of an overheated core's gap to the skin.</summary>
    [DataField]
    public float CoreExhaustSeconds = 10f;

    /// <summary>Thirst the body spends per kilojoule of skin heat the exhaust sheds: the heat leaves as steam.</summary>
    [DataField]
    public float ThirstPerKilojoule = 0.2f;

    /// <summary>Multiplier on the exhaust once the body is Parched and has no water left to shed heat with.</summary>
    [DataField]
    public float ParchedFactor = 0.25f;

    /// <summary>
    /// Thirst the body spends per kilojoule it sheds in vacuum, where there is no air to warm and the heat leaves as
    /// thrown water: five times the steam rate.
    /// </summary>
    [DataField]
    public float VacuumThirstPerKilojoule = 1f;

    /// <summary>Chance, each second the vent sheds into vacuum, that the spray freezes before it clears the back and bites it.</summary>
    [DataField]
    public float VacuumBiteChance = 0.05f;

    /// <summary>What one bite does to the body.</summary>
    [DataField]
    public DamageSpecifier VacuumBiteDamage = new() { DamageDict = { ["Cold"] = FixedPoint2.New(3) } };

    /// <summary>Server: the body was over the exhaust line at the last tick. The popup comes once per spell.</summary>
    [ViewVariables]
    public bool Exhausting;
}
