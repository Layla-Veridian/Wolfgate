using System.Numerics;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Progression;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._WG.Psionics.Progression;

/// <summary>The choice of a discipline: read them all, pick one, then say so again. It is not undone.</summary>
public sealed partial class WGPsionicChoiceWindow : DefaultWindow
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IEntityManager _entMan = default!;

    /// <summary>Raised with the discipline the psion has settled on.</summary>
    public event Action<string>? OnChosen;

    private readonly RichTextLabel _intro;
    private readonly BoxContainer _list;
    private readonly RichTextLabel _about;
    private readonly Button _confirm;
    private readonly ButtonGroup _group = new();
    private string? _picked;

    public WGPsionicChoiceWindow()
    {
        IoCManager.InjectDependencies(this);
        Title = Loc.GetString("wg-psionics-choice-title");
        MinSize = new Vector2(520, 460);

        var box = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            SeparationOverride = 8,
            Margin = new Thickness(8),
        };
        // A width to wrap at: a window opens as wide as its longest line.
        _intro = new RichTextLabel { MaxWidth = 620 };
        box.AddChild(_intro);
        _list = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 4 };
        box.AddChild(_list);
        _about = new RichTextLabel { VerticalExpand = true, MaxWidth = 620 };
        box.AddChild(_about);
        _confirm = new Button { Disabled = true, Text = Loc.GetString("wg-psionics-choice-confirm-none") };
        _confirm.OnPressed += _ =>
        {
            if (_picked != null)
                OnChosen?.Invoke(_picked);
        };
        box.AddChild(_confirm);
        Contents.AddChild(box);
    }

    public void Set(WGPsionicChoiceState state)
    {
        _intro.SetMessage(FormattedMessage.FromMarkupPermissive(
            Loc.GetString(state.Secondary ? "wg-psionics-choice-intro-secondary" : "wg-psionics-choice-intro-primary"), out _));
        _list.RemoveAllChildren();
        _picked = null;
        _about.SetMessage(new FormattedMessage());
        _confirm.Disabled = true;
        _confirm.Text = Loc.GetString("wg-psionics-choice-confirm-none");

        var sprites = _entMan.System<SpriteSystem>();
        foreach (var id in state.Disciplines)
        {
            if (!_proto.TryIndex<WGPsionicDisciplinePrototype>(id, out var discipline))
                continue;

            var name = Loc.GetString(discipline.Name);
            var button = new Button { ToggleMode = true, Group = _group, HorizontalExpand = true };
            var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 8 };
            if (discipline.Icon != null)
            {
                row.AddChild(new TextureRect
                {
                    Texture = sprites.Frame0(discipline.Icon),
                    TextureScale = new Vector2(1.5f, 1.5f),
                    VerticalAlignment = VAlignment.Center,
                });
            }

            row.AddChild(new Label { Text = name, VerticalAlignment = VAlignment.Center });
            button.AddChild(row);
            button.OnPressed += pressed =>
            {
                _picked = id;
                _about.SetMessage(FormattedMessage.FromMarkupPermissive(
                    Loc.GetString("wg-psionics-choice-about", ("name", name), ("description", Loc.GetString(discipline.Description))), out _));
                _confirm.Disabled = false;
                _confirm.Text = Loc.GetString("wg-psionics-choice-confirm", ("name", name));
            };
            _list.AddChild(button);
        }
    }
}
