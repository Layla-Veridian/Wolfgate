using Content.Shared._WG.Psionics.Lab;
using Robust.Client.UserInterface;

namespace Content.Client._WG.Psionics.Lab;

/// <summary>The lab control console's window.</summary>
public sealed class WGEsperLabControlBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [ViewVariables]
    private WGEsperLabControlWindow? _window;

    protected override void Open()
    {
        base.Open();
        _window = this.CreateWindow<WGEsperLabControlWindow>();
        _window.OnSend += SendMessage;
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is WGEsperLabControlState lab)
            _window?.UpdateState(lab);
    }
}
