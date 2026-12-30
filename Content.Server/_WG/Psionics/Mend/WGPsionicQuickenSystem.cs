using Content.Server._WG.Psionics.Hooks;
using Content.Server._WG.Wolfmed.Body;
using Content.Server._WG.Wolfmed.Life;
using Content.Server._WG.Wolfmed.Medical;
using Content.Server.Body.Components;
using Content.Server.Body.Systems;
using Content.Shared._Onyx.Body.Systems;
using Content.Shared._Onyx.Wounds;
using Content.Shared._WG.MeridianTraits.Hemophage;
using Content.Shared._WG.Wolfmed.CCVar;
using Content.Shared._WG.Wolfmed.Wounds;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Examine;
using Content.Shared.FixedPoint;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Popups;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._WG.Psionics.Mend;

/// <summary>
/// Quicken: a body does for a while what it would have done by itself, several times as fast. It makes blood, clears
/// poison, mends its organs and closes its wounds a little, and it gets hungry and thirsty doing it. Nothing starts that a
/// body couldn't do alone.
/// </summary>
public sealed partial class WGPsionicQuickenSystem : EntitySystem
{
    [Dependency] private BloodstreamSystem _blood = default!;
    [Dependency] private HungerSystem _hunger = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private OrganHealthSystem _organs = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private ThirstSystem _thirst = default!;
    [Dependency] private WGPsionicBodyHooks _bodies = default!;
    [Dependency] private WolfmedConcussionSystem _concussion = default!;
    [Dependency] private WolfmedLifeSystem _life = default!;
    [Dependency] private WolfmedOrganRecoverySystem _recovery = default!;
    [Dependency] private WolfmedReagentWoundMendSystem _mend = default!;
    [Dependency] private WolfmedToxinSystem _toxins = default!;

    private const float StepSeconds = 2f;
    private static readonly TimeSpan Step = TimeSpan.FromSeconds(StepSeconds);

    /// <summary>What a body can close by itself, given time: cuts, bruises and burns.</summary>
    private static readonly string[] Small = { "Blunt", "Slash", "Piercing", "Heat", "Cold", "Shock", "Caustic" };

    private static readonly HashSet<TreatmentCapability> Flesh = new() { TreatmentCapability.Biological };

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WGPsionicQuickenedComponent, ExaminedEvent>(OnExamined);
    }

    /// <summary>Hurries a living body along, starting its time again if it is hurried already. False if it is dead.</summary>
    public bool Quicken(EntityUid target, TimeSpan time, float extra, float closes, float appetite)
    {
        if (_bodies.IsDead(target))
            return false;

        var quickened = EnsureComp<WGPsionicQuickenedComponent>(target);
        quickened.Until = _timing.CurTime + time;
        quickened.Next = _timing.CurTime + Step;
        quickened.Extra = extra;
        quickened.Closes = closes;
        quickened.Appetite = appetite;
        _popup.PopupEntity(Loc.GetString("wg-psionics-quicken-felt"), target, target, PopupType.Medium);
        return true;
    }

    private void OnExamined(Entity<WGPsionicQuickenedComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("wg-psionics-quicken-examine", ("who", ent.Owner)));
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<WGPsionicQuickenedComponent>();
        while (query.MoveNext(out var uid, out var quickened))
        {
            if (now < quickened.Next)
                continue;

            quickened.Next += Step;
            var dead = _bodies.IsDead(uid);
            if (now < quickened.Until && !dead && Pay(uid, quickened.Appetite * StepSeconds))
            {
                Hurry((uid, quickened));
                continue;
            }

            RemCompDeferred<WGPsionicQuickenedComponent>(uid);
            if (!dead)
                _popup.PopupEntity(Loc.GetString("wg-psionics-quicken-gone"), uid, uid);
        }
    }

    /// <summary>Takes a step's food and water. A starving or parched body has none to give, and that ends it.</summary>
    private bool Pay(EntityUid uid, float amount)
    {
        if (TryComp<HungerComponent>(uid, out var hunger))
        {
            if (_hunger.IsHungerBelowState(uid, HungerThreshold.Peckish, comp: hunger))
                return false;

            _hunger.ModifyHunger(uid, -amount, hunger);
        }

        if (!TryComp<ThirstComponent>(uid, out var thirst))
            return true;

        if (thirst.CurrentThirstThreshold <= ThirstThreshold.Parched)
            return false;

        _thirst.ModifyThirst(uid, thirst, -amount);
        return true;
    }

    /// <summary>One step more of everything a body does for itself.</summary>
    private void Hurry(Entity<WGPsionicQuickenedComponent> ent)
    {
        var seconds = ent.Comp.Extra * StepSeconds;

        // A hemophage makes no blood, however fast.
        if (TryComp<BloodstreamComponent>(ent, out var blood) && !HasComp<WGHemophageComponent>(ent))
        {
            var made = blood.BloodRefreshAmount * _life.BloodRegenFactor(ent) * (seconds / (float) blood.UpdateInterval.TotalSeconds);
            _blood.TryModifyBloodLevel(ent, made, blood);
        }

        _toxins.Clear(ent, seconds);

        // Organs come back faster lying down, here as anywhere.
        var rate = _cfg.GetCVar(WolfmedCVars.OrganRecoveryRate) * seconds;
        if (_concussion.IsResting(ent))
            rate *= MathF.Max(1f, _cfg.GetCVar(WolfmedCVars.OrganRecoveryRestMultiplier));

        if (rate > 0f)
        {
            foreach (var organ in _recovery.GetMendable(ent, Math.Clamp(_cfg.GetCVar(WolfmedCVars.OrganRecoveryAbove), 0f, 1f)))
            {
                _organs.ChangeHealth(organ, FixedPoint2.New(rate));
            }
        }

        _mend.Mend(ent, Small, FixedPoint2.New(ent.Comp.Closes * StepSeconds), Flesh);
    }
}
