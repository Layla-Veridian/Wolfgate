using Content.Server.Chat.Managers;
using Content.Shared.Chat;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server._WG.Psionics.Hooks;

/// <summary>Seam: everything psionics says through the game's chat.</summary>
public sealed partial class WGPsionicChatHooks : EntitySystem
{
    [Dependency] private IChatManager _chat = default!;

    /// <summary>
    /// A line only one player sees, in their chat. The markup is trusted: anything a player typed must go through
    /// <see cref="Escape"/> first.
    /// </summary>
    public bool Private(EntityUid to, string markup)
    {
        if (!TryComp<ActorComponent>(to, out var actor))
            return false;

        var plain = FormattedMessage.RemoveMarkupPermissive(markup);
        _chat.ChatMessageToOne(ChatChannel.Emotes, plain, markup, EntityUid.Invalid, false, actor.PlayerSession.Channel, recordReplay: false);
        return true;
    }

    /// <summary>Makes a player's words safe to put inside markup.</summary>
    public string Escape(string text)
    {
        return FormattedMessage.EscapeText(text);
    }
}
