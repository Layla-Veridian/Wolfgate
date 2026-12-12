using Content.Shared._WG.Traders;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Humanoid;

namespace Content.Server._WG.Traders;

/// <summary>
/// Topics, unlocks and memory: which options a customer is shown, and how the trader greets them.
/// </summary>
public sealed partial class TraderSystem
{
    [Dependency] private SharedHandsSystem _hands = default!;

    /// <summary>
    /// Picks the greeting for a customer: by species first, then a welcome back, then the usual.
    /// </summary>
    private string PickGreeting(Entity<TraderComponent> ent, TraderDialoguePrototype dialogue, EntityUid customer)
    {
        if (TryComp<HumanoidAppearanceComponent>(customer, out var humanoid)
            && dialogue.SpeciesGreetings.TryGetValue(humanoid.Species, out var bySpecies))
        {
            return Loc.GetString(bySpecies);
        }

        if (dialogue.ReturnGreeting is { } back && ent.Comp.Met.Contains(customer))
            return Loc.GetString(back);

        return Loc.GetString(dialogue.Greeting);
    }

    /// <summary>
    /// The options of the topic the customer is in, before any are hidden.
    /// </summary>
    private List<TraderDialogueOption> CurrentMenu(Entity<TraderComponent> ent, TraderDialoguePrototype dialogue)
    {
        return ent.Comp.MenuPath.Count == 0 ? dialogue.Options : ent.Comp.MenuPath[^1].Options;
    }

    /// <summary>
    /// What the customer can pick right now; a trailing null is the way back out of a topic.
    /// </summary>
    public List<TraderDialogueOption?> GetShownOptions(Entity<TraderComponent> ent, EntityUid customer)
    {
        var shown = new List<TraderDialogueOption?>();
        if (!_proto.TryIndex(ent.Comp.Dialogue, out var dialogue))
            return shown;

        List<EntityUid>? things = null;
        foreach (var option in CurrentMenu(ent, dialogue))
        {
            if (IsShown(ent, customer, option, ref things))
                shown.Add(option);
        }

        if (ent.Comp.MenuPath.Count > 0)
            shown.Add(null);

        return shown;
    }

    private bool IsShown(Entity<TraderComponent> ent, EntityUid customer, TraderDialogueOption option, ref List<EntityUid>? things)
    {
        if (option.Species.Count > 0 || option.NotSpecies.Count > 0)
        {
            TryComp<HumanoidAppearanceComponent>(customer, out var humanoid);
            var species = humanoid?.Species;

            if (option.Species.Count > 0 && (species == null || !option.Species.Contains(species.Value)))
                return false;

            if (species != null && option.NotSpecies.Contains(species.Value))
                return false;
        }

        if (option.AfterHeard.Count > 0)
        {
            if (!ent.Comp.Heard.TryGetValue(customer, out var heard))
                return false;

            foreach (var id in option.AfterHeard)
            {
                if (!heard.Contains(id))
                    return false;
            }
        }

        if (option.Showing is { } showing)
        {
            things ??= GetShownThings(ent, customer);
            var found = false;
            foreach (var thing in things)
            {
                if (!_whitelist.IsValid(showing, thing))
                    continue;

                found = true;
                break;
            }

            if (!found)
                return false;
        }

        return true;
    }

    /// <summary>
    /// Everything the customer could be showing the trader: what is in their hands and in the barter zone.
    /// </summary>
    private List<EntityUid> GetShownThings(Entity<TraderComponent> ent, EntityUid customer)
    {
        var things = GetZoneItems(ent);
        foreach (var held in _hands.EnumerateHeld(customer))
            things.Add(held);

        return things;
    }

    /// <summary>
    /// Whether this customer has heard the option before.
    /// </summary>
    public bool HasHeard(Entity<TraderComponent> ent, EntityUid customer, TraderDialogueOption option)
    {
        return option.Id != null && ent.Comp.Heard.TryGetValue(customer, out var heard) && heard.Contains(option.Id);
    }

    private void MarkHeard(Entity<TraderComponent> ent, EntityUid customer, TraderDialogueOption option)
    {
        if (option.Id == null)
            return;

        if (!ent.Comp.Heard.TryGetValue(customer, out var heard))
        {
            heard = new HashSet<string>();
            ent.Comp.Heard[customer] = heard;
        }

        heard.Add(option.Id);
    }

    /// <summary>
    /// Redraws the menu if what the customer may pick has changed, such as something put in their hands.
    /// </summary>
    private void RefreshMenu(Entity<TraderComponent> ent, EntityUid customer)
    {
        if (ent.Comp.Confirming || ent.Comp.TextPrompt != null || ent.Comp.ReplyAt != null)
            return;

        var shown = GetShownOptions(ent, customer);
        if (shown.Count == ent.Comp.ShownOptions.Count)
        {
            var same = true;
            for (var i = 0; i < shown.Count; i++)
            {
                if (ReferenceEquals(shown[i], ent.Comp.ShownOptions[i]))
                    continue;

                same = false;
                break;
            }

            if (same)
                return;
        }

        UpdateDialogueState(ent);
    }

    /// <summary>
    /// Leaves the current topic for the one around it.
    /// </summary>
    private void LeaveTopic(Entity<TraderComponent> ent)
    {
        if (ent.Comp.MenuPath.Count > 0)
            ent.Comp.MenuPath.RemoveAt(ent.Comp.MenuPath.Count - 1);

        UpdateDialogueState(ent);
    }

    /// <summary>
    /// Opens a lore book page on the customer's screen.
    /// </summary>
    private bool TryOpenLore(Entity<TraderComponent> ent, EntityUid customer, string? entry)
    {
        if (string.IsNullOrEmpty(entry))
            return false;

        _ui.ServerSendUiMessage(ent.Owner, TraderUiKey.Dialogue, new TraderOpenLoreMessage(entry), customer);
        return true;
    }
}
