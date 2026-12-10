using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Shared.Configuration;

namespace Content.Client._WG.Psionics.Keystones;

/// <summary>Draws every Lance in sight.</summary>
public sealed partial class WGPsionicLanceVisualsSystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlays = default!;
    [Dependency] private IConfigurationManager _cfg = default!;

    private WGPsionicLanceOverlay _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();
        _overlay = new WGPsionicLanceOverlay();
        _overlays.AddOverlay(_overlay);
        Subs.CVar(_cfg, CCVars.ReducedMotion, reduced => _overlay.Still = reduced, true);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlays.RemoveOverlay(_overlay);
    }
}
