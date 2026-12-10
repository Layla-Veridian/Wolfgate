using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Kinesis;
using Content.Shared._WG.Modsuits.Modules;
using Robust.Shared.Map;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;

namespace Content.Server._WG.Psionics.Kinesis;

public sealed partial class WGPsionicKinesisSystem
{
    /// <summary>A gripped object this much past the reach is let go.</summary>
    public const float GripSlack = 1.5f;

    private void InitializeGrip()
    {
        SubscribeLocalEvent<WGPsionicGripperComponent, WGPsionicEntityWorldActionEvent>(OnGripAgain,
            before: new[] { typeof(WGPsionicsSystem) });
        SubscribeNetworkEvent<WGPsionicGripCursorEvent>(OnCursor);
        SubscribeNetworkEvent<WGPsionicGripReleaseEvent>(OnRelease);
    }

    /// <summary>Grip used again while holding something lets it go, for nothing.</summary>
    private void OnGripAgain(Entity<WGPsionicGripperComponent> ent, ref WGPsionicEntityWorldActionEvent args)
    {
        if (args.Handled || args.Power != GripPower)
            return;

        ReleaseGrip(ent, true);
        args.Handled = true;
    }

    private void OnCursor(WGPsionicGripCursorEvent msg, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is not { } user
            || !TryComp<WGPsionicGripperComponent>(user, out var gripper))
            return;

        var cursor = _transform.ToMapCoordinates(GetCoordinates(msg.Cursor), logError: false);
        if (cursor.MapId == MapId.Nullspace || !float.IsFinite(cursor.Position.X) || !float.IsFinite(cursor.Position.Y))
            return;

        gripper.Cursor = cursor;
    }

    private void OnRelease(WGPsionicGripReleaseEvent msg, EntitySessionEventArgs args)
    {
        if (args.SenderSession.AttachedEntity is { } user)
            ReleaseGrip(user, true);
    }

    /// <summary>Why this psion can't grip this, as a Fluent key, or null if they can.</summary>
    public string? CannotGrip(EntityUid user, EntityUid target, int depth, WGPsionicGrip grip)
    {
        if (target == user
            || TerminatingOrDeleted(target)
            || _container.IsEntityInContainer(target)
            || HasComp<WGPsionicGrippedComponent>(target)
            || HasComp<ModKinesisHeldComponent>(target)
            || !TryComp<PhysicsComponent>(target, out var body))
            return "wg-psionics-kinesis-grip-nothing";

        if (Transform(target).Anchored || body.BodyType == BodyType.Static)
            return "wg-psionics-kinesis-grip-anchored";

        var person = HasComp<Content.Shared.Mobs.Components.MobStateComponent>(target);
        if (person && (!_bodies.IsIncapacitated(target) && !_bodies.IsDead(target) || depth < grip.BodyDepth))
            return "wg-psionics-kinesis-grip-person";

        if (!person && body.BodyType != BodyType.Dynamic)
            return "wg-psionics-kinesis-grip-nothing";

        var limit = grip.MaxMass.Count == 0 ? 0f : grip.MaxMass[Math.Clamp(depth - 1, 0, grip.MaxMass.Count - 1)];
        if (body.Mass > limit)
            return "wg-psionics-kinesis-grip-heavy";

        return null;
    }

    /// <summary>Grip: takes hold of a loose object and keeps it at the psion's cursor while the focus lasts.</summary>
    public bool Grip(WGPsionicCastArgs args, WGPsionicGrip grip)
    {
        var user = args.User;
        if (args.Target is not { } target)
            return Refuse(args, "wg-psionics-kinesis-grip-nothing");

        if (CannotGrip(user, target, args.Psion.PrimaryDepth, grip) is { } why)
            return Refuse(args, why, ("target", target));

        StopBeingPulled(target);
        _focus.Begin(user, args.Power.ID, target, TimeSpan.FromMinutes(30), true, grip.Range + GripSlack, drain: grip.Drain);

        var gripper = EnsureComp<WGPsionicGripperComponent>(user);
        gripper.Held = target;
        gripper.Cursor = _transform.GetMapCoordinates(target);
        gripper.Range = grip.Range;
        gripper.MaxSpeed = grip.MaxSpeed;
        gripper.ThrowThreshold = grip.ThrowThreshold;
        Dirty(user, gripper);

        var gripped = EnsureComp<WGPsionicGrippedComponent>(target);
        gripped.Psion = user;
        gripped.Colour = args.Colour;
        Dirty(target, gripped);

        if (TryComp<PhysicsComponent>(target, out var body))
            _physics.SetBodyStatus(target, body, BodyStatus.InAir);

        SetGripToggle(args.Psion, true);
        return true;
    }

    /// <summary>What this psion grips, if anything.</summary>
    public EntityUid? Gripping(EntityUid psion)
    {
        return TryComp<WGPsionicGripperComponent>(psion, out var gripper) ? gripper.Held : null;
    }

    /// <summary>Lets go of whatever the psion grips. Flung, through the game's throw, if it was moving fast.</summary>
    public void ReleaseGrip(EntityUid psion, bool fling)
    {
        if (!TryComp<WGPsionicGripperComponent>(psion, out var gripper))
            return;

        var held = gripper.Held;
        var threshold = gripper.ThrowThreshold;
        RemComp<WGPsionicGripperComponent>(psion);
        if (TryComp<WGPsionComponent>(psion, out var psionComp))
            SetGripToggle(psionComp, false);

        if (_focus.IsFocused(psion, GripPower))
            _focus.End(psion);

        if (held is not { } item || TerminatingOrDeleted(item))
            return;

        RemComp<WGPsionicGrippedComponent>(item);
        if (!TryComp<PhysicsComponent>(item, out var body))
            return;

        var velocity = body.LinearVelocity;
        var speed = velocity.Length();
        if (fling && speed >= threshold)
        {
            _throwing.TryThrow(item, velocity * 0.6f, speed, psion, pushbackRatio: 0f, recoil: false);
            return;
        }

        _physics.SetBodyStatus(item, body, BodyStatus.OnGround);
    }

    private void SetGripToggle(WGPsionComponent psion, bool on)
    {
        if (psion.Actions.TryGetValue(GripPower, out var action))
            _actions.SetToggled(action, on);
    }
}
