using Content.Server._WG.Psionics.Hooks;
using Content.Server._WG.Psionics.Hush;
using Content.Server.Administration.Logs;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Null;
using Content.Shared.Database;
using Content.Shared.Popups;
using Content.Shared.Stunnable;
using Robust.Server.GameObjects;
using Robust.Shared.Player;
using Robust.Shared.Random;

namespace Content.Server._WG.Psionics.Null;

/// <summary>
/// Null's answers to a psion who has been loud, one rung at a time: a headache, a nosebleed, a whisper, her eyes, the
/// order to be silent, and the Stilling. Each is also something a storyteller can send by hand.
/// </summary>
public sealed partial class WGNullSystem
{
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private TransformSystem _transform = default!;
    [Dependency] private WGPsionicBodyHooks _bodies = default!;
    [Dependency] private WGPsionicChatHooks _chatHooks = default!;
    [Dependency] private WGPsionicHushSystem _hush = default!;
    [Dependency] private Strain.WGPsionicStrainSystem _strain = default!;

    /// <summary>The attention each rung is answered at, lowest first.</summary>
    private static readonly float[] Rungs = { 25f, 45f, 65f, 85f, 110f, 140f };

    public const int HeadacheRung = 1;
    public const int NosebleedRung = 2;
    public const int WhisperRung = 3;
    public const int EyesRung = 4;
    public const int SilenceRung = 5;
    public const int StillingRung = 6;

    /// <summary>A rung can be answered again once attention has fallen this far below it.</summary>
    private const float RungSlack = 10f;

    /// <summary>Holds borrowed within Null's memory that earn the order to be silent, whatever the attention.</summary>
    private const int BloodForSilence = 3;

    /// <summary>Attention left after the Stilling: she has made her point.</summary>
    private const float AttentionAfterStilling = 50f;

    /// <summary>How many lines each of her voices has in Fluent.</summary>
    private const int WhisperLines = 5;
    private const int EyesLines = 4;

    private const float EyesSeconds = 2.2f;

    /// <summary>The first part of the Stilling takes the voice as well.</summary>
    private static readonly TimeSpan StillingHush = TimeSpan.FromMinutes(1);

    private void InitializeLadder()
    {
    }

    /// <summary>Answers whatever a psion's attention has newly reached, if Null is left to act for herself.</summary>
    private void Climb(Entity<WGPsionComponent> ent, TimeSpan now)
    {
        var psion = ent.Comp;
        while (psion.Rung > 0 && psion.Attention < Rungs[psion.Rung - 1] - RungSlack)
        {
            psion.Rung--;
        }

        if (!_cfg.GetCVar(WGPsionicsCVars.NullAutonomy) || WGPsionicsSystem.Stilled(psion, now))
            return;

        if (psion.BloodPaid >= BloodForSilence)
        {
            psion.BloodPaid = 0;
            psion.Rung = Math.Max(psion.Rung, SilenceRung);
            BeSilent(ent);
            return;
        }

        var reached = psion.Rung;
        while (reached < Rungs.Length && psion.Attention >= Rungs[reached])
        {
            reached++;
        }

        if (reached == psion.Rung)
            return;

        psion.Rung = reached;
        Answer(ent, reached);
    }

    /// <summary>Gives the answer of one rung.</summary>
    public void Answer(Entity<WGPsionComponent> ent, int rung)
    {
        switch (rung)
        {
            case HeadacheRung:
                Headache(ent);
                break;
            case NosebleedRung:
                Nosebleed(ent);
                break;
            case WhisperRung:
                Whisper(ent);
                break;
            case EyesRung:
                Eyes(ent, Loc.GetString($"wg-null-eyes-{_random.Next(1, EyesLines + 1)}"));
                break;
            case SilenceRung:
                BeSilent(ent);
                break;
            case StillingRung:
                if (TryComp<WGPsionComponent>(ent, out var psion))
                    Still((ent, psion), TimeSpan.FromMinutes(_cfg.GetCVar(WGPsionicsCVars.StillingMinutes)));
                break;
        }
    }

    /// <summary>The first warning: pressure behind the eyes.</summary>
    public void Headache(EntityUid uid)
    {
        _popup.PopupEntity(Loc.GetString("wg-null-headache"), uid, uid, PopupType.SmallCaution);
    }

    public void Nosebleed(EntityUid uid)
    {
        _bodies.Nosebleed(uid);
        _popup.PopupEntity(Loc.GetString("wg-null-nosebleed"), uid, uid, PopupType.MediumCaution);
    }

    /// <summary>Her voice, for one player: a line of her own, or the one given.</summary>
    public void Whisper(EntityUid uid, string? line = null)
    {
        line ??= Loc.GetString($"wg-null-whisper-{_random.Next(1, WhisperLines + 1)}");
        _chatHooks.Private(uid, Loc.GetString("wg-null-voice", ("line", _chatHooks.Escape(line))));
        _popup.PopupEntity(line, uid, uid, PopupType.Medium);
        Ring(uid, 0.6f);
    }

