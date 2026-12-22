using System.Numerics;
using Content.Shared._WG.Psionics;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._WG.Psionics.Progression;

/// <summary>
/// The pull of a shrine on a psion with something to find there: while they are still, a faint glow on the side of
/// their sight that faces it, stronger the nearer it is. Nothing says what it is.
/// </summary>
public sealed partial class WGPsionicPullOverlay : Overlay
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IEyeManager _eye = default!;

    private static readonly ProtoId<ShaderPrototype> Shader = "WGUndercurrentEdge";

    /// <summary>The pull is at its faintest from this far away or more, and at its strongest this close.</summary>
    private const float Far = 2500f;
    private const float Near = 25f;
    private const float Faintest = 0.16f;
    private const float Strongest = 0.62f;
    private const float FadeSeconds = 2f;

    private readonly ShaderInstance _shader;
    private Vector2 _at;
    private float _shown;
    private TimeSpan _last;

    public override OverlaySpace Space => OverlaySpace.ScreenSpace;

    public WGPsionicPullOverlay()
    {
        IoCManager.InjectDependencies(this);
        _shader = _proto.Index(Shader).InstanceUnique();
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        if (args.Viewport.Eye != _eye.CurrentEye)
            return false;

        var felt = false;
        if (_player.LocalEntity is { } local
            && _entMan.TryGetComponent(local, out WGPsionComponent? psion)
            && psion is { Pulled: true, Still: true })
        {
            felt = true;
            _at = psion.PullAt;
        }

        var now = _timing.RealTime;
        var step = Math.Min((float) (now - _last).TotalSeconds, 0.1f) / FadeSeconds;
        _last = now;
        _shown = Math.Clamp(_shown + (felt ? step : -step), 0f, 1f);
        return _shown > 0f;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (args.Viewport.Eye is not { } eye)
            return;

        // On a log scale, so the last few hundred metres can still be told apart.
        var away = Math.Clamp((_at - eye.Position.Position).Length(), Near, Far);
        var nearness = 1f - MathF.Log(away / Near) / MathF.Log(Far / Near);
        var strength = _shown * MathHelper.Lerp(Faintest, Strongest, nearness);
        if (!_cfg.GetCVar(CCVars.ReducedMotion))
            strength *= 0.8f + 0.2f * MathF.Sin((float) _timing.RealTime.TotalSeconds * MathF.Tau / 6f);

        var offset = args.Viewport.WorldToLocal(_at) - (Vector2) args.Viewport.Size / 2f;
        var facing = offset.LengthSquared() > 16f ? Vector2.Normalize(offset) : Vector2.Zero;

        _shader.SetParameter("tintStrength", 0f);
        _shader.SetParameter("feelStrength", 0f);
        _shader.SetParameter("thread", WGPsionics.FleetBlue);
        _shader.SetParameter("threadStrength", strength);
        _shader.SetParameter("threadDir", facing);
        var handle = args.ScreenHandle;
        handle.UseShader(_shader);
        handle.DrawRect(args.ViewportBounds, Color.White);
        handle.UseShader(null);
    }
}
