namespace Content.Server._WG.Moyo;

/// <summary>
/// A Moyo grows back what it loses at the edges, one part at a time and paid for in deep-blue: nothing grows while
/// the body is short of it, so never in a fight. The head and the trunk do not come back. Driven by
/// WGMoyoRegrowthSystem.
/// </summary>
[RegisterComponent]
public sealed partial class WGMoyoRegrowthComponent : Component
{
    /// <summary>Body prototype slots that grow back, and the seconds each takes.</summary>
    [DataField]
    public Dictionary<string, float> Slots = new()
    {
        ["right arm"] = 360f,
        ["left arm"] = 360f,
        ["right leg"] = 360f,
        ["left leg"] = 360f,
        ["right hand"] = 180f,
        ["left hand"] = 180f,
        ["right foot"] = 180f,
        ["left foot"] = 180f,
    };

    /// <summary>Share of its deep-blue the body needs before anything grows.</summary>
    [DataField]
    public float MinBloodLevel = 0.95f;

    /// <summary>Units of deep-blue a second of growth uses up, just under what the body makes.</summary>
    [DataField]
    public float BloodPerSecond = 0.3f;

    /// <summary>The slot growing back now, if any.</summary>
    [ViewVariables]
    public string? Growing;

    /// <summary>Seconds of growth put into that slot so far.</summary>
    [ViewVariables]
    public float Progress;
}
