using Robust.Client.Graphics;

namespace Content.Client._WG.Psionics.Progression;

/// <summary>Keeps the shrines' pull on the local psion's view.</summary>
public sealed partial class WGPsionicPullSystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlays = default!;

    private WGPsionicPullOverlay _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();
        _overlay = new WGPsionicPullOverlay();
        _overlays.AddOverlay(_overlay);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlays.RemoveOverlay(_overlay);
    }
}
