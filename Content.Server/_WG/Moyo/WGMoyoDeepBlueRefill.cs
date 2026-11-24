using Content.Shared.EntityEffects;
using Robust.Shared.Prototypes;

namespace Content.Server._WG.Moyo;

/// <summary>Deep-blue a Moyo's chem stream metabolises goes to its blood: a unit taken in is a unit of deep-blue back.</summary>
public sealed partial class WGMoyoDeepBlueRefill : EntityEffect
{
    public override void Effect(EntityEffectBaseArgs args)
    {
        if (args is EntityEffectReagentArgs reagent)
            args.EntityManager.System<WGMoyoDeepBlueSystem>().Refill(args.TargetEntity, reagent.Quantity.Float());
    }

    protected override string? ReagentEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys) =>
        Loc.GetString("reagent-effect-guidebook-wg-moyo-deep-blue-refill", ("chance", Probability));
}
