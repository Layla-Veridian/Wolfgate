using Content.Shared.Popups;
using Content.Shared.Speech;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Server._WG.Psionics.Hush;

/// <summary>Takes voices away for a time. Used by Hush, by Null when she orders silence, and by an Angler's touch.</summary>
public sealed partial class WGPsionicHushSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    /// <summary>Those nearby are told that no sound comes out at most this often.</summary>
    private static readonly TimeSpan ShownEvery = TimeSpan.FromSeconds(3);

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WGPsionicHushedComponent, SpeakAttemptEvent>(OnSpeakAttempt);
    }

    /// <summary>Takes someone's voice for this long, or for the longer of this and what is left of an earlier hush.</summary>
    public void Hush(EntityUid uid, TimeSpan time, EntityUid? source = null)
    {
        if (time <= TimeSpan.Zero)
            return;

        var hushed = EnsureComp<WGPsionicHushedComponent>(uid);
        var until = _timing.CurTime + time;
        if (until > hushed.Until)
            hushed.Until = until;

        hushed.Source = source ?? hushed.Source;
    }

    /// <summary>Gives a voice back at once.</summary>
    public void Lift(EntityUid uid)
    {
        RemComp<WGPsionicHushedComponent>(uid);
    }

    public bool IsHushed(EntityUid uid)
    {
        return HasComp<WGPsionicHushedComponent>(uid);
    }

    private void OnSpeakAttempt(Entity<WGPsionicHushedComponent> ent, ref SpeakAttemptEvent args)
    {
        args.Cancel();
        var now = _timing.CurTime;
        if (now < ent.Comp.NextShown)
            return;

        ent.Comp.NextShown = now + ShownEvery;
        _popup.PopupEntity(Loc.GetString("wg-psionics-hushed-self"), ent, ent, PopupType.SmallCaution);
        _popup.PopupEntity(Loc.GetString("wg-psionics-hushed-others"), ent, Filter.PvsExcept(ent), true, PopupType.Small);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<WGPsionicHushedComponent>();
        while (query.MoveNext(out var uid, out var hushed))
        {
            if (now < hushed.Until)
                continue;

            RemCompDeferred<WGPsionicHushedComponent>(uid);
            _popup.PopupEntity(Loc.GetString("wg-psionics-hushed-end"), uid, uid, PopupType.Small);
        }
    }
}
