using System.Numerics;
using Content.Client._WG.Psionics.Undertow;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Perception;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client._WG.Psionics.Wheel;

/// <summary>A normal Wolfgate window so the standard pop-out control can host it on a second display.</summary>
public sealed class WGEsperWindow : DefaultWindow
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IEntityManager _entities = default!;

    private readonly WGPsionicWheelSystem _system;
    private readonly WGPsionicLookSystem _look;
    private readonly WGPsionicWheelSettings _colour;
    private readonly WGPsionicWheelView _view = new();
    private readonly Label _state = new();
    private readonly Label _air = new();
    private readonly Label _body = new();
    private readonly Label _reading = new();
    private readonly Label _rank = new();
    private readonly Label _growth = new();
    private readonly Label _disciplines = new();
    private readonly BoxContainer _powers = Column();
    private readonly BoxContainer _field = Column();
    private readonly BoxContainer _profile = Column();
    private readonly BoxContainer _setup = Column();
    private readonly BoxContainer _list = Column();
    private readonly Label _assignment = new();
    private readonly Button[] _slots = new Button[4];
    private readonly List<string> _known = new();
    private int _slot;
    private float _refresh;

    public WGEsperWindow(WGPsionicWheelSystem system)
    {
        IoCManager.InjectDependencies(this);
        _system = system;
        _look = _entities.System<WGPsionicLookSystem>();
        _colour = new WGPsionicWheelSettings(system);
        Title = Loc.GetString("wg-field-title");
        MinSize = new Vector2(490, 510);
        SetSize = new Vector2(540, 600);
        Resizable = true;

        var stack = Column();
        stack.Margin = new Thickness(10);
        stack.AddChild(_state);
        var tabs = Row();
        var group = new ButtonGroup();
        foreach (var (label, page) in new[]
        {
            ("wg-field-tab-sense", _field), ("wg-field-tab-powers", _powers),
            ("wg-field-tab-growth", _profile), ("wg-field-tab-settings", _setup),
        })
        {
            page.Visible = page == _field;
            var button = new Button
            {
                Text = Loc.GetString(label), ToggleMode = true, Group = group,
                Pressed = page.Visible, HorizontalExpand = true,
            };
            button.OnPressed += _ =>
            {
                _field.Visible = page == _field;
                _powers.Visible = page == _powers;
                _profile.Visible = page == _profile;
                _setup.Visible = page == _setup;
                _refresh = 0;
            };
            tabs.AddChild(button);
        }

        stack.AddChild(tabs);
        var body = Column();
        body.AddChild(_field);
        body.AddChild(_powers);
        body.AddChild(_profile);
        body.AddChild(_setup);
        stack.AddChild(new ScrollContainer { VerticalExpand = true, Children = { body } });
        Contents.AddChild(stack);

        var modes = Row();
        var filters = new ButtonGroup();
        foreach (var (key, band) in new[]
        {
            ("wg-field-all", WGFieldBand.All), ("wg-field-power", WGFieldBand.Power),
            ("wg-field-heat", WGFieldBand.Heat), ("wg-field-coil", WGFieldBand.Magnetic),
            ("wg-field-damage", WGFieldBand.Damage | WGFieldBand.Critical),
            ("wg-field-motion", WGFieldBand.Vibration),
        })
        {
            var select = new Button
            {
                Text = Loc.GetString(key), ToggleMode = true, Group = filters,
                HorizontalExpand = true, Pressed = _look.Band == band,
            };
            select.OnPressed += _ => _look.Band = band;
            modes.AddChild(select);
        }

        _field.AddChild(Click("wg-field-look", () => _system.Activate("WGPsionicLook")));
        _field.AddChild(new Scope(_look) { MinSize = new Vector2(360, 220), HorizontalExpand = true });
        _field.AddChild(modes);
        _field.AddChild(_air);
        _field.AddChild(_body);
        _field.AddChild(_reading);
        _field.AddChild(Help("wg-field-legend"));

        _powers.AddChild(Help("wg-field-bind-help"));
        var shortcuts = Row();
        var slots = new ButtonGroup();
        for (var i = 0; i < _slots.Length; i++)
        {
            var index = i;
            var button = new Button { ToggleMode = true, Group = slots, Pressed = i == 0, HorizontalExpand = true };
            button.OnPressed += _ => { _slot = index; _refresh = 0; };
            shortcuts.AddChild(button);
            _slots[i] = button;
        }
        shortcuts.AddChild(Click("wg-field-clear", () => _system.Assign(_slot, string.Empty)));
        _powers.AddChild(shortcuts);
        _powers.AddChild(_assignment);
        _powers.AddChild(_list);
        _profile.AddChild(_rank);
        _profile.AddChild(_disciplines);
        _profile.AddChild(_growth);
        _profile.AddChild(Help("wg-field-grow-help"));
        _setup.AddChild(Preference("wg-field-context", WGPsionicsCVars.ContextWheel));
        _setup.AddChild(Preference("wg-field-quick", WGPsionicsCVars.QuickItems));
        _setup.AddChild(_colour);
    }

    private static BoxContainer Column() => new()
    {
        Orientation = BoxContainer.LayoutOrientation.Vertical,
        SeparationOverride = 6,
        HorizontalExpand = true,
    };

    private static BoxContainer Row() => new()
    {
        Orientation = BoxContainer.LayoutOrientation.Horizontal,
        SeparationOverride = 4,
        HorizontalExpand = true,
    };

    private static Button Click(string id, Action action)
    {
        var button = new Button { Text = Loc.GetString(id) };
        button.OnPressed += _ => action();
        return button;
    }

    private static RichTextLabel Help(string key)
    {
        var hint = new RichTextLabel { MaxWidth = 420 };
        hint.SetMessage(FormattedMessage.FromMarkupPermissive(Loc.GetString(key), out _));
        return hint;
    }

    private CheckBox Preference(string key, CVarDef<bool> variable)
    {
        var box = new CheckBox { Text = Loc.GetString(key), Pressed = _cfg.GetCVar(variable) };
        box.OnToggled += args =>
        {
            _cfg.SetCVar(variable, args.Pressed);
            _cfg.SaveToFile();
        };
        return box;
    }

    internal void ShowCurrent()
    {
        _view.Psion = _system.LocalPsion();
        _colour.Opened(_view);
        _known.Clear();
        _refresh = 0;
        RefreshReadings();
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);
        if (!IsOpen)
            return;
        _colour.Update(_view);
        _refresh -= args.DeltaSeconds;
        if (_refresh <= 0)
        {
            _refresh = 0.25f;
            RefreshReadings();
        }
    }

    private void RefreshReadings()
    {
        if (_system.LocalPsion() is not { } psion)
            return;

        _view.Psion = psion;
        _state.Text = Loc.GetString("wg-field-state", ("holds", psion.Holds),
            ("max", WGPsionicHolds.Capacity(psion.PrimaryDepth)), ("debt", psion.Debt),
            ("quiet", WGPsionicWheelPopup.QuietWord(psion.Quiet)), ("field", MathF.Round(psion.Field, 2)));
        _state.FontColorOverride = psion.Colour;
        if (_look.Sample is { } s)
        {
            _air.Text = Loc.GetString("wg-field-air", ("pressure", Value(s.Pressure)), ("heat", Value(s.AirCelsius)),
                ("noise", s.Airborne), ("total", s.Interference));
            _body.Text = Loc.GetString("wg-field-body", ("pain", Value(s.Pain)), ("rad", Value(s.Radiation)),
                ("radio", Loc.GetString(s.Radio ? "wg-field-pulse" : "wg-field-idle")));
            _reading.Text = Loc.GetString(s.Sheltered ? "wg-field-sheltered" : "wg-field-visible", ("count", s.Contacts.Count));
        }
        else
        {
            _air.Text = Loc.GetString(_look.Looking ? "wg-field-wait" : "wg-field-off");
            _body.Text = _reading.Text = string.Empty;
        }

        _rank.Text = Loc.GetString("wg-field-rank", ("rank", psion.Rank), ("experience", MathF.Round(psion.Experience, 1)));
        _disciplines.Text = Loc.GetString("wg-field-depth", ("first", Discipline(psion.Primary)), ("a", psion.PrimaryDepth),
            ("second", Discipline(psion.Secondary)), ("b", psion.SecondaryDepth));
        _growth.Text = Loc.GetString(psion.Rank >= WGPsionicRanks.Max ? "wg-field-max" :
            psion.TrialReady ? "wg-field-ready" : "wg-field-growing");

        if (!_powers.Visible)
            return;
        for (var i = 0; i < _slots.Length; i++)
            _slots[i].Text = Loc.GetString("wg-field-slot", ("index", i + 1), ("key", _system.Binding(i)));
        var assigned = _system.Shortcut(_slot);
        _assignment.Text = Loc.GetString("wg-field-bound", ("index", _slot + 1),
            ("name", assigned.Length > 0 && psion.Powers.Contains(assigned) && _proto.TryIndex<WGPsionicPowerPrototype>(assigned, out var power)
                ? Loc.GetString(power.Name) : Loc.GetString("wg-field-none")));

        var changed = psion.Powers.Count != _known.Count;
        for (var i = 0; !changed && i < _known.Count; i++)
            changed = psion.Powers[i].Id != _known[i];
        if (changed)
            Rebuild(psion);
    }

    private static string Value(int? n) => n?.ToString() ?? Loc.GetString("wg-field-none");

    private string Discipline(ProtoId<WGPsionicDisciplinePrototype>? id) =>
        id is { } key && _proto.TryIndex(key, out var discipline)
            ? Loc.GetString(discipline.Name) : Loc.GetString("wg-psionics-wheel-no-discipline");

    private void Rebuild(WGPsionComponent psion)
    {
        _known.Clear();
        _list.RemoveAllChildren();
        foreach (var id in psion.Powers)
        {
            _known.Add(id.Id);
            if (!_proto.TryIndex(id, out var p) || p.Page == WGPsionicPage.Undercurrent && psion.UndercurrentBarred)
                continue;

            var row = Row();
            var show = new CheckBox { Text = Loc.GetString("wg-field-wheel"), Pressed = _system.ShowOnWheel(p.ID) };
            show.OnToggled += _ => _system.ToggleWheelPower(p.ID);
            var use = new Button
            {
                Text = Loc.GetString(p.Name), ToolTip = Loc.GetString(p.Description), HorizontalExpand = true,
            };
            use.OnPressed += _ => _system.Activate(p.ID);
            row.AddChild(use);
            row.AddChild(new Label { Text = Loc.GetString("wg-field-cost", ("cost", p.Cost)) });
            row.AddChild(Click("wg-field-assign", () => _system.Assign(_slot, p.ID)));
            row.AddChild(show);
            _list.AddChild(row);
        }
    }

    /// <summary>Map north is up. Marks follow the world overlay's filter and contact lifetime.</summary>
    private sealed class Scope(WGPsionicLookSystem look) : Control
    {
        protected override void Draw(DrawingHandleScreen handle)
        {
            var centre = PixelSize / 2f;
            var radius = MathF.Min(centre.X, centre.Y) - 8f;
            if (radius <= 0)
                return;
            var grid = WGPsionics.FleetBlueDim;
            handle.DrawRect(UIBox2.FromDimensions(Vector2.Zero, PixelSize), Color.FromHex("#0A1421"));
            for (var i = 1; i <= 3; i++)
                handle.DrawCircle(centre, radius * i / 3, grid, false);
            handle.DrawLine(centre - Vector2.UnitX * radius, centre + Vector2.UnitX * radius, grid);
            handle.DrawLine(centre - Vector2.UnitY * radius, centre + Vector2.UnitY * radius, grid);
            handle.DrawCircle(centre, 4, WGPsionics.FleetBlue, false);
            if (look.Sample is not { } sample)
                return;
            foreach (var mark in sample.Contacts)
            {
                if (!look.Locate(mark, out _, out var rel))
                    continue;
                var point = centre + new Vector2(rel.X, -rel.Y) * (radius / WGPerception.Radius);
                var band = mark.Bands & look.Band;
                var tint = WGPsionicLookSystem.Tint(band);
                handle.DrawCircle(point, 4, tint);
                if ((band & WGFieldBand.Critical) != 0)
                    handle.DrawCircle(point, 7, tint, false);
            }
        }
    }
}
