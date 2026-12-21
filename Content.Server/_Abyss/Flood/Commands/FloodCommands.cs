using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;
using Robust.Shared.Map.Components;

namespace Content.Server._Abyss.Flood.Commands;

internal static class FloodCommandUtil
{
    public static bool TryParseGrid(IEntityManager ent, string arg, out EntityUid grid)
    {
        grid = default;
        if (!NetEntity.TryParse(arg, out var net) || !ent.TryGetEntity(net, out var uid) ||
            !ent.HasComponent<MapGridComponent>(uid))
            return false;

        grid = uid.Value;
        return true;
    }
}

[AdminCommand(AdminFlags.Debug)]
public sealed partial class SetWaterCommand : LocalizedEntityCommands
{
    [Dependency] private FloodSystem _flood = default!;

    public override string Command => "setwater";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 4 ||
            !int.TryParse(args[1], out var x) ||
            !int.TryParse(args[2], out var y) ||
            !float.TryParse(args[3], out var level))
        {
            shell.WriteError(Loc.GetString("cmd-flood-invalid-args"));
            return;
        }

        if (!FloodCommandUtil.TryParseGrid(EntityManager, args[0], out var grid))
        {
            shell.WriteError(Loc.GetString("cmd-flood-invalid-grid"));
            return;
        }

        _flood.SetWaterLevel(grid, new Vector2i(x, y), level);
        shell.WriteLine(Loc.GetString("cmd-flood-set", ("count", 1), ("level", level)));
    }
}

[AdminCommand(AdminFlags.Debug)]
public sealed partial class FloodAreaCommand : LocalizedEntityCommands
{
    [Dependency] private FloodSystem _flood = default!;

    public override string Command => "floodarea";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 5 ||
            !int.TryParse(args[1], out var x) ||
            !int.TryParse(args[2], out var y) ||
            !int.TryParse(args[3], out var radius) ||
            !float.TryParse(args[4], out var level) ||
            radius < 0 || radius > 64)
        {
            shell.WriteError(Loc.GetString("cmd-flood-invalid-args"));
            return;
        }

        if (!FloodCommandUtil.TryParseGrid(EntityManager, args[0], out var grid))
        {
            shell.WriteError(Loc.GetString("cmd-flood-invalid-grid"));
            return;
        }

        var count = 0;
        for (var dx = -radius; dx <= radius; dx++)
        {
            for (var dy = -radius; dy <= radius; dy++)
            {
                if (dx * dx + dy * dy > radius * radius)
                    continue;

                _flood.SetWaterLevel(grid, new Vector2i(x + dx, y + dy), level);
                count++;
            }
        }

        shell.WriteLine(Loc.GetString("cmd-flood-set", ("count", count), ("level", level)));
    }
}

[AdminCommand(AdminFlags.Debug)]
public sealed partial class DrainCommand : LocalizedEntityCommands
{
    [Dependency] private FloodSystem _flood = default!;

    public override string Command => "drain";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length != 1 || !FloodCommandUtil.TryParseGrid(EntityManager, args[0], out var grid))
        {
            shell.WriteError(Loc.GetString("cmd-flood-invalid-grid"));
            return;
        }

        var tiles = new List<Vector2i>();
        foreach (var (tile, _) in _flood.GetFloodedTiles(grid))
        {
            tiles.Add(tile);
        }

        foreach (var tile in tiles)
        {
            _flood.SetWaterLevel(grid, tile, 0f);
        }

        shell.WriteLine(Loc.GetString("cmd-flood-drained", ("count", tiles.Count)));
    }
}

[AdminCommand(AdminFlags.Debug)]
public sealed partial class WaterLevelCommand : LocalizedEntityCommands
{
    [Dependency] private FloodSystem _flood = default!;

    public override string Command => "waterlevel";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (shell.Player?.AttachedEntity is not { } uid)
        {
            shell.WriteError(Loc.GetString("cmd-waterlevel-no-entity"));
            return;
        }

        shell.WriteLine(Loc.GetString("cmd-waterlevel-result",
            ("entity", EntityManager.ToPrettyString(uid)), ("level", _flood.GetWaterLevelAt(uid))));
    }
}