    /// <summary>Her eyes, over one player's view, with or without a line beneath.</summary>
    public void Eyes(EntityUid uid, string? line = null, float seconds = EyesSeconds)
    {
        if (!TryComp<ActorComponent>(uid, out var actor))
            return;

        RaiseNetworkEvent(new WGNullVisionEvent(WGNullVisionKind.Eyes, line, seconds), actor.PlayerSession);
        Ring(uid, 1f);
        if (line != null)
            _chatHooks.Private(uid, Loc.GetString("wg-null-voice", ("line", _chatHooks.Escape(line))));
    }

    /// <summary>
    /// The order. Her eyes, the words, and a forced stillness: stunned, voiceless and emptied of Holds for a few
    /// seconds, and a hole in the sound for everyone close enough to see it happen.
    /// </summary>
    public void BeSilent(EntityUid uid)
    {
        var seconds = Math.Max(1f, _cfg.GetCVar(WGPsionicsCVars.SilenceSeconds));
        var time = TimeSpan.FromSeconds(seconds);
        var line = Loc.GetString("wg-null-be-silent");
        if (TryComp<ActorComponent>(uid, out var actor))
            RaiseNetworkEvent(new WGNullVisionEvent(WGNullVisionKind.Silence, line, seconds), actor.PlayerSession);

        _chatHooks.Private(uid, Loc.GetString("wg-null-voice-order", ("line", line)));
        _stun.TryParalyze(uid, time, true);
        _hush.Hush(uid, time + time);
        if (TryComp<WGPsionComponent>(uid, out var psion))
        {
            _psionics.EndStill((uid, psion));
            _psionics.SetHolds((uid, psion), 0, psion.Debt);
        }

        Ring(uid, 1.5f);
        _psionics.Tell(_transform.GetMapCoordinates(uid), SilenceTellRadius, 1f, WGPsionics.FleetBlue, WGPsionicTellKind.Capstone);
        _popup.PopupEntity(Loc.GetString("wg-null-be-silent-others", ("target", uid)), uid, Filter.PvsExcept(uid), true, PopupType.MediumCaution);
        _adminLog.Add(LogType.WGPsionics, LogImpact.Medium, $"Null ordered {ToPrettyString(uid):player} to be silent for {seconds} seconds");
    }

    private const float SilenceTellRadius = 9f;

    /// <summary>Her attention leaves their ears ringing, for this share of what a capstone does.</summary>
    private void Ring(EntityUid uid, float share)
    {
        _strain.Ring(uid, _cfg.GetCVar(WGPsionicsCVars.RingingSeconds) * share);
    }

    /// <summary>The Stilling: shut out of the field for this long, and without a voice for the first part of it.</summary>
    public void Still(Entity<WGPsionComponent> ent, TimeSpan time)
    {
        var psion = ent.Comp;
        var now = _timing.CurTime;
        psion.StilledUntil = now + time;
        psion.Attention = Math.Min(psion.Attention, AttentionAfterStilling);
        psion.Rung = 0;
        while (psion.Rung < Rungs.Length && psion.Attention >= Rungs[psion.Rung])
        {
            psion.Rung++;
        }

        psion.BloodPaid = 0;
        _psionics.EndStill(ent);
        _psionics.SetHolds(ent, 0, 0);
        _hush.Hush(ent, time < StillingHush ? time : StillingHush);
        if (TryComp<ActorComponent>(ent, out var actor))
            RaiseNetworkEvent(new WGNullVisionEvent(WGNullVisionKind.Eyes, Loc.GetString("wg-null-stilling"), EyesSeconds * 1.5f), actor.PlayerSession);

        _chatHooks.Private(ent, Loc.GetString("wg-null-voice", ("line", Loc.GetString("wg-null-stilling"))));
        _popup.PopupEntity(Loc.GetString("wg-null-stilling-popup"), ent, ent, PopupType.LargeCaution);
        _adminLog.Add(LogType.WGPsionics, LogImpact.Medium, $"Null stilled {ToPrettyString(ent):player} for {time.TotalSeconds:0} seconds");
    }

    /// <summary>Lets a stilled psion back in early.</summary>
    public void Release(Entity<WGPsionComponent> ent)
    {
        if (!WGPsionicsSystem.Stilled(ent.Comp, _timing.CurTime))
            return;

        ent.Comp.StilledUntil = TimeSpan.Zero;
        _hush.Lift(ent);
        _psionics.SetHolds(ent, 0, 0);
        _popup.PopupEntity(Loc.GetString("wg-null-release"), ent, ent, PopupType.Medium);
    }

    /// <summary>Sets how closely Null watches a psion. Rungs already passed are not answered again.</summary>
    public void SetAttention(Entity<WGPsionComponent> ent, float attention, bool answer = false)
    {
        var psion = ent.Comp;
        psion.Attention = Math.Max(0f, attention);
        if (answer)
            return;

        psion.Rung = 0;
        while (psion.Rung < Rungs.Length && psion.Attention >= Rungs[psion.Rung])
        {
            psion.Rung++;
        }
    }
}
