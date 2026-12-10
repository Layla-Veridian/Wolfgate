using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._WG.Psionics.Echo;

/// <summary>Someone the fleet is looking at through a psion: their screen, their hearing and their hands. Sent only to them.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class WGPsionicDreadComponent : Component
{
    public override bool SendOnlyToOwner => true;

    [DataField, AutoNetworkedField]
    public TimeSpan Start;

    [DataField, AutoNetworkedField]
    public TimeSpan Until;

    /// <summary>Multiplies the spread of every gun they shoot.</summary>
    [DataField, AutoNetworkedField]
    public float Spread = 3f;

    /// <summary>The widest a shaking hand throws a shot, in degrees.</summary>
    [DataField]
    public float MaxAngle = 35f;

    /// <summary>The heartbeat only they hear.</summary>
    [ViewVariables]
    public EntityUid? Heartbeat;
}

/// <summary>An Angler: called up out of the Undertow and bound to one psion. Its eye is drawn in their colour.</summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class WGPsionicAnglerComponent : Component
{
    [DataField, AutoNetworkedField]
    public Color Colour = WGPsionics.FleetBlue;

    /// <summary>The psion it is bound to.</summary>
    [ViewVariables]
    public EntityUid? Psion;

    [ViewVariables]
    public TimeSpan Until;

    /// <summary>When the offer to ghosts is withdrawn and the NPC keeps it.</summary>
    [ViewVariables]
    public TimeSpan OfferUntil;

    [ViewVariables]
    public bool Offered = true;

    /// <summary>Until when a strike has shown it to everyone.</summary>
    [ViewVariables]
    public TimeSpan? RevealedUntil;

    /// <summary>How far it may stray from its psion before it is brought back.</summary>
    [DataField]
    public float Leash = 15f;

    [DataField]
    public float RevealSeconds = 5f;

    [DataField]
    public float HushSeconds = 5f;
}

/// <summary>Sprite layers of the Angler.</summary>
public enum WGPsionicAnglerLayers : byte
{
    Eye,
}

/// <summary>How a mind looks to Read.</summary>
[Serializable, NetSerializable]
public enum WGPsionicMindState : byte
{
    Calm,
    Afraid,
    Hurt,
    Dying,
}

/// <summary>One mind as a reading psion sees it. <see cref="Marked"/> is the one they marked, wherever it is.</summary>
[Serializable, NetSerializable]
public readonly record struct WGPsionicMindLight(NetEntity Map, Vector2 Position, WGPsionicMindState State, bool Marked);

/// <summary>The minds a reading psion sees, sent to them alone about twice a second while they Look.</summary>
[Serializable, NetSerializable]
public sealed class WGPsionicReadSightEvent(List<WGPsionicMindLight> minds) : EntityEventArgs
{
    public readonly List<WGPsionicMindLight> Minds = minds;
}
