using Content.Server._WG.Psionics.Null;
using Content.Server.Administration;
using Content.Server.EUI;
using Content.Shared._WG.Psionics.Null;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._WG.Psionics.Commands;

/// <summary>Opens Null's panel: every psion, her switches and numbers, her voice.</summary>
[AdminCommand(AdminFlags.Fun)]
[AdminCommand(AdminFlags.Event)]
public sealed partial class WGNullPanelCommand : LocalizedEntityCommands
{
    [Dependency] private EuiManager _eui = default!;
    [Dependency] private WGNullSystem _null = default!;

    public override string Command => WGNullCommands.Panel;

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (shell.Player is not { } player)
        {
            shell.WriteError(Loc.GetString("shell-cannot-run-command-from-server"));
            return;
        }

        _eui.OpenEui(new WGNullEui(_null), player);
    }
}
