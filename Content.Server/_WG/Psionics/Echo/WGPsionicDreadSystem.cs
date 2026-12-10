using System.Linq;
using Content.Shared._WG.Psionics.Echo;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Popups;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;

namespace Content.Server._WG.Psionics.Echo;

/// <summary>
/// Dread on the server: what they hold falls, their aim shakes, and they hear their own heart. The rest is drawn on
/// their own client. Bodies and senses, never minds: nothing here moves them or speaks for them.
/// </summary>
public sealed partial class WGPsionicDreadSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedGunSystem _guns = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    private static readonly SoundSpecifier Heartbeat = new SoundPathSpecifier("/Audio/_WG/Remade/dread/menace_heart_beat.ogg");

    private readonly List<EntityUid> _ending = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WGPsionicDreadComponent, ComponentShutdown>(OnShutdown);
    }

    /// <summary>Puts someone under Dread for this long, or lengthens it.</summary>
    public void Dread(EntityUid uid, TimeSpan time)
    {
        var now = _timing.CurTime;
        var fresh = !HasComp<WGPsionicDreadComponent>(uid);
        var dread = EnsureComp<WGPsionicDreadComponent>(uid);
        if (fresh)
            dread.Start = now;

        dread.Until = now + time;
        Dirty(uid, dread);

        foreach (var held in _hands.EnumerateHeld(uid).ToList())
        {
            _hands.TryDrop(uid, held, checkActionBlocker: false);
        }

        if (fresh)
        {
            _popup.PopupEntity(Loc.GetString("wg-psionics-dread-begin"), uid, uid, PopupType.LargeCaution);
            dread.Heartbeat = _audio.PlayGlobal(Heartbeat, uid, AudioParams.Default.WithLoop(true).WithVolume(4f))?.Entity;
        }
    }

    public bool IsDreading(EntityUid uid)
    {
        return HasComp<WGPsionicDreadComponent>(uid);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        _ending.Clear();
        var query = EntityQueryEnumerator<WGPsionicDreadComponent>();
        while (query.MoveNext(out var uid, out var dread))
        {
            if (now >= dread.Until)
                _ending.Add(uid);
        }

        foreach (var uid in _ending)
            RemComp<WGPsionicDreadComponent>(uid);
    }

    private void OnShutdown(Entity<WGPsionicDreadComponent> ent, ref ComponentShutdown args)
    {
        _audio.Stop(ent.Comp.Heartbeat);
        if (TerminatingOrDeleted(ent))
            return;

        // Whatever they picked up since steadies again.
        foreach (var held in _hands.EnumerateHeld(ent))
        {
            if (HasComp<GunComponent>(held))
                _guns.RefreshModifiers(held, ent);
        }
    }
}
