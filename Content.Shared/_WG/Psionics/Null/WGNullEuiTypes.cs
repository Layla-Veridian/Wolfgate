using Content.Shared.Eui;
using Robust.Shared.Serialization;

namespace Content.Shared._WG.Psionics.Null;

/// <summary>Console command names for Null's tools.</summary>
public static class WGNullCommands
{
    public const string Panel = "wg_nullpanel";
}

/// <summary>One of Null's on-off switches.</summary>
[Serializable, NetSerializable]
public enum WGNullSwitch : byte
{
    /// <summary>Whether psionics works at all.</summary>
    Enabled,

    /// <summary>Whether Null answers loud psions by herself.</summary>
    Autonomy,

    /// <summary>Whether ship-scale powers are allowed, or swapped for their safer variants.</summary>
    ShipScale,

    /// <summary>Whether the Undercurrent page exists.</summary>
    Undercurrent,

    /// <summary>Whether psions earn experience by themselves.</summary>
    Progression,

    /// <summary>Whether Null offers latency to people who fit, by herself.</summary>
    Offers,
}

/// <summary>Something a storyteller does to one player from the panel.</summary>
[Serializable, NetSerializable]
public enum WGNullAct : byte
{
    /// <summary>Makes them a psion at the rank in Number, or changes a psion's rank.</summary>
    SetRank,
    /// <summary>Sets the primary discipline to Text.</summary>
    SetPrimary,
    /// <summary>Sets the secondary discipline to Text.</summary>
    SetSecondary,
    Remove,
    /// <summary>Sets Holds to Number.</summary>
    SetHolds,
    /// <summary>Sets attention to Number without answering it.</summary>
    SetAttention,
    /// <summary>Adds Number experience.</summary>
    GrantExperience,
    /// <summary>Grants the Keystone in Text.</summary>
    GrantKeystone,
    RevokeKeystone,
    /// <summary>Takes the Undercurrent page away (Number above 0) or gives it back.</summary>
    BarUndercurrent,
    /// <summary>Appoints them Astral (Number above 0) or ends it.</summary>
    SetAstral,
    Headache,
    Nosebleed,
    /// <summary>Her voice, with Text as the line or one of her own.</summary>
    Whisper,
    /// <summary>Her eyes, with Text beneath or nothing.</summary>
    Eyes,
    BeSilent,
    /// <summary>The Stilling, for Number minutes.</summary>
    Still,
    Release,
    /// <summary>The fleet looks through them: a full hex now, a long Stilling after.</summary>
    LookThrough,
    /// <summary>Offers latency to someone who is not a psion.</summary>
    Offer,
}

/// <summary>What a storyteller tells the fleet's scout to do, on the map they are on.</summary>
[Serializable, NetSerializable]
public enum WGNullScoutOrder : byte
{
    /// <summary>Brings it to where the storyteller is, to stay.</summary>
    Summon,

    /// <summary>Lets it wander again.</summary>
    Release,
    Dismiss,

    /// <summary>Has it go by underneath the shrine nearest the storyteller, and on its way.</summary>
    Under,
}

/// <summary>One player as the panel lists them.</summary>
[Serializable, NetSerializable]
public sealed class WGNullPlayerEntry
{
    public NetEntity Entity;
    public string Name = string.Empty;
    public string Player = string.Empty;
    public bool Psion;

    public int Rank;
    public string? Primary;
    public string? Secondary;
    public int Holds;
    public int Capacity;
    public int Debt;
    public float Attention;
    public int Rung;
    public int BloodPaid;

    /// <summary>Seconds of the Stilling left; 0 when the field is open to them.</summary>
    public float Stilled;
    public float Field;
    public WGPsionicQuiet Quiet;
    public int? AmbientInterference;
    public float Experience;
    public float Needed;
    public bool TrialReady;
    public bool Chrome;
    public bool UndercurrentBarred;
    public bool Astral;
    public List<string> Keystones = new();

    /// <summary>Time spent in company this round, which is what Null's offer goes by.</summary>
    public float Company;

    /// <summary>Whether Null would make her offer to them as things stand.</summary>
    public bool Fits;
}

