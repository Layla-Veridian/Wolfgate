using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Undercurrent;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

namespace Content.Client._WG.Psionics.Undercurrent;

/// <summary>
/// The small panel someone sees while the Undercurrent has anything on them: who is reaching, the current reply, a thread they may cut, and Shake it off.
/// </summary>
public sealed class WGUndercurrentPanel : PanelContainer
{
    public event Action? OnShake;
    public event Action<int, int>? OnReply;
    public event Action? OnCut;

    private readonly RichTextLabel _who;
    private readonly BoxContainer _replies;
    private readonly RichTextLabel _thread;
    private readonly Button _cut;
    private string? _whoText;
    private int? _promptId;
    private string? _threadText;

    public WGUndercurrentPanel()
    {
        PanelOverride = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#0b1018").WithAlpha(0.9f),
            BorderColor = WGPsionics.FieldBlueDim,
            BorderThickness = new Thickness(1),
            ContentMarginLeftOverride = 10,
            ContentMarginRightOverride = 10,
            ContentMarginTopOverride = 8,
            ContentMarginBottomOverride = 8,
        };
        MaxWidth = 280;

        var box = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 6 };
        AddChild(box);

        _who = new RichTextLabel { Visible = false };
        _replies = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 4,
            Visible = false,
        };
        _thread = new RichTextLabel { Visible = false };
        _cut = new Button { Text = Loc.GetString("wg-undercurrent-panel-cut"), Visible = false };
        var shake = new Button
        {
            Text = Loc.GetString("wg-undercurrent-panel-shake"),
            ToolTip = Loc.GetString("wg-undercurrent-panel-shake-tip"),
        };
        _cut.OnPressed += _ => OnCut?.Invoke();
        shake.OnPressed += _ => OnShake?.Invoke();

        box.AddChild(_who);
        box.AddChild(_replies);
        box.AddChild(_thread);
        box.AddChild(_cut);
        box.AddChild(shake);
    }

    /// <summary>Shows what is active. Each line is plain text, already localized; null hides it.</summary>
    public void Set(string? who, string? thread, WGUndercurrentOptionPrototype? prompt, int id, string from)
    {
        if (who != _whoText)
        {
            _whoText = who;
            Show(_who, who);
        }

        if (_promptId != (prompt == null ? (int?) null : id))
        {
            _promptId = prompt == null ? null : id;
            _replies.RemoveAllChildren();
            _replies.Visible = prompt != null;
            if (prompt != null)
                BuildReplies(prompt, id, from);
        }

        if (thread != _threadText)
        {
            _threadText = thread;
            Show(_thread, thread);
            _cut.Visible = thread != null;
        }
    }

    /// <summary>Bind each button to its original prompt. Local emotes are labelled before the click.</summary>
    private void BuildReplies(WGUndercurrentOptionPrototype option, int id, string from)
    {
        var heading = new RichTextLabel();
        var line = Loc.GetString(option.Line, ("psion", from));
        Show(heading, Loc.GetString("wg-undercurrent-prompt", ("name", from), ("line", line)));
        _replies.AddChild(heading);

        for (var i = 0; i < option.Replies.Count; i++)
        {
            var reply = option.Replies[i];
            var label = Loc.GetString(reply.Name);
            var tip = Loc.GetString("wg-undercurrent-private-tip", ("name", from));
            if (reply.Emote is { } emote)
            {
                label = Loc.GetString("wg-undercurrent-nearby", ("action", label));
                tip = Loc.GetString("wg-undercurrent-panel-go-along-tip",
                    ("emote", Loc.GetString(emote, ("psion", from))));
            }

            AddReply(id, i, label, tip);
        }

        AddReply(id, WGUndercurrentReplyEvent.Dismiss, Loc.GetString("wg-undercurrent-dismiss"), null);
    }

    private void AddReply(int id, int choice, string text, string? tip)
    {
        var button = new Button { Text = text, ToolTip = tip };
        button.OnPressed += _ => OnReply?.Invoke(id, choice);
        _replies.AddChild(button);
    }

    private static void Show(RichTextLabel label, string? text)
    {
        label.Visible = text != null;
        if (text != null)
            label.SetMessage(FormattedMessage.FromUnformatted(text));
    }
}
