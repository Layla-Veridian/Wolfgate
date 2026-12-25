using Content.Shared._WG.Psionics.Undertow;
using Content.Shared.Gravity;
using Content.Shared.Movement.Systems;
using Robust.Shared.Physics.Events;

namespace Content.Shared._WG.Psionics.Progression;

/// <summary>What a shrine is to a body, predicted on both sides: solid, with water to stand on, for those looking into the Undertow only.</summary>
public sealed partial class WGPsionicShrineWaterSystem : EntitySystem
{
    [Dependency] private SharedGravitySystem _gravity = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WGPsionicShrineComponent, PreventCollideEvent>(OnCollide);
        SubscribeLocalEvent<WGPsionicAfloatComponent, IsWeightlessEvent>(OnWeightless, before: new[] { typeof(SharedJetpackSystem) });
        SubscribeLocalEvent<WGPsionicAfloatComponent, ComponentStartup>(OnStartup);
    }

    /// <summary>Ships, shots and everyone else go straight through.</summary>
    private void OnCollide(Entity<WGPsionicShrineComponent> ent, ref PreventCollideEvent args)
    {
        if (!HasComp<WGPsionicLookingComponent>(args.OtherEntity))
            args.Cancelled = true;
    }

    private void OnStartup(Entity<WGPsionicAfloatComponent> ent, ref ComponentStartup args)
    {
        _gravity.RefreshWeightless(ent.Owner);
    }

    private void OnWeightless(Entity<WGPsionicAfloatComponent> ent, ref IsWeightlessEvent args)
    {
        if (ent.Comp.LifeStage > ComponentLifeStage.Running)
            return;

        args.IsWeightless = false;
        args.Handled = true;
    }
}
