using System.Numerics;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Undertow;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._WG.Psionics.Undertow;

/// <summary>
/// The Look view: the world graded to black and fleet blue under a faint hex lattice, other psions as glows in their
/// own colour, and noise as ripples in the water where it happened.
/// </summary>
public sealed class WGPsionicLookOverlay : Overlay
{
    private static readonly ProtoId<ShaderPrototype> ShaderId = "WGPsionicLookView";

    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IGameTiming _timing = default!;

    private const float HexRadius = 1.6f;
    private const float FadeIn = 0.4f;
    private const float RingSeconds = 5f;
    private const float EchoSeconds = 120f;

    private readonly WGPsionicLookSystem _system;
    private readonly ShaderInstance _shader;
    private readonly SharedTransformSystem _transform;
    private readonly Vector2[] _corners = new Vector2[6];
    private TimeSpan _start;

    /// <summary>True with reduced motion: nothing ripples outward, it only fades.</summary>
    public bool Still;

    public override OverlaySpace Space => OverlaySpace.WorldSpace;
    public override bool RequestScreenTexture => true;

    public WGPsionicLookOverlay(WGPsionicLookSystem system)
    {
        IoCManager.InjectDependencies(this);
        _system = system;
        _shader = _proto.Index(ShaderId).InstanceUnique();
        _transform = _entMan.System<SharedTransformSystem>();
    }

    public void Begin()
    {
        _start = _timing.RealTime;
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        if (!_entMan.TryGetComponent(_player.LocalEntity, out EyeComponent? eye) || args.Viewport.Eye != eye.Eye)
            return false;

        var now = _timing.RealTime;
        _system.Ripples.RemoveAll(r => r.Ripple.Age + (float) (now - r.Heard).TotalSeconds > EchoSeconds);
        return true;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (ScreenTexture == null)
            return;

        var handle = args.WorldHandle;
        var now = _timing.RealTime;
        var strength = Math.Clamp((float) (now - _start).TotalSeconds / FadeIn, 0f, 1f);

        _shader.SetParameter("SCREEN_TEXTURE", ScreenTexture);
        _shader.SetParameter("fleet", WGPsionics.FleetBlue);
        _shader.SetParameter("strength", strength);
        handle.UseShader(_shader);
        handle.DrawRect(args.WorldBounds, Color.White);
        handle.UseShader(null);

        DrawLattice(handle, args.WorldAABB, WGPsionics.FleetBlue.WithAlpha(0.1f * strength));

        var time = (float) now.TotalSeconds;
        foreach (var (ripple, heard) in _system.Ripples)
        {
            if (_entMan.GetEntity(ripple.Map) is not { Valid: true } map
                || !_entMan.TryGetComponent(map, out TransformComponent? mapXform)
                || mapXform.MapID != args.MapId)
                continue;

            DrawRipple(handle, ripple, ripple.Age + (float) (now - heard).TotalSeconds, time, strength);
        }

        foreach (var glow in _system.Glows)
        {
            var at = glow.Position;
            if (_entMan.GetEntity(glow.Entity) is { Valid: true } uid
                && _entMan.TryGetComponent(uid, out TransformComponent? xform)
                && xform.MapID == args.MapId)
            {
                at = _transform.GetWorldPosition(xform);
            }
            else if (_entMan.GetEntity(glow.Map) is not { Valid: true } map
                     || !_entMan.TryGetComponent(map, out TransformComponent? mapXform)
                     || mapXform.MapID != args.MapId)
            {
                continue;
            }

            DrawGlow(handle, at, glow.Colour, glow.Sunk, time, strength);
        }

        _system.InvokeDrawExtra(handle, args.WorldBounds, args.MapId);
    }

