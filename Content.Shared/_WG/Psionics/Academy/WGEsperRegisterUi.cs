using Robust.Shared.Serialization;

namespace Content.Shared._WG.Psionics.Academy;

/// <summary>Something the lab has seen, and the day it saw it.</summary>
[DataRecord, Serializable, NetSerializable]
public readonly partial record struct WGEsperSeen(WGEsperProof Proof, string Day);

/// <summary>What there is to say about a file before it is opened.</summary>
[Serializable, NetSerializable]
public enum WGEsperFileMark : byte
{
    None,

    /// <summary>The lab has seen enough for a Handler to sign.</summary>
    Ready,

    /// <summary>A Handler has asked to take the certificate back, and the Envoy hasn't answered.</summary>
    Asked,

    Withdrawn,

    /// <summary>Only a judge has written them up. The lab has never read them.</summary>
    WrittenUp,
}

/// <summary>One line of the register. Whoever is aboard this shift comes first.</summary>
[Serializable, NetSerializable]
public readonly record struct WGEsperFileRow(int Id, string Name, int Number, WGEsperCertificate Certificate, WGEsperFileMark Mark, bool Aboard);

/// <summary>One file, as the person reading it may see it.</summary>
[Serializable, NetSerializable]
public sealed class WGEsperFileView
{
    public int Id;
    public int Number;
    public string Name = string.Empty;
    public string Species = string.Empty;
    public WGEsperCertificate Certificate;
    public WGEsperFileMark Mark;
    public List<WGEsperSeen> Seen = new();

    public string Signer = string.Empty;
    public string Signed = string.Empty;

    /// <summary>Who took it back, who agreed and when, once somebody has.</summary>
    public string WithdrawnBy = string.Empty;
    public string WithdrawnWith = string.Empty;
    public string Withdrawn = string.Empty;

    /// <summary>The Handler waiting for the Envoy's answer, and why they asked.</summary>
    public string AskedBy = string.Empty;
    public string AskedWhy = string.Empty;

    /// <summary>Whether it was the person reading who asked.</summary>
    public bool AskedHere;

    public bool WrittenUp;

    /// <summary>What a Handler could sign for now.</summary>
    public WGEsperCertificate Next;

    /// <summary>Why the person reading can't do a thing now, or empty if they can.</summary>
    public string NoSign = string.Empty;
    public string NoPrint = string.Empty;
    public string NoAsk = string.Empty;
    public string NoAgree = string.Empty;
    public string NoRefuse = string.Empty;
    public string NoStrike = string.Empty;
}

/// <summary>The register as one person at the console may see it. Sent to them alone.</summary>
[Serializable, NetSerializable]
public sealed class WGEsperRegisterMessage(bool cleared, List<WGEsperFileRow>? rows, int more, WGEsperFileView? open) : BoundUserInterfaceMessage
{
    /// <summary>Whether they may read it at all.</summary>
    public readonly bool Cleared = cleared;

    /// <summary>Null when the list is as it was.</summary>
    public readonly List<WGEsperFileRow>? Rows = rows;

    /// <summary>How many more there are than were sent.</summary>
    public readonly int More = more;
    public readonly WGEsperFileView? Open = open;
}

/// <summary>Turns to the register: which file is open, or 0, and which names to look for.</summary>
[Serializable, NetSerializable]
public sealed class WGEsperRegisterOpenMessage(int id, string search) : BoundUserInterfaceMessage
{
    public const int MaxSearch = 40;

    public readonly int Id = id;
    public readonly string Search = search;
}

/// <summary>A Handler signs for whatever the lab has seen enough of, and the card prints.</summary>
[Serializable, NetSerializable]
public sealed class WGEsperRegisterSignMessage(int id) : BoundUserInterfaceMessage
{
    public readonly int Id = id;
}

/// <summary>Prints somebody's card again.</summary>
[Serializable, NetSerializable]
public sealed class WGEsperRegisterPrintMessage(int id) : BoundUserInterfaceMessage
{
    public readonly int Id = id;
}

/// <summary>A Handler asks to take a certificate back.</summary>
[Serializable, NetSerializable]
public sealed class WGEsperRegisterAskMessage(int id, string why) : BoundUserInterfaceMessage
{
    public const int MaxWhy = 140;

    public readonly int Id = id;
    public readonly string Why = why;
}

/// <summary>The Envoy's answer, or the Handler thinking better of it.</summary>
[Serializable, NetSerializable]
public sealed class WGEsperRegisterAnswerMessage(int id, bool agree) : BoundUserInterfaceMessage
{
    public readonly int Id = id;
    public readonly bool Agree = agree;
}

/// <summary>A Handler strikes out a judge's charge.</summary>
[Serializable, NetSerializable]
public sealed class WGEsperRegisterStrikeMessage(int id) : BoundUserInterfaceMessage
{
    public readonly int Id = id;
}

[Serializable, NetSerializable]
public enum WGEsperCertificateUiKey : byte
{
    Key,
}

[Serializable, NetSerializable]
public enum WGEsperCertificateVisuals : byte
{
    /// <summary>A <see cref="WGEsperCertificateCover"/>.</summary>
    Cover,
}

/// <summary>How a card looks from outside: whether somebody is reading it, and whether its seal has been cut out.</summary>
[Serializable, NetSerializable]
public enum WGEsperCertificateCover : byte
{
    Closed,
    Open,
    ClosedCut,
    OpenCut,
}

/// <summary>What is printed on a card. It stays as it was printed, whatever the register says later.</summary>
[DataDefinition, Serializable, NetSerializable]
public sealed partial class WGEsperCertificateState : BoundUserInterfaceState
{
    [DataField]
    public string Name = string.Empty;

    [DataField]
    public string Species = string.Empty;

    [DataField]
    public int Number;

    [DataField]
    public WGEsperCertificate Certificate;

    [DataField]
    public List<WGEsperSeen> Seen = new();

    [DataField]
    public string Signer = string.Empty;

    [DataField]
    public string Signed = string.Empty;

    /// <summary>The words on the stamp once the lab has cut the seal out, or empty.</summary>
    [DataField]
    public string Withdrawn = string.Empty;

    /// <summary>The lab's photograph of the bearer. It fades when a card is put away between shifts.</summary>
    public WGEsperPortrait? Portrait;

    /// <summary>The same card with its seal cut out.</summary>
    public WGEsperCertificateState Cut(string withdrawn)
    {
        return new WGEsperCertificateState
        {
            Name = Name,
            Species = Species,
            Number = Number,
            Certificate = Certificate,
            Seen = Seen,
            Signer = Signer,
            Signed = Signed,
            Withdrawn = withdrawn,
            Portrait = Portrait,
        };
    }
}
