using Robust.Shared.GameStates;

namespace Content.Shared._WG.Liquids;

/// <summary>
/// Swimming that depends on the temperature of the water touching the body, set by <c>WGSwimThermalSystem</c> on the
/// server from the same reading the swimmer's own examine shows. It stacks with <see cref="WGSwimAffinityComponent"/>,
/// fins, armour and towing, and the usual cap at land speed still applies. Water kept off by a pressure suit with a
/// pressure helmet, as for heat exchange, leaves the swimmer at 1.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class WGSwimThermalComponent : Component
{
    /// <summary>Water temperature in degrees Celsius to swimming speed multiplier, joined by straight lines and held flat past either end.</summary>
    [DataField(required: true)]
    public Dictionary<float, float> Speed = new();

    /// <summary>Water temperature in degrees Celsius to swimming stamina multiplier, read the same way. Empty leaves stamina alone.</summary>
    [DataField]
    public Dictionary<float, float> Effort = new();

    /// <summary>Self-examine line while the water speeds the swimmer up, or null for none.</summary>
    [DataField]
    public LocId? FasterText;

    /// <summary>Self-examine line while the water slows the swimmer down, or null for none.</summary>
    [DataField]
    public LocId? SlowerText;

    /// <summary>Speed multiplier from the last water the body swam in. It stays after leaving the water and applies only while swimming.</summary>
    [DataField, AutoNetworkedField]
    public float CurrentSpeed = 1f;

    /// <summary>Stamina multiplier from the last water the body swam in.</summary>
    [DataField, AutoNetworkedField]
    public float CurrentEffort = 1f;
}

public static class WGSwimThermal
{
    /// <summary>Read a temperature curve: straight lines between its points, flat past the coldest and warmest.</summary>
    public static float Evaluate(Dictionary<float, float> curve, float celsius)
    {
        if (curve.Count == 0)
            return 1f;

        float? lowT = null, lowV = null, highT = null, highV = null;
        foreach (var (t, v) in curve)
        {
            if (t <= celsius && (lowT == null || t > lowT))
                (lowT, lowV) = (t, v);
            if (t >= celsius && (highT == null || t < highT))
                (highT, highV) = (t, v);
        }

        if (lowT == null)
            return highV!.Value;
        if (highT == null)
            return lowV!.Value;
        if (highT.Value <= lowT.Value)
            return lowV!.Value;

        var share = (celsius - lowT.Value) / (highT.Value - lowT.Value);
        return lowV!.Value + (highV!.Value - lowV.Value) * share;
    }
}

/// <summary>How open water's temperature falls with depth, shared by swimmers, divers, floods and pumps.</summary>
public static class WGWaterTemperature
{
    /// <summary>Depth in metres at which the sea reaches its deep temperature: a trench.</summary>
    public const float DeepDepth = 8f;

    /// <summary>Coldest open liquid water, 1 C: colder and it is ice.</summary>
    public const float Coldest = 274.15f;

    /// <summary>Warmest open water a world's climate can give, 35 C.</summary>
    public const float Warmest = 308.15f;

    /// <summary>Water for a world without a climate, as before temperatures followed the world: 25 C.</summary>
    public const float Default = 298.15f;

    /// <summary>Kelvin at a depth: straight down from the surface to the deep temperature at <see cref="DeepDepth"/>, never warmer below than above.</summary>
    public static float AtDepth(float surface, float deep, float depth)
    {
        deep = MathF.Min(deep, surface);
        return surface + (deep - surface) * Math.Clamp(depth / DeepDepth, 0f, 1f);
    }

    /// <summary>Open water that follows a world's seasonal air, kept liquid and short of hot.</summary>
    public static float FromAir(float air) => Math.Clamp(air, Coldest, Warmest);
}
