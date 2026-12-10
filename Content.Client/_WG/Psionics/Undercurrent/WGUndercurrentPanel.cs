using Content.Shared._WG.Psionics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Utility;

namespace Content.Client._WG.Psionics.Undercurrent;

/// <summary>
/// The small panel someone sees while the Undercurrent has anything on them: who is reaching, an urge they may go
/// along with, a thread they may cut, and Shake it off.
/// </summary>
public sealed class WGUndercurrentPanel : PanelContainer
{
    public event Action? OnShake;
    public event Action? OnGoAlong;
    public event Action? OnCut;

    private readonly RichTextLabel _who;
    private readonly RichTextLabel _urge;
    private readonly Button _goAlong;
    private readonly RichTextLabel _thread;
    private readonly Button _cut;
    private string? _whoText;
    private string? _urgeText;
    private string? _threadText;

    public WGUndercurrentPanel()
    {
        PanelOverride = new StyleBoxFlat
        {
            BackgroundColor = Color.FromHex("#0b1018").WithAlpha(0.9f),
            BorderColor = WGPsionics.FleetBlueDim,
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
        _urge = new RichTextLabel { Visible = false };
        _thread = new RichTextLabel { Visible = false };
        _goAlong = new Button { Text = Loc.GetString("wg-undercurrent-panel-go-along"), Visible = false };
        _cut = new Button { Text = Loc.GetString("wg-undercurrent-panel-cut"), Visible = false };
        var shake = new Button
        {
            Text = Loc.GetString("wg-undercurrent-panel-shake"),
            ToolTip = Loc.GetString("wg-undercurrent-panel-shake-tip"),
        };
        _goAlong.OnPressed += _ => OnGoAlong?.Invoke();
        _cut.OnPressed += _ => OnCut?.Invoke();
        shake.OnPressed += _ => OnShake?.Invoke();

        box.AddChild(_who);
        box.AddChild(_urge);
        box.AddChild(_goAlong);
        box.AddChild(_thread);
        box.AddChild(_cut);
        box.AddChild(shake);
    }

    /// <summary>Shows what is active. Each line is plain text, already localized; null hides it.</summary>
    public void Set(string? who, string? urge, string? emote, string? thread)
    {
        if (who != _whoText)
        {
            _whoText = who;
            Show(_who, who);
        }

        if (urge != _urgeText)
        {
            _urgeText = urge;
            Show(_urge, urge);
            _goAlong.Visible = urge != null;
            _goAlong.ToolTip = emote == null ? null : Loc.GetString("wg-undercurrent-panel-go-along-tip", ("emote", emote));
        }

        if (thread != _threadText)
        {
            _threadText = thread;
            Show(_thread, thread);
            _cut.Visible = thread != null;
        }
    }

    private static void Show(RichTextLabel label, string? text)
    {
        label.Visible = text != null;
        if (text != null)
            label.SetMessage(FormattedMessage.FromUnformatted(text));
    }
}
