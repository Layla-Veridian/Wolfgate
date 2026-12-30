using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._WG.Psionics.Undercurrent;

/// <summary>The powers of the Undercurrent page.</summary>
[Serializable, NetSerializable]
public enum WGUndercurrentKind : byte
{
    Reach,
    Tint,
    Thought,
    Urge,
    Feeling,
    Touch,
    Thread,
}

/// <summary>One thing a psion can pick for an Undercurrent power: a thought's frame, an urge, a feeling or a touch.</summary>
[Prototype("wgUndercurrentOption")]
public sealed partial class WGUndercurrentOptionPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public WGUndercurrentKind Kind;

    /// <summary>What the psion's picker calls it.</summary>
    [DataField(required: true)]
    public LocId Name;

    /// <summary>What the reached person reads. Takes $psion, and $words in a thought's frame.</summary>
    [DataField(required: true)]
    public LocId Line;

    /// <summary>Only explicitly marked Thought templates ever accept typed words.</summary>
    [DataField]
    public bool Written;

    /// <summary>One-shot responses, offered only to the recipient.</summary>
    [DataField]
    public List<WGUndercurrentReply> Replies = new();

    /// <summary>A feeling's colour at the edges of their sight.</summary>
    [DataField]
    public Color? Colour;

    [DataField]
    public int Order;
}

/// <summary>One labelled response, either a private return to the Esper or an ordinary local emote.</summary>
[DataDefinition]
public sealed partial class WGUndercurrentReply
{
    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public LocId? Line;

    [DataField]
    public LocId? Emote;
}
