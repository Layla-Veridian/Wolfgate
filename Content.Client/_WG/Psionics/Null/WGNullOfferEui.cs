using Content.Client.Eui;
using Content.Shared._WG.Psionics.Null;
using Content.Shared.Eui;

namespace Content.Client._WG.Psionics.Null;

/// <summary>Client half of Null's offer.</summary>
public sealed class WGNullOfferEui : BaseEui
{
    private readonly WGNullOfferWindow _window;
    private bool _answered;

    public WGNullOfferEui()
    {
        _window = new WGNullOfferWindow();
        _window.OnAnswer += accepted =>
        {
            _answered = true;
            SendMessage(new WGNullOfferAnswerMessage(accepted));
            _window.Close();
        };
        _window.OnClose += () =>
        {
            if (!_answered)
                SendMessage(new CloseEuiMessage());
        };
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
