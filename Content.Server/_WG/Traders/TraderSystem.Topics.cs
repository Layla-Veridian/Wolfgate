using System.Linq;
using Content.Shared._WG.RaceSkrell.Study;
using Content.Shared._WG.Traders;
using Content.Shared.Hands.EntitySystems;
using Robust.Shared.Player;

namespace Content.Server._WG.Traders;

/// <summary>
/// Topics, unlocks and memory: which options a customer is shown, and what the trader remembers of them.
/// </summary>
public sealed partial class TraderSystem
{
    [Dependency] private SharedHandsSystem _hands = default!;

    /// <summary>
    /// The usual greeting, or the one for somebody the trader has already spoken with this round.
    /// </summary>
    private string PickGreeting(Entity<TraderComponent> ent, TraderDialoguePrototype dialogue, EntityUid customer)
    {
        return Loc.GetString(dialogue.ReturnGreeting is { } back && ent.Comp.Heard.ContainsKey(customer) ? back : dialogue.Greeting);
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
        var menu = ent.Comp.MenuPath.Count == 0 ? dialogue.Options : ent.Comp.MenuPath[^1].Options;
        foreach (var option in menu)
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
        var heard = ent.Comp.Heard.GetValueOrDefault(customer);
        if (option.AfterCount > (heard?.Count ?? 0))
            return false;

        foreach (var id in option.AfterHeard)
        {
            if (heard?.Contains(id) != true)
                return false;
        }

        if (option.Showing is not { } showing)
            return true;

        things ??= GetShownThings(ent, customer);
        foreach (var thing in things)
        {
            if (_whitelist.IsValid(showing, thing) && !_whitelist.IsWhitelistPass(option.NotShowing, thing))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Everything the customer could be showing the trader: what is in their hands and in the barter zone.
    /// </summary>
    private List<EntityUid> GetShownThings(Entity<TraderComponent> ent, EntityUid customer)
    {
        var things = GetZoneItems(ent);
        things.AddRange(_hands.EnumerateHeld(customer));
        return things;
    }

    /// <summary>
    /// Whether this customer has heard the option before.
    /// </summary>
    public bool HasHeard(Entity<TraderComponent> ent, EntityUid customer, TraderDialogueOption option)
    {
        return option.Id != null && ent.Comp.Heard.TryGetValue(customer, out var heard) && heard.Contains(option.Id);
    }

    /// <summary>
    /// Redraws the menu if what the customer may pick has changed, such as something put in their hands.
    /// </summary>
    private void RefreshMenu(Entity<TraderComponent> ent, EntityUid customer)
    {
        if (ent.Comp.Confirming || ent.Comp.TextPrompt != null || ent.Comp.ReplyAt != null)
            return;

        if (!GetShownOptions(ent, customer).SequenceEqual(ent.Comp.ShownOptions))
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
    private bool TryOpenLore(EntityUid customer, string? entry)
    {
        if (string.IsNullOrEmpty(entry) || !TryComp<ActorComponent>(customer, out var actor))
            return false;

        RaiseNetworkEvent(new WGOpenLoreEvent(entry), actor.PlayerSession.Channel);
        return true;
    }
}
