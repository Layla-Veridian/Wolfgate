namespace Content.Server._WG.Moyo;

/// <summary>
/// A body that makes its own deep-blue and takes no blood from outside: no blood pack, drip or pod refills it, and it
/// comes back at one flat rate whatever state the body is in. Only a deep-blue pack (WGMoyoDeepBluePackComponent) or
/// deep-blue its chem stream metabolises adds to it. Driven by WGMoyoDeepBlueSystem;
/// BloodstreamSystem.TryModifyBloodLevel refuses to add blood to a body that carries this.
/// </summary>
[RegisterComponent]
public sealed partial class WGMoyoDeepBlueComponent : Component
{
    /// <summary>Units of deep-blue the body makes a second while alive.</summary>
    [DataField]
    public float RefillPerSecond = 0.33f;
}