    /// <summary>The field's lattice, fixed to the world: each hex draws three of its edges so none is drawn twice.</summary>
    private void DrawLattice(DrawingHandleWorld handle, Box2 bounds, Color colour)
    {
        var width = MathF.Sqrt(3f) * HexRadius;
        var height = 1.5f * HexRadius;
        var rowMin = (int) MathF.Floor(bounds.Bottom / height) - 1;
        var rowMax = (int) MathF.Ceiling(bounds.Top / height) + 1;
        var colMin = (int) MathF.Floor(bounds.Left / width) - 1;
        var colMax = (int) MathF.Ceiling(bounds.Right / width) + 1;
        for (var row = rowMin; row <= rowMax; row++)
        {
            var shift = (row & 1) == 0 ? 0f : width / 2f;
            for (var col = colMin; col <= colMax; col++)
            {
                var centre = new Vector2(col * width + shift, row * height);
                var top = centre + new Vector2(0f, HexRadius);
                var upper = centre + new Vector2(width / 2f, HexRadius / 2f);
                var lower = centre + new Vector2(width / 2f, -HexRadius / 2f);
                var bottom = centre + new Vector2(0f, -HexRadius);
                handle.DrawLine(top, upper, colour);
                handle.DrawLine(upper, lower, colour);
                handle.DrawLine(lower, bottom, colour);
            }
        }
    }

    /// <summary>A psion in sight: a soft glow in their colour; a sunk one is a dark heart inside a ring.</summary>
    private void DrawGlow(DrawingHandleWorld handle, Vector2 at, Color colour, bool sunk, float time, float strength)
    {
        var pulse = Still ? 1f : 0.85f + 0.15f * MathF.Sin(time * 2.2f + at.X);
        handle.DrawCircle(at, 1.1f * pulse, colour.WithAlpha(0.12f * strength));
        handle.DrawCircle(at, 0.7f * pulse, colour.WithAlpha(0.2f * strength));
        if (sunk)
        {
            handle.DrawCircle(at, 0.45f, Color.Black.WithAlpha(0.6f * strength));
            handle.DrawCircle(at, 0.5f, colour.WithAlpha(0.8f * strength), false);
            return;
        }

        handle.DrawCircle(at, 0.4f, colour.WithAlpha(0.4f * strength));
    }

    /// <summary>
    /// Noise as weather: rings spreading out from where it happened, then water that stays disturbed; where someone
    /// died, their shape stands pale for a while.
    /// </summary>
    private void DrawRipple(DrawingHandleWorld handle, WGUndertowRipple ripple, float age, float time, float strength)
    {
        var fade = Math.Clamp(1f - age / EchoSeconds, 0f, 1f) * strength;
        var at = ripple.Position;
        if (ripple.Kind == WGUndertowRippleKind.Death)
        {
            var pale = new Color(0.8f, 0.85f, 0.95f, 0.35f * fade);
            handle.DrawCircle(at + new Vector2(0f, 0.55f), 0.18f, pale);
            handle.DrawLine(at + new Vector2(0f, 0.37f), at + new Vector2(0f, -0.25f), pale);
            handle.DrawLine(at + new Vector2(0f, -0.25f), at + new Vector2(-0.2f, -0.6f), pale);
            handle.DrawLine(at + new Vector2(0f, -0.25f), at + new Vector2(0.2f, -0.6f), pale);
            handle.DrawLine(at + new Vector2(-0.3f, 0.15f), at + new Vector2(0.3f, 0.15f), pale);
            return;
        }

        var size = ripple.Kind == WGUndertowRippleKind.Blast ? 2.5f : 1f;
        size *= 0.6f + Math.Clamp(ripple.Strength, 0f, 3f) * 0.4f;
        var colour = ripple.Kind == WGUndertowRippleKind.Blast ? new Color(0.75f, 0.85f, 1f) : WGPsionics.FleetBlue;

        if (age < RingSeconds)
        {
            var t = age / RingSeconds;
            var alpha = (1f - t) * (1f - t) * strength;
            for (var ring = 0; ring < 3; ring++)
            {
                var radius = Still ? size * (1f + ring) : size * (0.5f + ring * 0.8f + t * 4f);
                handle.DrawCircle(at, radius, colour.WithAlpha(0.6f * alpha / (1 + ring)), false);
            }
        }

        // The water stays disturbed: a slow, uneven hex where it happened.
        var wobble = Still ? 0f : 0.12f * MathF.Sin(time * 1.3f + at.Y);
        DrawHex(handle, at, size * (1.2f + wobble), colour.WithAlpha(0.22f * fade));
        DrawHex(handle, at, size * (0.7f - wobble), colour.WithAlpha(0.14f * fade));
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
