using Robust.Shared.GameStates;

namespace Content.Shared._WG.Psionics.Undertow;

/// <summary>
/// A psion looking into the Undertow. Sent only to its owner, whose client turns the view over while it is there.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class WGPsionicLookingComponent : Component
{
    public override bool SendOnlyToOwner => true;
}

/// <summary>Someone sunk in the Undertow: half out of the world, and seen only by psion eyes.</summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class WGPsionicSunkComponent : Component;
