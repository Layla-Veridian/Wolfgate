using System.Numerics;
using Content.Server._WG.Psionics.Progression;
using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;
using Robust.Shared.Map;

namespace Content.Server._WG.Psionics.Scout;

/// <summary>Holds the fleet's scout from the console: summon, dismiss, send, pass it under a shrine, release and find it.</summary>
[AdminCommand(AdminFlags.Fun)]
[AdminCommand(AdminFlags.Event)]
public sealed partial class WGScoutCommand : LocalizedEntityCommands
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private WGPsionicScoutSystem _scout = default!;
    [Dependency] private WGPsionicShrineSystem _shrines = default!;

    public override string Command => "wg_scout";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length < 1)
        {
            shell.WriteLine(Help);
            return;
        }

        var verb = args[0].ToLowerInvariant();
        var hasPoint = args.Length >= 3 && float.TryParse(args[1], out _) && float.TryParse(args[2], out _);
        var mapArg = hasPoint ? 3 : 1;
        if (!TryMap(shell, args.Length > mapArg ? args[mapArg] : null, out var map, out var here))
        {
            shell.WriteError(Loc.GetString("cmd-wg_scout-no-map"));
            return;
        }

        var point = hasPoint ? new Vector2(float.Parse(args[1]), float.Parse(args[2])) : here;
        switch (verb)
        {
            case "summon":
                _scout.Summon(new MapCoordinates(point, map));
                shell.WriteLine(Loc.GetString("cmd-wg_scout-summoned", ("x", (int) point.X), ("y", (int) point.Y), ("map", map.ToString())));
                return;
            case "dismiss":
                _scout.Dismiss(map);
                shell.WriteLine(Loc.GetString("cmd-wg_scout-dismissed", ("map", map.ToString())));
                return;
            case "goto" when hasPoint:
                if (!Exists(shell, map))
                    return;

                _scout.SendTo(map, point);
                shell.WriteLine(Loc.GetString("cmd-wg_scout-sent", ("x", (int) point.X), ("y", (int) point.Y)));
                return;
            case "under":
                if (_shrines.NearestTo(new MapCoordinates(point, map)) is not { } shrine)
                {
                    shell.WriteError(Loc.GetString("cmd-wg_scout-no-shrine", ("map", map.ToString())));
                    return;
                }

                var place = _transform.GetMapCoordinates(shrine);
                _scout.SendUnder(place);
                shell.WriteLine(Loc.GetString("cmd-wg_scout-under", ("x", (int) place.X), ("y", (int) place.Y), ("map", map.ToString())));
                return;
            case "release":
                if (!Exists(shell, map))
                    return;

                _scout.Release(map);
                shell.WriteLine(Loc.GetString("cmd-wg_scout-released"));
                return;
            case "where":
                if (!Exists(shell, map))
                    return;

                var at = _transform.GetWorldPosition(_scout.Scout(map)!.Value);
                shell.WriteLine(Loc.GetString("cmd-wg_scout-where", ("x", (int) at.X), ("y", (int) at.Y), ("map", map.ToString())));
                return;
            default:
                shell.WriteLine(Help);
                return;
        }
    }

    private bool Exists(IConsoleShell shell, MapId map)
    {
        if (_scout.Scout(map) != null)
            return true;

        shell.WriteError(Loc.GetString("cmd-wg_scout-none", ("map", map.ToString())));
        return false;
    }

    /// <summary>The map named, else the one the admin stands on, with where they stand.</summary>
    private bool TryMap(IConsoleShell shell, string? arg, out MapId map, out Vector2 here)
    {
        here = Vector2.Zero;
        map = MapId.Nullspace;
        if (shell.Player?.AttachedEntity is { } body)
        {
            var coords = _transform.GetMapCoordinates(body);
            map = coords.MapId;
            here = coords.Position;
        }

        if (arg != null && int.TryParse(arg, out var id))
            map = new MapId(id);

        return map != MapId.Nullspace;
    }
}
