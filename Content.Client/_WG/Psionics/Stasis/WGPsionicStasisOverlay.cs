using System.Numerics;
using Content.Shared._WG.Psionics.Stasis;
using Robust.Client.Graphics;
using Robust.Shared.Enums;
using Robust.Shared.Timing;

namespace Content.Client._WG.Psionics.Stasis;

/// <summary>Stasis in the world: Barrier's shell, Catch's ring, the held, the Stop dome and the rims of caught rounds.</summary>
public sealed partial class WGPsionicStasisOverlay : Overlay
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IGameTiming _timing = default!;

    private readonly SharedTransformSystem _xforms;
    private readonly Vector2[] _corners = new Vector2[6];

    /// <summary>True with reduced motion: nothing pulses, flickers or opens.</summary>
    public bool Still;

    public override OverlaySpace Space => OverlaySpace.WorldSpace;

    public WGPsionicStasisOverlay()
    {
        IoCManager.InjectDependencies(this);
        _xforms = _entMan.System<SharedTransformSystem>();
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        var handle = args.WorldHandle;
        var now = _timing.CurTime;
        var pulse = Still ? 1f : 0.85f + 0.15f * MathF.Sin((float) _timing.RealTime.TotalSeconds * 4f);

        var domes = _entMan.EntityQueryEnumerator<WGPsionicStopFieldComponent, TransformComponent>();
        while (domes.MoveNext(out var uid, out var dome, out var xform))
        {
            if (xform.MapID != args.MapId || dome.Until <= now)
                continue;

            var open = Still ? 1f : Math.Clamp((float) (now - dome.Start).TotalSeconds / 0.35f, 0f, 1f);
            var centre = _xforms.GetWorldPosition(xform);
            var radius = dome.Radius * open;
            handle.DrawCircle(centre, radius, dome.Colour.WithAlpha(0.07f));
            Ring(handle, centre, radius, 0.22f, dome.Colour.WithAlpha(0.55f * pulse), 0, 0f);
        }

        var barriers = _entMan.EntityQueryEnumerator<WGPsionicBarrierComponent, TransformComponent>();
        while (barriers.MoveNext(out var uid, out var barrier, out var xform))
        {
            if (xform.MapID != args.MapId || barrier.Until <= now || barrier.Amount <= 0f)
                continue;

            var left = Math.Clamp(barrier.Amount / barrier.Max, 0f, 1f);
            // Cracking: fewer whole hexes the weaker it gets.
            var gap = left > 0.66f ? 0 : left > 0.33f ? 5 : 3;
            var centre = _xforms.GetWorldPosition(xform);
            handle.DrawCircle(centre, barrier.Radius, barrier.Colour.WithAlpha(0.05f + 0.06f * left));
            Ring(handle, centre, barrier.Radius, 0.15f, barrier.Colour.WithAlpha((0.3f + 0.5f * left) * pulse), gap,
                Still ? 0f : (float) _timing.RealTime.TotalSeconds * 0.3f);
        }

        var catches = _entMan.EntityQueryEnumerator<WGPsionicCatchComponent, TransformComponent>();
        while (catches.MoveNext(out var uid, out var comp, out var xform))
        {
            if (xform.MapID != args.MapId || comp.Until <= now)
                continue;

            Ring(handle, _xforms.GetWorldPosition(xform), comp.Radius, 0.08f, comp.Colour.WithAlpha(0.35f * pulse), 2, 0f);
        }

        var held = _entMan.EntityQueryEnumerator<WGPsionicHeldComponent, TransformComponent>();
        while (held.MoveNext(out var uid, out var comp, out var xform))
        {
            if (xform.MapID != args.MapId || comp.Until <= now)
                continue;

            var centre = _xforms.GetWorldPosition(xform);
            handle.DrawCircle(centre, comp.Radius, comp.Colour.WithAlpha(0.1f));
            Hex(handle, centre, comp.Radius, comp.Colour.WithAlpha(0.8f * pulse));
            Hex(handle, centre, comp.Radius * 0.8f, comp.Colour.WithAlpha(0.35f * pulse));
        }

        var caught = _entMan.EntityQueryEnumerator<WGPsionicCaughtComponent, TransformComponent>();
        while (caught.MoveNext(out var uid, out var comp, out var xform))
        {
            if (xform.MapID != args.MapId)
                continue;

            var centre = _xforms.GetWorldPosition(xform);
            Hex(handle, centre, 0.2f, comp.Colour.WithAlpha(0.85f * pulse));
            handle.DrawCircle(centre, 0.16f, comp.Colour.WithAlpha(0.15f));
        }
    }

    /// <summary>A ring of small hexes, leaving out every <paramref name="gap"/>th one if set.</summary>
    private void Ring(DrawingHandleWorld handle, Vector2 centre, float radius, float size, Color colour, int gap, float turn)
    {
        if (radius <= 0.05f)
            return;

        var count = Math.Max(6, (int) (MathF.Tau * radius / (size * 1.8f)));
        for (var i = 0; i < count; i++)
        {
            if (gap > 0 && i % gap == 0)
                continue;

            var angle = turn + i * MathF.Tau / count;
            Hex(handle, centre + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius, size, colour);
        }
    }

    private void Hex(DrawingHandleWorld handle, Vector2 centre, float radius, Color colour)
    {
        for (var i = 0; i < 6; i++)
        {
            var angle = MathF.PI / 2f + i * MathF.PI / 3f;
            _corners[i] = centre + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
        }

        for (var i = 0; i < 6; i++)
        {
            handle.DrawLine(_corners[i], _corners[(i + 1) % 6], colour);
        }
    }
}
