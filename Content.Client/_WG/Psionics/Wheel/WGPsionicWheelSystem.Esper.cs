using Content.Client.UserInterface.Systems.Actions;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Kinesis;
using Content.Shared._WG.Psionics.Perception;
using Content.Shared._WG.Psionics.Wheel;
using Content.Shared.Item;
using Content.Shared.Mobs.Components;
using Content.Client.Power.Components;
using Robust.Client.Input;
using Robust.Shared.Input;
using Robust.Shared.Input.Binding;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Components;

namespace Content.Client._WG.Psionics.Wheel;

public sealed partial class WGPsionicWheelSystem
{
    [Dependency] private IInputManager _input = default!;

    private static readonly BoundKeyFunction[] Keys =
    {
        WGPsionicWheelKeys.WGEsperOne, WGPsionicWheelKeys.WGEsperTwo,
        WGPsionicWheelKeys.WGEsperThree, WGPsionicWheelKeys.WGEsperFour,
    };

    private readonly string[] _shortcuts = new string[Keys.Length];
    private readonly HashSet<string> _hidden = new();
    private WGEsperWindow? _panel;
    private EntityUid? _owner;
    private EntityUid? _cursorTarget;
    private WGCursorKind _context;

    private void InitializeEsper()
    {
        SubscribeNetworkEvent<WGOpenEsperEvent>(OnPanel);
        var saved = _cfg.GetCVar(WGPsionicsCVars.Shortcuts).Split(',');
        Array.Fill(_shortcuts, string.Empty);
        Array.Copy(saved, _shortcuts, Math.Min(saved.Length, Keys.Length));
        foreach (var id in _cfg.GetCVar(WGPsionicsCVars.HiddenPowers).Split(','))
        {
            if (id.Length > 0)
                _hidden.Add(id);
        }

        var builder = CommandBinds.Builder
            .Bind(WGPsionicWheelKeys.WGOpenPsionicWheel,
                new PointerInputCmdHandler(OnWheelKey, ignoreUp: false, outsidePrediction: true));
        for (var i = 0; i < Keys.Length; i++)
        {
            var slot = i;
            builder.Bind(Keys[i], new PointerInputCmdHandler((in PointerInputCmdHandler.PointerInputCmdArgs args) =>
            {
                if (args.State != BoundKeyState.Down || IsOpen || !Awake())
                    return false;

                return _mind.Reflex(slot) || Activate(_shortcuts[slot], args.EntityUid);
            }, outsidePrediction: true));
        }

        builder.Register<WGPsionicWheelSystem>();
    }

    private bool OnWheelKey(in PointerInputCmdHandler.PointerInputCmdArgs args)
    {
        if (!Awake())
            return false;
        if (args.State == BoundKeyState.Down)
            KeyDown(args.EntityUid);
        else
            KeyUp();
        return true;
    }

    private void OnPanel(WGOpenEsperEvent ev)
    {
        if (!Awake())
            return;
        if (_panel is { IsOpen: true })
        {
            _panel.Close();
            return;
        }

        Close();
        if (_mind.Plain && !_mind.Inside || !_mind.Toggle())
            OpenPlain();
    }

    /// <summary>Opens the window: everything the closed-eye view does, as a plain list.</summary>
    internal void OpenPlain()
    {
        _owner = _player.LocalEntity;
        _panel ??= new WGEsperWindow(this);
        _panel.ShowCurrent();
        _panel.OpenCenteredAt(new System.Numerics.Vector2(0.81f, 0.5f));
    }

    internal string Shortcut(int slot) => _shortcuts[slot];
    /// <summary>The key a shortcut is on, or null while it has none.</summary>
    internal string? Binding(int slot) =>
        _input.TryGetKeyBinding(Keys[slot], out _) ? _input.GetKeyFunctionButtonString(Keys[slot]) : null;
    internal bool ShowOnWheel(string id) => !_hidden.Contains(id);

    internal void Assign(int slot, string id)
    {
        if (id.Length > 0)
        {
            var previous = Array.IndexOf(_shortcuts, id);
            if (previous >= 0)
                _shortcuts[previous] = _shortcuts[slot];
        }

        _shortcuts[slot] = id;
        _cfg.SetCVar(WGPsionicsCVars.Shortcuts, string.Join(",", _shortcuts));
        _cfg.SaveToFile();
    }

    internal void ToggleWheelPower(string id)
    {
        if (!_hidden.Remove(id))
            _hidden.Add(id);
        _cfg.SetCVar(WGPsionicsCVars.HiddenPowers, string.Join(",", _hidden));
        _cfg.SaveToFile();
    }

    private WGCursorKind Classify(EntityUid? candidate)
    {
        if (candidate is not { Valid: true } uid || !TryComp(uid, out TransformComponent? xform))
            return WGCursorKind.Empty;
        if (HasComp<MobStateComponent>(uid))
            return WGCursorKind.Person;
        if (HasComp<ApcPowerReceiverComponent>(uid))
            return WGCursorKind.Machine;
        if (xform.Anchored)
            return WGCursorKind.Structure;
        return TryComp<PhysicsComponent>(uid, out var body) && body.BodyType == BodyType.Dynamic
            ? WGCursorKind.Loose : WGCursorKind.Empty;
    }

    /// <summary>Resolve the currently granted action each time. A saved shortcut never grants a power.</summary>
    internal bool Activate(string id, EntityUid? original = null)
    {
        if (id.Length == 0 || !Awake() || LocalPsion() is not { } psion)
            return false;

        foreach (var granted in psion.Powers)
        {
            if (granted.Id != id || !_proto.TryIndex(granted, out var power)
                || power.Page == WGPsionicPage.Undercurrent && psion.UndercurrentBarred)
                continue;

            foreach (var (action, _) in _actions.GetClientActions())
            {
                if (MetaData(action).EntityPrototype?.ID != power.Action.Id)
                    continue;

                EntityUid? item = null;
                if (_cfg.GetCVar(WGPsionicsCVars.QuickItems) && original is { Valid: true } target
                    && WGPerception.QuickItem(power, Classify(target), psion.OverdrawArmed, psion.Holds)
                    && HasComp<ItemComponent>(target) && _player.LocalEntity is { } owner
                    && !HasComp<WGPsionicGripperComponent>(owner))
                    item = target;

                _ui.GetUIController<ActionUIController>().WGPsionicsUse(action, item);
                return true;
            }
        }

        return false;
    }
}
