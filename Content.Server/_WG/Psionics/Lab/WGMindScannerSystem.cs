using Content.Server.Power.EntitySystems;
using Content.Server.Research.Disk;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Lab;
using Content.Shared.Buckle.Components;
using Content.Shared.Examine;
using Content.Shared.Popups;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Server._WG.Psionics.Lab;

/// <summary>
/// Records a seated Esper's baseline. One full session of stillness prints a research disk sized by how many Holds
/// they can carry. Interrupting the session, standing up or losing power starts it again. Messages go to the seated
/// person only.
/// </summary>
public sealed partial class WGMindScannerSystem : EntitySystem
{
    [Dependency] private PowerReceiverSystem _power = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;

    private float _accumulator;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WGMindScannerComponent, ExaminedEvent>(OnExamined);
    }

    private void OnExamined(Entity<WGMindScannerComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString(_power.IsPowered(ent) ? "wg-esper-scanner-ready" : "wg-esper-scanner-unpowered"));
    }

    /// <summary>Points one record is worth for an Esper of this depth.</summary>
    public static int Points(WGMindScannerComponent scanner, int primaryDepth)
    {
        return scanner.BasePoints + scanner.PointsPerHold * WGPsionicHolds.Capacity(primaryDepth);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        _accumulator += frameTime;
        if (_accumulator < 1f)
            return;
        var seconds = _accumulator;
        _accumulator = 0f;

        var enabled = _cfg.GetCVar(WGPsionicsCVars.Enabled);
        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<WGMindScannerComponent, StrapComponent>();
        while (query.MoveNext(out var uid, out var scanner, out var strap))
        {
            var powered = _power.IsPowered(uid);
            EntityUid? seated = null;
            foreach (var buckled in strap.BuckledEntities)
            {
                seated = buckled;
                break;
            }

            _appearance.SetData(uid, WGEsperLabVisuals.Active, powered && seated != null);

            if (seated != scanner.Subject)
            {
                scanner.Subject = seated;
                scanner.Progress = 0f;
                scanner.Warned = false;
                if (seated is { } fresh && powered)
                    _popup.PopupEntity(Loc.GetString("wg-esper-scanner-seated"), fresh, fresh);
            }

            if (!enabled || !powered || seated is not { } subject
                || !TryComp<WGPsionComponent>(subject, out var psion) || !psion.Still)
            {
                if (scanner.Progress > 0f && seated is { } left)
                    _popup.PopupEntity(Loc.GetString("wg-esper-scanner-interrupted"), left, left, PopupType.SmallCaution);
                scanner.Progress = 0f;
                continue;
            }

            var record = EnsureComp<WGMindScannedComponent>(subject);
            if (now < record.Next)
            {
                if (!scanner.Warned)
                {
                    scanner.Warned = true;
                    var minutes = Math.Max(1, (int) Math.Ceiling((record.Next - now).TotalMinutes));
                    _popup.PopupEntity(Loc.GetString("wg-esper-scanner-recent", ("minutes", minutes)), subject, subject);
                }
                continue;
            }

            scanner.Progress += seconds;
            if (scanner.Progress < scanner.Session)
                continue;

            scanner.Progress = 0f;
            record.Next = now + scanner.Cooldown;
            var disk = SpawnAttachedTo(scanner.Record, Transform(uid).Coordinates);
            if (TryComp<ResearchDiskComponent>(disk, out var points))
                points.Points = Points(scanner, psion.PrimaryDepth);
            _popup.PopupEntity(Loc.GetString("wg-esper-scanner-done"), subject, subject);
        }
    }
}
