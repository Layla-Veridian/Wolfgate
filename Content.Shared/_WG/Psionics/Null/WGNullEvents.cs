using Robust.Shared.Serialization;

namespace Content.Shared._WG.Psionics.Null;

/// <summary>What Null shows one player.</summary>
[Serializable, NetSerializable]
public enum WGNullVisionKind : byte
{
    /// <summary>Her eyes open over the view for a moment.</summary>
    Eyes,

    /// <summary>The flash, the eyes and the order: the view whites out and every sound goes with it.</summary>
    Silence,
}

/// <summary>A vision of Null, for the one player it is sent to.</summary>
[Serializable, NetSerializable]
public sealed class WGNullVisionEvent(WGNullVisionKind kind, string? line, float seconds) : EntityEventArgs
{
    public readonly WGNullVisionKind Kind = kind;

    /// <summary>Words under the eyes, already localized; none for the eyes alone.</summary>
    public readonly string? Line = line;

    public readonly float Seconds = seconds;
}
