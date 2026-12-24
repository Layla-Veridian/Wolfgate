using Content.Client.Eui;
using Content.Shared._WG.Psionics.Null;
using Content.Shared.Eui;

namespace Content.Client._WG.Psionics.Null;

/// <summary>Client half of Null's panel.</summary>
public sealed class WGNullEui : BaseEui
{
    private readonly WGNullWindow _window;

    public WGNullEui()
    {
        _window = new WGNullWindow();
        _window.OnClose += () => SendMessage(new CloseEuiMessage());
        _window.OnSwitch += (which, on) => SendMessage(new WGNullSwitchMessage(which, on));
        _window.OnVariable += (cvar, value) => SendMessage(new WGNullVariableMessage(cvar, value));
        _window.OnKeystone += (keystone, allowed) => SendMessage(new WGNullKeystoneMessage(keystone, allowed));
        _window.OnAct += (target, act, number, text) => SendMessage(new WGNullActMessage(target, act, number, text));
        _window.OnAnnounce += (mode, sender, title, body, chip) => SendMessage(new WGNullAnnounceMessage(mode, sender, title, body, chip));
        _window.OnPresence += (strength, line) => SendMessage(new WGNullPresenceMessage(strength, line));
        _window.OnFloor += act => SendMessage(new WGNullFloorMessage(act));
        _window.OnScout += order => SendMessage(new WGNullScoutMessage(order));
    }

    public override void HandleState(EuiStateBase state)
    {
        if (state is WGNullEuiState nullState)
            _window.UpdateState(nullState);
    }

    public override void Opened()
    {
        _window.OpenCentered();
    }

    public override void Closed()
    {
        _window.Close();
    }
}
