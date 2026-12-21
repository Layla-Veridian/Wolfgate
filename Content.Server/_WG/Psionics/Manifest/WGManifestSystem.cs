using Content.Server._WG.Psionics.Focus;
using Content.Server._WG.Psionics.Hooks;
using Content.Shared._WG.Gags;
using Content.Shared._WG.Psionics;
using Content.Shared.Hands;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Verbs;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;

namespace Content.Server._WG.Psionics.Manifest;

/// <summary>One cast, one continuous focus and one occupied hand. Reshaping never resets the timer.</summary>
public sealed partial class WGManifestSystem : EntitySystem
{
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private WGPsionicFocusSystem _focus = default!;
    [Dependency] private WGPsionicBodyHooks _bodies = default!;
    [Dependency] private SharedWGGagsSystem _dye = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IConfigurationManager _cfg = default!;

    private static readonly ProtoId<WGPsionicPowerPrototype> Power = "WGPsionicManifest";
    private static readonly ProtoId<WGPsionicDisciplinePrototype> Kinesis = "WGPsionicKinesis";

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WGManifestFormComponent, GotUnequippedHandEvent>(OnLeaveHand);
        SubscribeLocalEvent<WGManifestFormComponent, GetVerbsEvent<Verb>>(OnGetVerbs);
        SubscribeLocalEvent<WGPsionicFocusEndedEvent>(OnEnd);
    }

    public bool Begin(WGPsionicCastArgs args, WGPsionicManifest effect)
    {
        if (effect.Tools.Count == 0 || _focus.IsFocused(args.User, Power) ||
            !_hands.TryGetActiveHand(args.User, out var hand) || hand.HeldEntity != null)
        {
            args.Refusal = Loc.GetString("wg-manifest-free-hand");
            return false;
        }

        if (Make(args.User, args.Psion, effect.Tools[0]) is not { } item)
            return false;

        _focus.Begin(args.User, Power, item, args.Seconds(effect.Seconds), needsSight: false);
        return true;
    }

    private EntityUid? Make(EntityUid user, WGPsionComponent psion, EntProtoId form)
    {
        var item = Spawn(form, Transform(user).Coordinates);
        if (!TryComp<WGManifestFormComponent>(item, out var shape))
        {
            QueueDel(item);
            return null;
        }

        shape.OwnerPsion = user;
        _dye.SetColors(item, new List<Color> { psion.Colour });
        if (_hands.TryPickup(user, item, animate: false) && _hands.GetActiveItem(user) == item)
            return item;

        QueueDel(item);
        return null;
    }

    private IEnumerable<EntProtoId> Choices(WGPsionComponent psion)
    {
        if (!_proto.TryIndex(Power, out var power) ||
            power.Effects.Count == 0 || power.Effects[0] is not WGPsionicManifest effect)
            yield break;

        var depth = psion.Primary == Kinesis ? psion.PrimaryDepth :
            psion.Secondary == Kinesis ? psion.SecondaryDepth : 0;
        if (depth < 1)
            yield break;

        foreach (var id in effect.Tools)
            yield return id;
        if (depth >= 2)
        {
            foreach (var id in effect.DepthTwo)
                yield return id;
        }
        if (depth >= 3)
        {
            foreach (var id in effect.DepthThree)
                yield return id;
        }
    }

    private bool Current(EntityUid item, WGManifestFormComponent shape, EntityUid user)
    {
        return !shape.Reshaping && shape.OwnerPsion == user &&
               _cfg.GetCVar(WGPsionicsCVars.Enabled) && !_bodies.CannotAct(user) &&
               TryComp<WGPsionComponent>(user, out var psion) && !psion.Chrome && psion.Powers.Contains(Power) &&
               TryComp<WGPsionicFocusComponent>(user, out var focus) && focus.Power == Power &&
               focus.Target == item && _hands.GetActiveItem(user) == item;
    }

    private void OnGetVerbs(EntityUid uid, WGManifestFormComponent shape, GetVerbsEvent<Verb> args)
    {
        var user = args.User;
        if (!args.CanAccess || !args.CanInteract || args.Hands == null || !Current(uid, shape, user))
            return;

        foreach (var id in Choices(Comp<WGPsionComponent>(user)))
        {
            if (!_proto.TryIndex(id, out var proto) || MetaData(uid).EntityPrototype == proto)
                continue;

            args.Verbs.Add(new Verb
            {
                Text = Loc.GetString("wg-manifest-shape", ("form", proto.Name)),
                Act = () => Reshape(user, uid, id),
            });
        }
    }

    /// <summary>Validate the owner, form and active hand again when executing the verb.</summary>
    public bool Reshape(EntityUid user, EntityUid old, EntProtoId next)
    {
        if (!TryComp<WGManifestFormComponent>(old, out var shape) || !Current(old, shape, user) ||
            !_proto.TryIndex(next, out var candidate) || MetaData(old).EntityPrototype == candidate ||
            !candidate.TryComp<WGManifestFormComponent>(out _, Factory))
            return false;

        var psion = Comp<WGPsionComponent>(user);
        var allowed = false;
        foreach (var id in Choices(psion))
        {
            if (id == next)
                allowed = true;
        }
        if (!allowed || !_hands.CanDrop(user, old))
            return false;

        // Retire the old projection before spawning its replacement. No ground item, salvage or second cast.
        var focus = Comp<WGPsionicFocusComponent>(user);
        shape.Reshaping = true;
        Del(old);
        if (Make(user, psion, next) is not { } formed)
        {
            if (focus.Target == old && _focus.IsFocused(user, Power))
                _focus.End(user);
            return false;
        }
        if (!_focus.IsFocused(user, Power) || focus.Target != old ||
            !ReferenceEquals(focus, Comp<WGPsionicFocusComponent>(user)))
        {
            QueueDel(formed);
            return false;
        }

        focus.Target = formed;
        return true;
    }

    private void OnLeaveHand(EntityUid uid, WGManifestFormComponent shape, GotUnequippedHandEvent args)
    {
        if (shape.Reshaping)
            return;

        if (shape.OwnerPsion is { } user && TryComp<WGPsionicFocusComponent>(user, out var focus) &&
            focus.Power == Power && focus.Target == uid)
            _focus.End(user);
        else if (!TerminatingOrDeleted(uid))
            QueueDel(uid);
    }

    private void OnEnd(ref WGPsionicFocusEndedEvent args)
    {
        if (args.Power == Power && args.Target is { } item && !TerminatingOrDeleted(item) &&
            TryComp<WGManifestFormComponent>(item, out var shape) && shape.OwnerPsion == args.Psion)
        {
            shape.OwnerPsion = null;
            QueueDel(item);
        }
    }
}
