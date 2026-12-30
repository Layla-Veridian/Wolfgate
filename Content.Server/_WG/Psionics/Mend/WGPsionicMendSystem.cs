using System.Linq;
using Content.Server._WG.Psionics.Hooks;
using Content.Server._WG.Wolfmed.Medical;
using Content.Server._WG.Wolfmed.Wounds;
using Content.Shared._Onyx.Wounds;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._WG.Wolfmed.Examine;
using Content.Shared._WG.Wolfmed.Wounds;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Popups;
using Robust.Shared.Prototypes;

namespace Content.Server._WG.Psionics.Mend;

/// <summary>
/// Mend's two touches. Ease moves pain further away for a while, and Knit closes one wound a doctor has already dressed, at
/// the price of feeling some of it.
/// </summary>
public sealed partial class WGPsionicMendSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private PainSystem _pain = default!;
    [Dependency] private SharedBodySystem _body = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private WGPsionicBodyHooks _bodies = default!;
    [Dependency] private WolfmedInfectionSystem _infection = default!;
    [Dependency] private WolfmedReagentWoundMendSystem _mend = default!;
    [Dependency] private WolfmedVisualInspectionSystem _look = default!;
    [Dependency] private WoundFractureSystem _fractures = default!;
    [Dependency] private WoundSystem _wounds = default!;

    /// <summary>What Ease goes by among everything else that dulls a body's pain.</summary>
    private const string EaseId = "WGPsionicEase";

    /// <summary>How much of a wound its psion feels, and the most of it they can.</summary>
    private const float Shared = 0.5f;
    private const float SharedMost = 30f;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WoundableComponent, WGPartTendedEvent>(OnPartTended);
        SubscribeLocalEvent<WGPsionicTendedComponent, WoundChangedEvent>(OnTendedChanged);
    }

    /// <summary>A bruise pack or ointment leaves no bandage behind to see, so what it was put on is marked.</summary>
    private void OnPartTended(Entity<WoundableComponent> part, ref WGPartTendedEvent args)
    {
        foreach (var wound in _wounds.GetWounds(part.AsNullable()))
        {
            if (!_proto.TryIndex(wound.Comp.Prototype, out var prototype))
                continue;

            foreach (var type in prototype.DamageTypes.Keys)
            {
                if (args.Treated.DamageDict.GetValueOrDefault(type.Id) < FixedPoint2.Zero)
                    EnsureComp<WGPsionicTendedComponent>(wound);
            }
        }
    }

    /// <summary>Hurt there again, it has to be seen to again. An infection creeping is no new hurt.</summary>
    private void OnTendedChanged(Entity<WGPsionicTendedComponent> wound, ref WoundChangedEvent args)
    {
        if (args.Severity > args.OldSeverity && !_infection.ApplyingCreep)
            RemComp<WGPsionicTendedComponent>(wound);
    }

    /// <summary>Whether a psion is aiming at this part. Aiming at the torso, where everybody's aim starts, is no choice.</summary>
    public bool IsAimedAt(EntityUid psion, BodyPartComponent part)
    {
        if (CompOrNull<TargetingComponent>(psion)?.Target is not { } aim)
            return false;

        var (type, side) = _body.ConvertTargetBodyPart(aim);
        return type != BodyPartType.Torso && part.PartType == type && part.Symmetry == side;
    }

    /// <summary>
    /// Dulls somebody's pain, fading over the time given. Used again it is topped up, never doubled. False, with why, if
    /// nothing hurts.
    /// </summary>
    public bool Ease(EntityUid target, float amount, TimeSpan time, float recovery, out string? refusal)
    {
        refusal = null;
        if (_bodies.IsDead(target) || !TryComp<PainComponent>(target, out var pain) || _pain.GetPain((target, pain)) <= FixedPoint2.Zero)
        {
            refusal = Loc.GetString("wg-psionics-ease-nothing");
            return false;
        }

        pain.SuppressionModifiers.Remove(EaseId);
        if (!_pain.SuppressPain((target, pain), EaseId, amount, time, recovery))
            return false;

        _popup.PopupEntity(Loc.GetString("wg-psionics-ease-felt"), target, target, PopupType.Medium);
        return true;
    }

    /// <summary>
    /// Closes one wound that has been dressed, or knits a bone that has been set: on the part the psion is aiming at, or
    /// else the worst there is. The psion feels some of it. False, with why, if there is nothing ready.
    /// </summary>
    public bool Knit(EntityUid psion, EntityUid target, out string? refusal)
    {
        refusal = null;
        Entity<BodyPartComponent>? bare = null;
        if (_bodies.IsDead(target) || Pick(psion, target, out bare) is not { } wound)
        {
            refusal = bare is { } waiting
                ? Loc.GetString("wg-psionics-knit-undressed", ("part", _look.PartName(waiting, waiting.Comp)))
                : Loc.GetString("wg-psionics-knit-nothing");
            return false;
        }

        var part = wound.Comp.HoldingPart;
        var severity = wound.Comp.Severity.Float();
        var done = HasComp<WoundFractureComponent>(wound) ? _fractures.TryMend(wound.AsNullable()) : _mend.Close(target, wound);
        if (!done || !TryComp<BodyPartComponent>(part, out var comp))
            return done;

        var name = _look.PartName(part, comp);
        _popup.PopupEntity(Loc.GetString("wg-psionics-knit-closed", ("part", name)), target, target, PopupType.Medium);
        if (psion != target)
            Feel(psion, comp, severity, name);
        return true;
    }

    /// <summary>The same place on the psion's own body hurts, with nothing there to show for it.</summary>
    private void Feel(EntityUid psion, BodyPartComponent like, float severity, string name)
    {
        var hurt = FixedPoint2.New(MathF.Min(severity * Shared, SharedMost));
        var own = _body.GetBodyChildrenOfType(psion, like.PartType, symmetry: like.Symmetry).Select(part => part.Id).FirstOrDefault();
        if (own.Valid && _pain.ChangePain(own, hurt))
            _popup.PopupEntity(Loc.GetString("wg-psionics-knit-shared", ("part", name)), psion, psion, PopupType.MediumCaution);
    }

    /// <summary>The wound to close. <paramref name="bare"/> has one it could close, once that is dressed: the part aimed at, if it can be.</summary>
    private Entity<WoundComponent>? Pick(EntityUid psion, EntityUid target, out Entity<BodyPartComponent>? bare)
    {
        bare = null;
        Entity<WoundComponent>? best = null;
        var bestAimed = false;
        foreach (var (part, comp) in _body.GetBodyChildren(target))
        {
            var aimed = IsAimedAt(psion, comp);
            foreach (var wound in _wounds.GetWounds(part))
            {
                if (!CanClose(wound, out var ready))
                    continue;

                if (!ready && (bare == null || aimed))
                    bare = (part, comp);

                if (!ready || best is { } found && (bestAimed && !aimed || bestAimed == aimed && wound.Comp.Severity <= found.Comp.Severity))
                    continue;

                best = wound;
                bestAimed = aimed;
            }
        }

        return best;
    }

    /// <summary>
    /// Whether a wound is one flesh can close by itself. A lodged round, dead tissue, a cut tendon or a stump is a
    /// surgeon's. <paramref name="ready"/> once somebody has dressed it, or set the bone.
    /// </summary>
    private bool CanClose(Entity<WoundComponent> wound, out bool ready)
    {
        ready = false;
        if (wound.Comp.State is not (WoundState.Open or WoundState.Stabilized) || wound.Comp.Severity <= FixedPoint2.Zero)
            return false;

        if (TryComp<WoundFractureComponent>(wound, out var fracture))
        {
            ready = fracture.Treatment == FractureTreatment.Reduced;
            return fracture.Grade != FractureGrade.None && fracture.Treatment != FractureTreatment.Mended;
        }

        if (!_proto.TryIndex(wound.Comp.Prototype, out var prototype) || prototype.HealingMultiplier <= 0f || prototype.DamageTypes.Count == 0)
            return false;

        var attempt = new WoundTreatmentAttemptEvent(wound.Comp.HoldingPart, wound.Owner, wound.Comp.Severity);
        RaiseLocalEvent(wound.Comp.HoldingPart, ref attempt);
        RaiseLocalEvent(wound.Owner, ref attempt);
        ready = wound.Comp.State == WoundState.Stabilized || HasComp<WGPsionicTendedComponent>(wound) || HasComp<WolfmedDressedComponent>(wound)
            || TryComp<WoundBleedingComponent>(wound, out var bleeding) && bleeding.Treatment != BleedingTreatment.None;
        return !attempt.Cancelled;
    }
}
