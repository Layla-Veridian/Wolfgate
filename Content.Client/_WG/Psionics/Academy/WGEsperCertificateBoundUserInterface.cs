using Content.Shared._WG.Psionics.Academy;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._WG.Psionics.Academy;

/// <summary>Reads an Esper's certificate.</summary>
[UsedImplicitly]
public sealed class WGEsperCertificateBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [ViewVariables]
    private WGEsperCertificateWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<WGEsperCertificateWindow>();
        if (State is WGEsperCertificateState page)
            _window.Show(page);
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is WGEsperCertificateState page)
            _window?.Show(page);
    }
}
