using Content.Server.EUI;
using Content.Shared._WG.Psionics.Null;
using Content.Shared.Eui;

namespace Content.Server._WG.Psionics.Null;

/// <summary>Null's offer, put to one player: a small window with two answers.</summary>
public sealed class WGNullOfferEui(WGNullSystem system, EntityUid target) : BaseEui
{
    private bool _answered;

    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);
        if (msg is not WGNullOfferAnswerMessage answer || _answered)
            return;

        _answered = true;
        if (Player.AttachedEntity == target)
            system.OfferAnswered(target, answer.Accepted);

        Close();
    }
}
