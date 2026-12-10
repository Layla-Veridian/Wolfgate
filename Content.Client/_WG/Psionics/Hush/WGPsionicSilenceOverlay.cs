using System.Numerics;
using Content.Shared._WG.Psionics.Hush;
using Robust.Client.Graphics;
using Robust.Shared.Enums;
using Robust.Shared.Timing;

namespace Content.Client._WG.Psionics.Hush;

/// <summary>A silence's shell: a faint hex in its psion's colour that breathes, flickers as it cracks and fades as it lifts.</summary>
public sealed class WGPsionicSilenceOverlay : Overlay
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IGameTiming _timing = default!;

    private readonly SharedTransformSystem _transform;
    private readonly Vector2[] _corners = new Vector2[6];

    /// <summary>True with reduced motion: the shell holds still.</summary>
    public bool Still;

    public override OverlaySpace Space => OverlaySpace.WorldSpace;

    public WGPsionicSilenceOverlay()
    {
        IoCManager.InjectDependencies(this);
        _transform = _entMan.System<SharedTransformSystem>();
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        return _entMan.Count<WGPsionicSilenceComponent>() > 0;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        var handle = args.WorldHandle;
        var now = _timing.CurTime;
        var real = (float) _timing.RealTime.TotalSeconds;
        var query = _entMan.EntityQueryEnumerator<WGPsionicSilenceComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var silence, out var xform))
        {
            if (xform.MapID != args.MapId)
                continue;

            var centre = _transform.GetWorldPosition(xform);
            var left = (float) (silence.Until - now).TotalSeconds;
            var alpha = 0.35f * Math.Clamp(left, 0f, 1f);
            if (!Still)
                alpha *= 0.8f + 0.2f * MathF.Sin(real * 2f);

            // Each crack makes the shell less sure of itself.
            if (silence.MaxCracks > 0 && silence.Cracks > 0 && !Still)
            {
                var damage = silence.Cracks / (float) silence.MaxCracks;
                alpha *= 1f - damage * 0.6f * (0.5f + 0.5f * MathF.Sin(real * 23f + uid.Id));
            }

            if (alpha <= 0.01f)
                continue;

            var colour = silence.Colour;
            DrawHex(handle, centre, silence.Radius, colour.WithAlpha(alpha));
            DrawHex(handle, centre, silence.Radius * 0.94f, colour.WithAlpha(alpha * 0.4f));
        }
    }

    private void DrawHex(DrawingHandleWorld handle, Vector2 centre, float radius, Color colour)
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
