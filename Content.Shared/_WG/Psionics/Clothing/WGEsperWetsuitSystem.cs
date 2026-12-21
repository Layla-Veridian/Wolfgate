using Content.Shared.Foldable;
using Content.Shared.Inventory;
using Content.Shared.Verbs;

namespace Content.Shared._WG.Psionics.Clothing;

/// <summary>Match the rolled-sleeve rule on worn suits. Anyone with normal access can prepare a loose suit.</summary>
public sealed partial class WGEsperWetsuitSystem : EntitySystem
{
    [Dependency] private InventorySystem _inventory = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WGEsperWetsuitComponent, GetVerbsEvent<AlternativeVerb>>(OnVerbs,
            after: [typeof(FoldableSystem)]);
    }

    private void OnVerbs(EntityUid uid, WGEsperWetsuitComponent component, GetVerbsEvent<AlternativeVerb> args)
    {
        if (args.Verbs.Count == 0 ||
            !_inventory.TryGetContainingEntity(uid, out var wearer) ||
            wearer == args.User ||
            !TryComp<FoldableComponent>(uid, out var fold))
            return;

        // Foldable supplies the verb and does its normal interaction checks. The server also
        // rebuilds this set for a requested verb. Keep other alternative verbs intact.
        var text = Loc.GetString(fold.IsFolded ? fold.UnfoldVerbText : fold.FoldVerbText);
        args.Verbs.RemoveWhere(verb => verb.Text == text);
    }
}
