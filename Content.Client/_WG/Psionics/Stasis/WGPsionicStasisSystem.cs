using System.Numerics;
using Content.Shared._RMC14.Weapons.Ranged.Prediction;
using Content.Shared._WG.Psionics.Stasis;
using Content.Shared.CCVar;
using Content.Shared.Projectiles;
using Robust.Client.Graphics;
using Robust.Shared.Configuration;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;

namespace Content.Client._WG.Psionics.Stasis;

/// <summary>Stasis on the client: halts a predicted round at a field and draws the fields.</summary>
public sealed partial class WGPsionicStasisSystem : SharedWGPsionicStasisSystem
{
    [Dependency] private IOverlayManager _overlays = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private SharedPhysicsSystem _physics = default!;

    private WGPsionicStasisOverlay _world = default!;
    private WGPsionicHeldOverlay _held = default!;

    public override void Initialize()
    {
        base.Initialize();
        _world = new WGPsionicStasisOverlay();
        _held = new WGPsionicHeldOverlay();
        _overlays.AddOverlay(_world);
        _overlays.AddOverlay(_held);
        Subs.CVar(_cfg, CCVars.ReducedMotion, reduced =>
        {
            _world.Still = reduced;
            _held.Still = reduced;
        }, true);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlays.RemoveOverlay(_world);
        _overlays.RemoveOverlay(_held);
    }

    protected override void ShotArrived(WGPsionicStasisField field, EntityUid round, ProjectileComponent projectile)
    {
        // The server catches the real round; the shooter's own copy stops here until the server lets it go.
        if (HasComp<PredictedProjectileClientComponent>(round) && TryComp<PhysicsComponent>(round, out var body))
            _physics.SetLinearVelocity(round, Vector2.Zero, body: body);
    }
}
