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

/// <summary>How heavily Null's presence falls on everyone.</summary>
[Serializable, NetSerializable]
public enum WGNullPresence : byte
{
    /// <summary>A doubt: the sound dips and the edges of the view cool.</summary>
    Doubt,

    /// <summary>A hush: most of the sound goes, and the line is shown on the view.</summary>
    Hush,

    /// <summary>A weight: silence, and her eyes over everyone's view.</summary>
    Weight,
}

/// <summary>Null, felt by everyone at once: the sound drops away, the edges of the view cool, and one line arrives.</summary>
[Serializable, NetSerializable]
public sealed class WGNullPresenceEvent(WGNullPresence strength, string? line, float seconds) : EntityEventArgs
{
    public readonly WGNullPresence Strength = strength;

    /// <summary>The line, already localized or written by a storyteller; none for the feeling alone.</summary>
    public readonly string? Line = line;

    public readonly float Seconds = seconds;
}

/// <summary>How one of Null's announcements is written.</summary>
[Serializable, NetSerializable]
public enum WGNullVoiceMode : byte
{
    /// <summary>In words, for everyone.</summary>
    Words,

    /// <summary>In silence code. Psions are given the words beneath it.</summary>
    SilenceCode,

    /// <summary>In shapes nobody is given the words for, and nobody can work out.</summary>
    Sealed,
}

/// <summary>Limits the panel and the server share.</summary>
public static class WGNullLimits
{
    public const int MaxLine = 200;
    public const int MaxSender = 48;
    public const int MaxTitle = 80;
    public const int MaxBody = 600;
}
