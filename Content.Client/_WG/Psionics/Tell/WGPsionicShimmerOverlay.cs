using System.Numerics;
using Robust.Client.Graphics;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Timing;

namespace Content.Client._WG.Psionics.Tell;

/// <summary>The hex shimmer in a psion's colour on whatever a power touched: a ring of hexes that opens and fades.</summary>
public sealed partial class WGPsionicShimmerOverlay : Overlay
{
    [Dependency] private IGameTiming _timing = default!;

    private readonly List<Shimmer> _shimmers = new();
    private readonly Vector2[] _corners = new Vector2[6];

    /// <summary>True with reduced motion: the hexes fade without opening.</summary>
    public bool Still;

    public override OverlaySpace Space => OverlaySpace.WorldSpace;

    public WGPsionicShimmerOverlay()
    {
        IoCManager.InjectDependencies(this);
    }

    public void Add(MapCoordinates at, Color colour, float radius, float seconds)
    {
        if (at.MapId == MapId.Nullspace || seconds <= 0f)
            return;

        _shimmers.Add(new Shimmer(at, colour, radius, _timing.RealTime, seconds));
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        var now = _timing.RealTime;
        _shimmers.RemoveAll(s => (now - s.Start).TotalSeconds >= s.Seconds);
        return _shimmers.Count > 0;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        var handle = args.WorldHandle;
        var now = _timing.RealTime;
        foreach (var shimmer in _shimmers)
        {
            if (shimmer.At.MapId != args.MapId)
                continue;

            var t = Math.Clamp((float) (now - shimmer.Start).TotalSeconds / shimmer.Seconds, 0f, 1f);
            var open = Still ? 1f : 0.55f + 0.45f * (1f - (1f - t) * (1f - t));
            var fade = (1f - t) * (1f - t);
            DrawHex(handle, shimmer.At.Position, shimmer.Radius * open, shimmer.Colour.WithAlpha(0.9f * fade));
            DrawHex(handle, shimmer.At.Position, shimmer.Radius * open * 0.62f, shimmer.Colour.WithAlpha(0.45f * fade));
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

    private readonly record struct Shimmer(MapCoordinates At, Color Colour, float Radius, TimeSpan Start, float Seconds);
}
