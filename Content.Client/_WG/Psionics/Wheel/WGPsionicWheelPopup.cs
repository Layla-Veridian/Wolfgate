using System.Numerics;
using Content.Shared._WG.Psionics;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client._WG.Psionics.Wheel;

/// <summary>
/// The wheel as it opens over the game: the page switch, the honeycomb, the readout of the cell under the pointer,
/// the strip about the psion, and the colour and settings corner.
/// </summary>
public sealed class WGPsionicWheelPopup : Popup
{
    [Dependency] private IPrototypeManager _proto = default!;

    private static readonly Color Panel = Color.FromHex("#05080dE6");
    private static readonly Color Muted = Color.FromHex("#8a9bb0");

    /// <summary>A pointer within this of where the wheel opened has not moved.</summary>
    private const float Slack = 10f;

    /// <summary>What an empty line of the readout holds. A label with no text has no height, and the readout must not change size.</summary>
    private const string Blank = " ";

    private readonly WGPsionicWheelSystem _system;
    private readonly WGPsionicWheelView _view = new();
    private readonly WGPsionicWheelCanvas _canvas;
    private readonly BoxContainer _switch;
    private readonly Button _powersPage;
    private readonly Button _undercurrentPage;
    private readonly Button _settingsButton;
    private readonly Label _name;
    private readonly Label _cost;
    private readonly RichTextLabel _description;
    private readonly Label _strip;
    private readonly WGPsionicWheelSettings _settings;
    private readonly PanelContainer _panel;
    private WGPsionicWheelCell? _shown;
    private string _shownKey = string.Empty;
    private Vector2 _openedAt;
    private bool _wandered;

    /// <summary>Whether the pointer has moved onto a cell off the centre since the wheel opened.</summary>
    public bool Wandered
    {
        get
        {
            Track();
            return _wandered;
        }
    }

    /// <summary>The cell under the pointer, if any.</summary>
    public WGPsionicWheelCell? HoveredCell => _canvas.Hovered;

    public WGPsionicWheelPopup(WGPsionicWheelSystem system)
    {
        IoCManager.InjectDependencies(this);
        _system = system;
        _canvas = new WGPsionicWheelCanvas(_view);
        _canvas.Pressed += OnPressed;
        _canvas.Missed += _system.Close;

        var group = new ButtonGroup();
        _powersPage = new Button { Text = Loc.GetString("wg-psionics-wheel-page-powers"), ToggleMode = true, Group = group };
        _undercurrentPage = new Button { Text = Loc.GetString("wg-psionics-wheel-page-undercurrent"), ToggleMode = true, Group = group };
        _powersPage.OnPressed += _ => SetPage(WGPsionicWheelPage.Powers);
        _undercurrentPage.OnPressed += _ => SetPage(WGPsionicWheelPage.Undercurrent);
        _switch = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            HorizontalAlignment = HAlignment.Center,
            HorizontalExpand = true,
            Children = { _powersPage, _undercurrentPage },
        };

        _settingsButton = new Button
        {
            Text = Loc.GetString("wg-psionics-wheel-settings"),
            ToolTip = Loc.GetString("wg-psionics-wheel-settings-tooltip"),
            ToggleMode = true,
            HorizontalAlignment = HAlignment.Right,
        };
        _settingsButton.OnToggled += args => ShowSettings(args.Pressed);

