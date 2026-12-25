using System.Linq;
using Content.Server._WG.Psionics.Hooks;
using Content.Server._WG.Psionics.Persistence;
using Content.Shared._WG.Psionics.Academy;
using Content.Shared.Examine;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Storage.EntitySystems;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Server._WG.Psionics.Academy;

/// <summary>A printed certificate. It goes on saying what it said the day it was printed; only the register knows better.</summary>
[RegisterComponent, Access(typeof(WGEsperCertificateSystem))]
public sealed partial class WGEsperCertificateComponent : Component
{
    /// <summary>The saved character it was printed for.</summary>
    [DataField]
    public int ProfileId;

    [DataField]
    public WGEsperCertificateState Page = new();
}

/// <summary>
/// The card an Esper carries. Whoever holds a certificate has one in their pocket every shift, whatever their job, and the
/// lab's desk prints another. A card that no longer stands looks like any other until it is laid on that desk.
/// </summary>
public sealed partial class WGEsperCertificateSystem : EntitySystem
{
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private MetaDataSystem _meta = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedStorageSystem _storage = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private WGEsperRegisterSystem _register = default!;
    [Dependency] private WGPsionicChatHooks _chat = default!;
    [Dependency] private WGPsionicPersistenceSystem _persistence = default!;

    private static readonly EntProtoId Card = "WGEsperCertificate";
    private static readonly string[] Pockets = { "pocket1", "pocket2" };

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WGEsperArrivedEvent>(OnArrived);
        SubscribeLocalEvent<WGEsperCertificateComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<WGEsperCertificateComponent, ExaminedEvent>(OnExamined);
        Subs.BuiEvents<WGEsperCertificateComponent>(WGEsperCertificateUiKey.Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnOpened);
            subs.Event<BoundUIClosedEvent>(OnClosed);
        });
    }

    /// <summary>Everyone who holds a certificate comes aboard with it. Somebody it was taken from is told, and only them.</summary>
    private void OnArrived(ref WGEsperArrivedEvent args)
    {
        if (args.File.Certificate != WGEsperCertificate.None)
            Give(args.Mob, Print(args.File, Transform(args.Mob).Coordinates));
        else if (args.File.Withdrawn is { } withdrawn)
            _chat.Private(args.Mob, Loc.GetString("wg-esper-certificate-lost", ("day", WGEsperCertificates.Day(withdrawn.At))));
    }

    /// <summary>Prints a card with what is on somebody's file today, and the face the lab knows them by.</summary>
    public Entity<WGEsperCertificateComponent> Print(WGEsperFile file, EntityCoordinates at)
    {
        var uid = SpawnAtPosition(Card, at);
        var card = EnsureComp<WGEsperCertificateComponent>(uid);
        card.ProfileId = file.Id;
        card.Page = new WGEsperCertificateState
        {
            Name = file.Name,
            Species = file.Species,
            Number = file.Number,
            Certificate = file.Certificate,
            Seen = file.SeenDays(),
            Signer = file.Astral ? string.Empty : file.Signer,
            Signed = WGEsperCertificates.Day(file.Astral ? file.Seen[WGEsperProof.Pin] : file.SignedAt),
            Portrait = _persistence.Portrait(file.Id),
        };
        _meta.SetEntityName(uid, Loc.GetString("wg-esper-certificate-item", ("name", file.Name)));
        return (uid, card);
    }

    /// <summary>Puts a card where somebody will find it: a pocket, their bag, a hand, or the floor at their feet.</summary>
    private void Give(EntityUid mob, EntityUid card)
    {
        if (Pockets.Any(p => _inventory.TryEquip(mob, card, p, silent: true))
            || _inventory.TryGetSlotEntity(mob, "back", out var bag) && _storage.Insert(bag.Value, card, out _, playSound: false))
            return;

        _hands.TryPickupAnyHand(mob, card);
    }

    /// <summary>
    /// The lab's desk looks a card up. One that was taken back, or that names a certificate its bearer doesn't hold, has
    /// its seal cut out for good. Returns whether it still stands.
    /// </summary>
    public bool Check(Entity<WGEsperCertificateComponent> ent)
    {
        var page = ent.Comp.Page;
        if (page.Withdrawn != string.Empty)
            return false;

        var file = _register.Find(ent.Comp.ProfileId);
        if (file != null && file.Certificate >= page.Certificate && page.Certificate != WGEsperCertificate.None)
            return true;

        ent.Comp.Page = page.Cut(file?.Withdrawn is { } withdrawn
            ? Loc.GetString("wg-esper-certificate-withdrawn-by", ("day", WGEsperCertificates.Day(withdrawn.At)), ("handler", withdrawn.By), ("envoy", withdrawn.With))
            : Loc.GetString("wg-esper-certificate-withdrawn-unknown"));
        Show(ent);
        return false;
    }

    /// <summary>What a reader sees, and whether the card lies open.</summary>
    private void Show(Entity<WGEsperCertificateComponent> ent)
    {
        var open = _ui.IsUiOpen(ent.Owner, WGEsperCertificateUiKey.Key);
        var cut = ent.Comp.Page.Withdrawn != string.Empty;
        _appearance.SetData(ent, WGEsperCertificateVisuals.Cover, open
            ? cut ? WGEsperCertificateCover.OpenCut : WGEsperCertificateCover.Open
            : cut ? WGEsperCertificateCover.ClosedCut : WGEsperCertificateCover.Closed);
        if (open)
            _ui.SetUiState(ent.Owner, WGEsperCertificateUiKey.Key, ent.Comp.Page);
    }

    private void OnStartup(Entity<WGEsperCertificateComponent> ent, ref ComponentStartup args)
    {
        Show(ent);
    }

    private void OnOpened(Entity<WGEsperCertificateComponent> ent, ref BoundUIOpenedEvent args)
    {
        Show(ent);
    }

    private void OnClosed(Entity<WGEsperCertificateComponent> ent, ref BoundUIClosedEvent args)
    {
        Show(ent);
    }

    private void OnExamined(Entity<WGEsperCertificateComponent> ent, ref ExaminedEvent args)
    {
        var page = ent.Comp.Page;
        if (!args.IsInDetailsRange || page.Certificate == WGEsperCertificate.None)
            return;

        args.PushText(page.Withdrawn != string.Empty
            ? Loc.GetString("wg-esper-certificate-examine-withdrawn", ("name", page.Name))
            : Loc.GetString("wg-esper-certificate-examine",
                ("name", page.Name), ("certificate", Loc.GetString(WGEsperCertificates.Key(page.Certificate)))));
    }
}
