using Content.Shared._Common.Consent;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Undercurrent;
using Content.Shared.Chat;
using Content.Shared.Database;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Server._WG.Psionics.Undercurrent;

public sealed partial class WGUndercurrentSystem
{
    private int _nextPrompt;

    /// <summary>One unanswered prompt per recipient. Another sender can't replace a choice mid-click.</summary>
    private bool Offer(EntityUid psion, WGUndercurrentGuardComponent guard, WGUndercurrentComponent under,
        WGUndercurrentOptionPrototype option, TimeSpan now)
    {
        if (option.Replies.Count == 0)
            return true;

        if (under.Prompt != null && now < under.PromptUntil)
        {
            Tell(psion, "wg-undercurrent-refuse-pace");
            return false;
        }

        guard.PromptFrom = psion;
        under.Prompt = option.ID;
        under.PromptId = ++_nextPrompt;
        under.PromptFrom = Name(psion);
        under.PromptUntil = now + (option.Kind == WGUndercurrentKind.Urge ? UrgeTime : TimeSpan.FromSeconds(15));
        return true;
    }

    private void OnReply(WGUndercurrentReplyEvent msg, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is { } uid)
            Reply(uid, msg.Prompt, msg.Choice, args.SenderSession);
    }

    /// <summary>Consume the exact offer once. Only the server chooses the partner, text and channel.</summary>
    public bool Reply(EntityUid uid, int prompt, int choice, ICommonSession? session = null)
    {
        if (!TryComp<WGUndercurrentComponent>(uid, out var under)
            || under.PromptId != prompt
            || under.Prompt is not { } id
            || !TryComp<WGUndercurrentGuardComponent>(uid, out var guard)
            || guard.PromptFrom is not { } psion
            || !_proto.TryIndex(id, out var option))
            return false;

        if (choice == WGUndercurrentReplyEvent.Dismiss)
        {
            ClearPrompt(uid, guard, under);
            return true;
        }

        if (choice < 0 || choice >= option.Replies.Count)
            return false;

        var now = _timing.CurTime;
        if (now >= under.PromptUntil
            || !IsReaching(psion, uid)
            || !TryComp<WGPsionComponent>(psion, out var comp)
            || comp.UndercurrentBarred
            || !_cfg.GetCVar(WGPsionicsCVars.Enabled)
            || !_cfg.GetCVar(WGPsionicsCVars.Undercurrent)
            || _bodies.IsDead(psion)
            || !MayUse(psion, uid, option.Kind, now))
        {
            ClearPrompt(uid, guard, under);
            return false;
        }

        var reply = option.Replies[choice];
        var from = under.PromptFrom;
        ClearPrompt(uid, guard, under);
        if (reply.Emote is { } emote)
        {
            _chat.TrySendInGameICMessage(uid, Loc.GetString(emote, ("psion", from)), InGameICChatType.Emote,
                ChatTransmitRange.Normal, player: session);
        }
        else if (reply.Line is { } line)
        {
            var words = Loc.GetString(line, ("partner", FormattedMessage.EscapeText(Name(uid))));
            Send(psion, comp.Colour, words);
            Tell(uid, "wg-undercurrent-sent");
            _adminLog.Add(LogType.WGPsionics, LogImpact.Low,
                $"{ToPrettyString(uid):player} replied to {ToPrettyString(psion):target} through the Undercurrent: {id} / {choice}");
        }
        else
            return false;

        return true;
    }

    private void ClearPrompt(EntityUid uid, WGUndercurrentGuardComponent guard, WGUndercurrentComponent under)
    {
        guard.PromptFrom = null;
        under.Prompt = null;
        under.PromptFrom = string.Empty;
        under.PromptUntil = TimeSpan.Zero;
        Dirty(uid, under);
    }

    /// <summary>The consent event runs before the new settings are installed.</summary>
    private void CancelPrompt(EntityUid uid, ProtoId<ConsentTogglePrototype> toggle, EntityUid? from = null)
    {
        if (TryComp<WGUndercurrentGuardComponent>(uid, out var guard)
            && (from == null || guard.PromptFrom == from)
            && TryComp<WGUndercurrentComponent>(uid, out var under)
            && under.Prompt is { } id && _proto.TryIndex(id, out var option)
            && Permission(option.Kind) == toggle)
            ClearPrompt(uid, guard, under);
    }
}
