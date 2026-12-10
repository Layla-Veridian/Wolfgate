using Content.Shared.Actions;

namespace Content.Client.UserInterface.Systems.Actions;

/// <summary>Lets the psionic wheel use an action the way its hotbar slot does.</summary>
public sealed partial class ActionUIController
{
    /// <summary>
    /// Uses an action as a click on its hotbar slot would: at once, or by aiming it first. Choosing the one already
    /// being aimed stops aiming.
    /// </summary>
    public void WGPsionicsUse(EntityUid actionId)
    {
        if (_actionsSystem == null || !_actionsSystem.TryGetActionData(actionId, out var action))
            return;

        if (action is BaseTargetActionComponent target)
            ToggleTargeting(actionId, target);
        else
            _actionsSystem.TriggerAction(actionId, action);
    }
}
