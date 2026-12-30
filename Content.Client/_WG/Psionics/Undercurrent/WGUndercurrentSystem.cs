using System.Numerics;
using Content.Client.UserInterface.Controls;
using Content.Client.UserInterface.Systems.Actions.Widgets;
using Content.Shared._WG.Psionics.Undercurrent;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._WG.Psionics.Undercurrent;

/// <summary>
/// What the Undercurrent shows the person it reaches: colour at the edge of their sight, and a small panel that names
/// who is reaching and holds the way out.
/// </summary>
public sealed partial class WGUndercurrentSystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlays = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IUserInterfaceManager _ui = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    /// <summary>Between the panel and the edge of the view or the action buttons.</summary>
    private const float Gap = 12f;

    private WGUndercurrentOverlay _overlay = default!;
    private WGUndercurrentPanel? _panel;
    private readonly List<UIBox2> _buttons = new();

    public override void Initialize()
    {
        base.Initialize();
        _overlay = new WGUndercurrentOverlay();
        _overlays.AddOverlay(_overlay);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlays.RemoveOverlay(_overlay);
        _panel?.Orphan();
        _panel = null;
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);
        var now = _timing.CurTime;
        if (_player.LocalEntity is not { } local
            || !TryComp<WGUndercurrentComponent>(local, out var under)
            || !under.Active(now))
        {
            if (_panel != null)
                _panel.Visible = false;

            return;
        }

        string? who = null;
        if (under.Reaching.Count > 0)
        {
            who = Loc.GetString("wg-undercurrent-panel-reaching",
                ("names", string.Join(", ", under.Reaching)),
                ("count", under.Reaching.Count));
        }

        string? urge = null;
        string? emote = null;
        if (under.Urge is { } id && now < under.UrgeUntil && _proto.TryIndex(id, out var option))
        {
            urge = Loc.GetString(option.Line, ("psion", under.UrgeFrom));
            if (option.Emote is { } line)
                emote = Loc.GetString(line, ("psion", under.UrgeFrom));
        }

        var thread = now < under.ThreadUntil
            ? Loc.GetString("wg-undercurrent-panel-thread", ("name", under.ThreadName))
            : null;

        var panel = EnsurePanel();
        panel.Visible = true;
        panel.Set(who, urge, emote, thread);
        Position(panel);
    }

    /// <summary>At the middle of the game view's left side, clear of the action buttons.</summary>
    private void Position(WGUndercurrentPanel panel)
    {
        var root = _ui.PopupRoot;
        var area = UIBox2.FromDimensions(Vector2.Zero, root.Size);
        if (_ui.ActiveScreen?.GetWidget<MainViewport>() is { Visible: true, Width: > 0, Height: > 0 } viewport)
            area = UIBox2.FromDimensions(viewport.GlobalPosition - root.GlobalPosition, viewport.Size);

        // Not the whole bar: it keeps a column for an empty slot.
        _buttons.Clear();
        if (_ui.GetActiveUIWidgetOrNull<ActionsBar>() is { Visible: true } bar)
        {
            foreach (var button in bar.ActionsContainer.GetButtons())
            {
                if (button.ActionId != null)
                    _buttons.Add(UIBox2.FromDimensions(button.GlobalPosition - root.GlobalPosition, button.Size));
            }
        }

        _buttons.Sort(static (a, b) => a.Left.CompareTo(b.Left));
        LayoutContainer.SetPosition(panel, WGPsionicScreen.LeftOf(area, panel.DesiredSize, _buttons, Gap));
    }

    private WGUndercurrentPanel EnsurePanel()
    {
        if (_panel is { Disposed: false })
            return _panel;

        _panel = new WGUndercurrentPanel();
        _panel.OnShake += () => RaiseNetworkEvent(new WGUndercurrentShakeOffEvent());
        _panel.OnGoAlong += () => RaiseNetworkEvent(new WGUndercurrentGoAlongEvent());
        _panel.OnCut += () => RaiseNetworkEvent(new WGUndercurrentCutThreadEvent());
        _ui.PopupRoot.AddChild(_panel);
        return _panel;
    }
}
