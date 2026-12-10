using Content.Server.EUI;
using Content.Shared._WG.Psionics.Progression;
using Content.Shared.Eui;

namespace Content.Server._WG.Psionics.Progression;

/// <summary>The relic's trial for one psion. The puzzle is kept here, so nothing the client sends can set it right.</summary>
public sealed class WGPsionicRelicEui(WGPsionicShrineSystem system, EntityUid psion, EntityUid shrine, int radius, ulong humming)
    : BaseEui
{
    private ulong _humming = humming;
    private int _touches;

    public override void Opened()
    {
        StateDirty();
    }

    public override void Closed()
    {
        system.TrialClosed(psion, this);
    }

    public override EuiStateBase GetNewState()
    {
        return new WGPsionicRelicState(radius, _humming, _touches, _humming == 0UL);
    }

    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);
        if (msg is not WGPsionicRelicPressMessage press || _humming == 0UL || Player.AttachedEntity != psion)
            return;

        if (!system.InReach(psion, shrine))
        {
            Close();
            return;
        }

        if (press.Cell < 0 || press.Cell >= WGPsionicRelicPuzzle.Count(radius))
            return;

        _humming = WGPsionicRelicPuzzle.Press(_humming, press.Cell, radius);
        _touches++;
        if (_humming == 0UL)
            system.Passed(psion, shrine);
        else
            StateDirty();
    }
}

/// <summary>One thing a phantom asks: Fluent keys, with the answers already shuffled.</summary>
public readonly record struct WGPsionicAsked(string Question, List<string> Answers, int Right);

/// <summary>The phantom's trial for one psion: a few questions, and every one answered rightly.</summary>
public sealed class WGPsionicPhantomEui(WGPsionicShrineSystem system, EntityUid psion, EntityUid shrine, List<WGPsionicAsked> questions)
    : BaseEui
{
    private int _asked;
    private bool _failed;

    public override void Opened()
    {
        StateDirty();
    }

    public override void Closed()
    {
        system.TrialClosed(psion, this);
    }

    public override EuiStateBase GetNewState()
    {
        var question = questions[Math.Min(_asked, questions.Count - 1)];
        return new WGPsionicPhantomState(_asked + 1, questions.Count, question.Question, question.Answers, false, _failed);
    }

    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);
        if (msg is not WGPsionicPhantomAnswerMessage answer || _failed || _asked >= questions.Count || Player.AttachedEntity != psion)
            return;

        if (!system.InReach(psion, shrine))
        {
            Close();
            return;
        }

        if (answer.Answer != questions[_asked].Right)
        {
            _failed = true;
            system.Failed(psion, shrine);
            StateDirty();
            return;
        }

        _asked++;
        if (_asked >= questions.Count)
            system.Passed(psion, shrine);
        else
            StateDirty();
    }
}

/// <summary>The choice of a discipline, put to a psion whose rank has room for one.</summary>
public sealed class WGPsionicChoiceEui(WGPsionicShrineSystem system, EntityUid psion, List<string> disciplines, bool secondary) : BaseEui
{
    public override void Opened()
    {
        StateDirty();
    }

    public override void Closed()
    {
        system.TrialClosed(psion, this);
    }

    public override EuiStateBase GetNewState()
    {
        return new WGPsionicChoiceState(disciplines, secondary);
    }

    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);
        if (msg is not WGPsionicChoiceMessage choice || Player.AttachedEntity != psion || !disciplines.Contains(choice.Discipline))
            return;

        if (system.Chosen(psion, choice.Discipline, secondary))
            Close();
    }
}
