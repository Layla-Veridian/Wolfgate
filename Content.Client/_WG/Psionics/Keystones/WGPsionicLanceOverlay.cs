using System.Numerics;
using Content.Shared._WG.Psionics.Keystones;
using Robust.Client.Graphics;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._WG.Psionics.Keystones;

/// <summary>The Lance: a thin near-white core from the head of the sprite to where the trace ended, in a glow of the psion's colour.</summary>
public sealed partial class WGPsionicLanceOverlay : Overlay
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    private static readonly ProtoId<ShaderPrototype> Unshaded = "unshaded";

    private readonly SharedTransformSystem _transform;
    private readonly ShaderInstance _unshaded;
    private readonly Vector2[] _quad = new Vector2[4];

    /// <summary>How far above the entity's position the head of the sprite is, on screen.</summary>
    private const float HeadRaise = 0.45f;

    private const float CoreWidth = 0.035f;
    private const float GlowWidth = 0.14f;

    /// <summary>True with reduced motion: no flicker.</summary>
    public bool Still;

    public override OverlaySpace Space => OverlaySpace.WorldSpace;

    public WGPsionicLanceOverlay()
    {
        IoCManager.InjectDependencies(this);
        _transform = _entMan.System<SharedTransformSystem>();
        _unshaded = _proto.Index(Unshaded).Instance();
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        var handle = args.WorldHandle;
        var up = (-(args.Viewport.Eye?.Rotation ?? Angle.Zero)).RotateVec(new Vector2(0f, HeadRaise));
        var time = (float) _timing.RealTime.TotalSeconds;
        handle.UseShader(_unshaded);
        var query = _entMan.EntityQueryEnumerator<WGPsionicLanceBeamComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var beam, out var xform))
        {
            if (xform.MapID != args.MapId)
                continue;

            var start = _transform.GetWorldPosition(xform) + up;
            var flicker = Still ? 1f : 0.85f + 0.15f * MathF.Sin(time * 37f + uid.Id) * MathF.Sin(time * 13f);
            DrawLine(handle, start, beam.End, GlowWidth * (Still ? 1f : 0.9f + 0.2f * flicker), beam.Colour.WithAlpha(0.35f * flicker));
            DrawLine(handle, start, beam.End, GlowWidth * 0.45f, beam.Colour.WithAlpha(0.6f * flicker));
            DrawLine(handle, start, beam.End, CoreWidth, Color.FromHex("#EEF6FF").WithAlpha(0.95f));
        }

        handle.UseShader(null);
    }

    /// <summary>A line with a width, as a quad.</summary>
    private void DrawLine(DrawingHandleWorld handle, Vector2 from, Vector2 to, float width, Color colour)
    {
        var delta = to - from;
        if (delta.LengthSquared() < 0.0001f)
            return;

        var side = new Vector2(-delta.Y, delta.X) / delta.Length() * (width * 0.5f);
        _quad[0] = from - side;
        _quad[1] = from + side;
        _quad[2] = to + side;
        _quad[3] = to - side;
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleFan, _quad, colour);
    }
}