/// <summary>A discipline or Keystone the panel can name.</summary>
[Serializable, NetSerializable]
public sealed class WGNullNamedEntry(string id, string name, bool on)
{
    public readonly string Id = id;
    public readonly string Name = name;

    /// <summary>For a Keystone: whether Null lets it be used at the moment.</summary>
    public readonly bool On = on;
}

/// <summary>One number Null can turn, by the name of its cvar.</summary>
[Serializable, NetSerializable]
public sealed class WGNullVariableEntry(string cVar, float value, float standard)
{
    public readonly string CVar = cVar;
    public readonly float Value = value;
    public readonly float Standard = standard;
}

/// <summary>Everything Null's panel shows.</summary>
[Serializable, NetSerializable]
public sealed class WGNullEuiState : EuiStateBase
{
    public Dictionary<WGNullSwitch, bool> Switches = new();
    public List<WGNullVariableEntry> Variables = new();
    public List<WGNullNamedEntry> Disciplines = new();
    public List<WGNullNamedEntry> Keystones = new();
    public List<WGNullPlayerEntry> Players = new();

    /// <summary>Where the fleet's scout is on the storyteller's map, already localized.</summary>
    public string Scout = string.Empty;

    /// <summary>What the last thing done from this panel came to, already localized.</summary>
    public string? Status;
    public bool Error;
}

[Serializable, NetSerializable]
public sealed class WGNullSwitchMessage(WGNullSwitch which, bool on) : EuiMessageBase
{
    public readonly WGNullSwitch Which = which;
    public readonly bool On = on;
}

[Serializable, NetSerializable]
public sealed class WGNullVariableMessage(string cVar, float value) : EuiMessageBase
{
    public readonly string CVar = cVar;
    public readonly float Value = value;
}

[Serializable, NetSerializable]
public sealed class WGNullKeystoneMessage(string keystone, bool allowed) : EuiMessageBase
{
    public readonly string Keystone = keystone;
    public readonly bool Allowed = allowed;
}

/// <summary>Does one thing to one player.</summary>
[Serializable, NetSerializable]
public sealed class WGNullActMessage(NetEntity target, WGNullAct act, float number, string text) : EuiMessageBase
{
    public readonly NetEntity Target = target;
    public readonly WGNullAct Act = act;
    public readonly float Number = number;
    public readonly string Text = text;
}

/// <summary>Sends an announcement in Null's voice.</summary>
[Serializable, NetSerializable]
public sealed class WGNullAnnounceMessage(WGNullVoiceMode mode, string sender, string title, string body, bool chip) : EuiMessageBase
{
    public readonly WGNullVoiceMode Mode = mode;
    public readonly string Sender = sender;
    public readonly string Title = title;
    public readonly string Body = body;
    public readonly bool Chip = chip;
}

/// <summary>Lets everyone feel her.</summary>
[Serializable, NetSerializable]
public sealed class WGNullPresenceMessage(WGNullPresence strength, string line) : EuiMessageBase
{
    public readonly WGNullPresence Strength = strength;
    public readonly string Line = line;
}

/// <summary>The four effects the storyteller can request on the nearest sensor floor.</summary>
[Serializable, NetSerializable]
public enum WGNullFloorAct : byte
{
    Still,
    See,
    Enough,
    Visit,
}

/// <summary>Requests a local floor effect. The server picks the floor and supplies the words.</summary>
[Serializable, NetSerializable]
public sealed class WGNullFloorMessage(WGNullFloorAct act) : EuiMessageBase
{
    public readonly WGNullFloorAct Act = act;
}

/// <summary>Orders the fleet's scout about.</summary>
[Serializable, NetSerializable]
public sealed class WGNullScoutMessage(WGNullScoutOrder order) : EuiMessageBase
{
    public readonly WGNullScoutOrder Order = order;
}

/// <summary>Asks for the state again.</summary>
[Serializable, NetSerializable]
public sealed class WGNullRefreshMessage : EuiMessageBase;

/// <summary>What the person Null made her offer to answered.</summary>
[Serializable, NetSerializable]
public sealed class WGNullOfferAnswerMessage(bool accepted) : EuiMessageBase
{
    public readonly bool Accepted = accepted;
}
