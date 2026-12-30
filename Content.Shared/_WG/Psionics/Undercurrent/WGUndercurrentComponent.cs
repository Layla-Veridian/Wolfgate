using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;

namespace Content.Shared._WG.Psionics.Undercurrent;

/// <summary>
/// What the Undercurrent is doing to someone right now, for their own screen: who is reaching them, a tint, a
/// feeling, a thread, a prompt they may answer. Sent to its owner only, so no other client learns any of it.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class WGUndercurrentComponent : Component
{
    public override bool SendOnlyToOwner => true;

    /// <summary>The names of the psions reaching them now, so it is never anonymous.</summary>
    [DataField, AutoNetworkedField]
    public List<string> Reaching = new();

    [DataField, AutoNetworkedField]
    public Color TintColour;

    [DataField, AutoNetworkedField]
    public WGUndercurrentPattern TintPattern;

    /// <summary>The tint's alpha at the very edge of the view.</summary>
    [DataField, AutoNetworkedField]
    public float TintStrength;

    [DataField, AutoNetworkedField, AutoPausedField]
    public TimeSpan TintUntil;

    [DataField, AutoNetworkedField]
    public Color FeelingColour;

    [DataField, AutoNetworkedField, AutoPausedField]
    public TimeSpan FeelingUntil;

    [DataField, AutoNetworkedField]
    public Color ThreadColour;

    /// <summary>Whose way the thread points.</summary>
    [DataField, AutoNetworkedField]
    public string ThreadName = string.Empty;

    /// <summary>Where that psion is, in the world, refreshed about once a second.</summary>
    [DataField, AutoNetworkedField]
    public Vector2 ThreadAt;

    [DataField, AutoNetworkedField]
    public int ThreadMap;

    [DataField, AutoNetworkedField, AutoPausedField]
    public TimeSpan ThreadUntil;

    /// <summary>Identifies this delivery, even if two Espers pick the same gesture.</summary>
    [DataField, AutoNetworkedField]
    public int PromptId;

    /// <summary>One outstanding interaction at a time.</summary>
    [DataField, AutoNetworkedField]
    public ProtoId<WGUndercurrentOptionPrototype>? Prompt;

    [DataField, AutoNetworkedField]
    public string PromptFrom = string.Empty;

    [DataField, AutoNetworkedField, AutoPausedField]
    public TimeSpan PromptUntil;

    /// <summary>Whether anything is showing at this moment.</summary>
    public bool Active(TimeSpan now)
    {
        return Reaching.Count > 0 || now < TintUntil || now < FeelingUntil || now < ThreadUntil || Prompt != null && now < PromptUntil;
    }
}