        var top = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Horizontal,
            Children = { _switch, _settingsButton },
        };

        var width = _canvas.MinSize.X;
        _name = new Label { Text = Blank, HorizontalAlignment = HAlignment.Center, FontColorOverride = WGPsionics.FleetBlue };
        _cost = new Label { Text = Blank, HorizontalAlignment = HAlignment.Center, FontColorOverride = Muted };
        _description = new RichTextLabel { HorizontalAlignment = HAlignment.Center, MaxWidth = width };
        _strip = new Label { HorizontalAlignment = HAlignment.Center, FontColorOverride = Muted, Margin = new Thickness(0, 4, 0, 0) };
        _settings = new WGPsionicWheelSettings(system) { Visible = false, MaxWidth = width };

        _panel = new PanelContainer
        {
            PanelOverride = new StyleBoxFlat { BackgroundColor = Panel, BorderColor = WGPsionics.FleetBlueDim, BorderThickness = new Thickness(1) },
            Children =
            {
                new BoxContainer
                {
                    Orientation = BoxContainer.LayoutOrientation.Vertical,
                    Margin = new Thickness(8),
                    Children = { top, _canvas, _name, _cost, _description, _strip, _settings },
                },
            },
        };
        AddChild(_panel);
    }

    /// <summary>Opens the wheel with its centre on the pointer.</summary>
    public void OpenOnCursor()
    {
        var root = UserInterfaceManager.GetRootForMouse();
        if (Parent != root.ModalRoot)
        {
            Orphan();
            root.ModalRoot.AddChild(this);
        }

        _wandered = false;
        _openedAt = UserInterfaceManager.MousePositionScaled.Position;
        _shown = null;
        _shownKey = string.Empty;
        _settingsButton.Pressed = false;
        _settings.Visible = false;
        Refresh();
        ReserveReadout();
        _panel.Measure(new Vector2(float.PositiveInfinity, float.PositiveInfinity));

        var size = _panel.DesiredSize;
        var above = 9f + _settingsButton.DesiredSize.Y;
        var centre = new Vector2(size.X / 2f, above + _canvas.MinSize.Y / 2f);
        Open(UIBox2.FromDimensions(UserInterfaceManager.MousePositionScaled.Position - centre, size));
        _canvas.Opened();
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        if (!Visible)
            return;

        Refresh();
        Track();
        UpdateReadout(_canvas.Hovered);
        _settings.Update(_view);
    }

    /// <summary>
    /// A wheel pushed in from the screen's edge opens with the pointer off its centre: only a pointer that has moved
    /// has wandered.
    /// </summary>
    private void Track()
    {
        if (_canvas.Hovered is { Ring: not WGPsionicWheelRing.Centre }
            && (UserInterfaceManager.MousePositionScaled.Position - _openedAt).LengthSquared() > Slack * Slack)
            _wandered = true;
    }

    /// <summary>
    /// Keeps the readout as tall as the psion's longest description. A wheel that grew with the text would, at the
    /// foot of the screen, slide under the pointer as it crossed from one cell to the next.
    /// </summary>
    private void ReserveReadout()
    {
        _description.MinHeight = 0f;
        var tallest = 0f;
        if (_view.Psion is { } psion)
        {
            var room = new Vector2(_canvas.MinSize.X, float.PositiveInfinity);
            foreach (var id in psion.Powers)
            {
                if (!_proto.TryIndex(id, out var power))
                    continue;

                _description.SetMessage(FormattedMessage.FromUnformatted(Loc.GetString(power.Description)));
                _description.Measure(room);
                tallest = Math.Max(tallest, _description.DesiredSize.Y);
            }
        }

        _description.SetMessage(FormattedMessage.FromUnformatted(string.Empty));
        _description.MinHeight = tallest;
    }

    private void Refresh()
    {
        _system.Refresh(_view);
        _switch.Visible = _view.HasUndercurrent;
        _powersPage.Pressed = _view.Page == WGPsionicWheelPage.Powers;
        _undercurrentPage.Pressed = _view.Page == WGPsionicWheelPage.Undercurrent;
        SetText(_strip, Strip());
    }

    private void SetPage(WGPsionicWheelPage page)
    {
        if (_system.Page == page)
            return;

        _system.Page = page;
        _canvas.Flipped();
        Refresh();
    }

    private void ShowSettings(bool show)
    {
        _settings.Visible = show;
        if (show)
            _settings.Opened(_view);
    }

    private void OnPressed(WGPsionicWheelCell cell)
    {
        if (cell.Power != null)
            _system.Choose(cell);
    }

    private void UpdateReadout(WGPsionicWheelCell? cell)
    {
        var name = string.Empty;
        var cost = string.Empty;
        var description = string.Empty;
        if (cell?.Power is { } power)
        {
            name = Loc.GetString(power.Name);
            cost = Cost(cell, power);
            description = Loc.GetString(power.Description);
        }
        else if (cell != null)
        {
            name = Loc.GetString("wg-psionics-wheel-unearned");
        }
        else if (_view.Hidden > 0)
        {
            cost = Loc.GetString("wg-psionics-wheel-hidden", ("count", _view.Hidden));
        }

        SetText(_name, name.Length == 0 ? Blank : name);
        SetText(_cost, cost.Length == 0 ? Blank : cost);
        var key = cell?.Power?.ID ?? string.Empty;
        if (cell == _shown && key == _shownKey)
            return;

        _shown = cell;
        _shownKey = key;
        _description.SetMessage(FormattedMessage.FromUnformatted(description));
    }

    private string Cost(WGPsionicWheelCell cell, WGPsionicPowerPrototype power)
    {
        string text;
        if (power.SpendsAll)
            text = Loc.GetString("wg-psionics-wheel-cost-all", ("cost", power.Cost));
        else if (power.SpendsAllOnSpot)
            text = Loc.GetString("wg-psionics-wheel-cost-all-spot", ("cost", power.Cost));
        else if (power.Cost <= 0)
            text = Loc.GetString("wg-psionics-wheel-cost-free");
        else
            text = Loc.GetString("wg-psionics-wheel-cost", ("cost", power.Cost));

        var pay = _view.Pay(power, out _, out var borrowed);
        if (pay == WGPsionicWheelPay.Short)
            text = Loc.GetString("wg-psionics-wheel-joined", ("first", text), ("second", Loc.GetString("wg-psionics-wheel-short")));
        else if (pay == WGPsionicWheelPay.Borrowed)
            text = Loc.GetString("wg-psionics-wheel-joined", ("first", text), ("second", Loc.GetString("wg-psionics-wheel-borrow", ("borrowed", borrowed))));

        if (cell.ActionComp?.Cooldown is { } cooldown && cooldown.End > _view.Now)
        {
            var seconds = (int) Math.Ceiling((cooldown.End - _view.Now).TotalSeconds);
            text = Loc.GetString("wg-psionics-wheel-joined", ("first", text), ("second", Loc.GetString("wg-psionics-wheel-cooldown", ("seconds", seconds))));
        }

        return text;
    }

    private string Strip()
    {
        if (_view.Psion is not { } psion)
            return string.Empty;

        var rank = psion.Rank <= 0
            ? Loc.GetString("wg-psionics-wheel-rank-latent")
            : Loc.GetString("wg-psionics-wheel-rank", ("rank", psion.Rank));

        var disciplines = Discipline(psion.Primary);
        if (psion.Secondary != null)
            disciplines = Loc.GetString("wg-psionics-wheel-disciplines", ("primary", disciplines), ("secondary", Discipline(psion.Secondary)));

        string state;
        if (psion.Chrome)
            state = Loc.GetString("wg-psionics-wheel-chrome");
        else if (psion.StilledUntil > _view.Now)
            state = Loc.GetString("wg-psionics-wheel-stilled");
        else
            state = Loc.GetString("wg-psionics-wheel-state", ("field", FieldWord(psion.Field)), ("quiet", QuietWord(psion.Quiet)));

        return Loc.GetString("wg-psionics-wheel-strip",
            ("rank", rank),
            ("disciplines", disciplines),
            ("state", state),
            ("trial", psion.TrialReady ? "yes" : "no"));
    }

    private string Discipline(ProtoId<WGPsionicDisciplinePrototype>? id)
    {
        if (id == null || !_proto.TryIndex(id.Value, out var discipline))
            return Loc.GetString("wg-psionics-wheel-no-discipline");

        return Loc.GetString(discipline.Name);
    }

    private static string FieldWord(float field)
    {
        return Loc.GetString(field switch
        {
            < 0.35f => "wg-psionics-wheel-field-faint",
            < 0.7f => "wg-psionics-wheel-field-weak",
            < 1.1f => "wg-psionics-wheel-field-steady",
            _ => "wg-psionics-wheel-field-strong",
        });
    }

    internal static string QuietWord(WGPsionicQuiet quiet)
    {
        return Loc.GetString(quiet switch
        {
            WGPsionicQuiet.Silent => "wg-psionics-wheel-quiet-silent",
            WGPsionicQuiet.Quiet => "wg-psionics-wheel-quiet-quiet",
            WGPsionicQuiet.Murmur => "wg-psionics-wheel-quiet-murmur",
            WGPsionicQuiet.Loud => "wg-psionics-wheel-quiet-loud",
            _ => "wg-psionics-wheel-quiet-dampened",
        });
    }

    private static void SetText(Label label, string text)
    {
        if (label.Text != text)
            label.Text = text;
    }
}
