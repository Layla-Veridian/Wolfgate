using Content.Server._WG.Wolfmed.Life;
using Content.Shared._Shitmed.Cybernetics;
using Content.Shared._WG.Moyo;
using Content.Shared._WG.Wolfmed.Compat;
using Content.Shared.Body.Components;
using Content.Shared.Body.Organ;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Damage;
using Content.Shared.FixedPoint;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Robust.Shared.Timing;

namespace Content.Server._WG.Moyo;

/// <summary>
/// Tissue rejection. Moyo tissue is grown in deep-blue and poisons a body that has none, and a Moyo's deep-blue does
/// the same to flesh from any other species. Every foreign piece adds its systemic Poison each second for as long as
/// it stays, so a human given a macrochondria for its immunities is down inside a minute and out not long after, and
/// a Moyo with a human arm sewn on fares no better. Cybernetics are no one's flesh and are left alone.
/// </summary>
public sealed partial class WGMoyoRejectionSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedBodySystem _body = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private WolfmedDamageableSystem _damageable = default!;

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    /// <summary>The species whose flesh is at home in deep-blue.</summary>
    private const string MoyoSpecies = "WGMoyo";

    private readonly Dictionary<EntityUid, float> _loads = new();
    private TimeSpan _next;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_timing.CurTime < _next)
            return;

        _next = _timing.CurTime + Interval;
        var seconds = (float) Interval.TotalSeconds;

        _loads.Clear();
        // Moyo tissue in a body that has no deep-blue of its own.
        var tissue = EntityQueryEnumerator<WGMoyoTissueComponent>();
        while (tissue.MoveNext(out var piece, out var moyo))
        {
            if (HostOf(piece) is { } host && !HasComp<WGMoyoDeepBlueComponent>(host))
                _loads[host] = _loads.GetValueOrDefault(host) + moyo.PoisonPerSecond;
        }

        // Another species' flesh in a Moyo: a rate per piece from the Moyo's own tissue.
        var bodies = EntityQueryEnumerator<WGMoyoDeepBlueComponent, BodyComponent>();
        while (bodies.MoveNext(out var body, out _, out var bodyComp))
        {
            foreach (var (part, partComp) in _body.GetBodyChildren(body, bodyComp))
            {
                if (IsForeignFlesh(part, partComp))
                    _loads[body] = _loads.GetValueOrDefault(body) + ForeignRate(part, 1f);
            }

            foreach (var (organ, _) in _body.GetBodyOrgans(body, bodyComp))
            {
                if (IsForeignFlesh(organ, null))
                    _loads[body] = _loads.GetValueOrDefault(body) + ForeignRate(organ, 2f);
            }
        }

        // Bodies that stopped rejecting since the last second.
        var rejecting = EntityQueryEnumerator<WGMoyoRejectionComponent>();
        while (rejecting.MoveNext(out var body, out _))
        {
            if (!_loads.ContainsKey(body))
                End(body);
        }

        foreach (var (body, rate) in _loads)
        {
            if (TerminatingOrDeleted(body))
                continue;

            if (!TryComp(body, out WGMoyoRejectionComponent? rejection))
            {
                rejection = AddComp<WGMoyoRejectionComponent>(body);
                _popup.PopupEntity(Loc.GetString("wg-moyo-rejection-start"), body, body, PopupType.MediumCaution);
            }

            rejection.PoisonPerSecond = rate;
            if (_mobState.IsDead(body))
                continue;

            _damageable.ChangeDamage(body,
                new DamageSpecifier { DamageDict = { [WolfmedToxinSystem.Poison] = FixedPoint2.New(rate * seconds) } },
                ignoreResistances: true,
                interruptsDoAfters: false);
        }
    }

    private void End(EntityUid body)
    {
        RemComp<WGMoyoRejectionComponent>(body);
        if (!TerminatingOrDeleted(body))
            _popup.PopupEntity(Loc.GetString("wg-moyo-rejection-end"), body, body);
    }

    /// <summary>The body a part or organ sits in, if any.</summary>
    private EntityUid? HostOf(EntityUid piece) =>
        CompOrNull<OrganComponent>(piece)?.Body ?? CompOrNull<BodyPartComponent>(piece)?.Body;

    /// <summary>
    /// Flesh that is not Moyo flesh: a part whose species is another's, or an organ with no Moyo tissue on it, and
    /// neither a cybernetic.
    /// </summary>
    private bool IsForeignFlesh(EntityUid piece, BodyPartComponent? part)
    {
        if (HasComp<WGMoyoTissueComponent>(piece) || HasComp<CyberneticsComponent>(piece))
            return false;

        // A part says which species it came from; one that says nothing is taken for a prosthetic or a stand-in.
        return part == null || !string.IsNullOrEmpty(part.Species) && part.Species != MoyoSpecies;
    }

    /// <summary>A foreign piece costs what the Moyo piece in its place would have cost a human: the default rate for its kind.</summary>
    private static float ForeignRate(EntityUid piece, float rate) => rate;
}
