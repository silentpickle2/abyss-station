using Content.Server.Administration;
using Content.Shared.Administration;
using Robust.Shared.Console;
using Robust.Shared.Map;

namespace Content.Server._Abyss.Flood;

/// <summary>
/// Turns a map into an ocean map: <c>makeocean &lt;mapId&gt; [depth]</c>.
/// </summary>
[AdminCommand(AdminFlags.Admin)]
public sealed partial class MakeOceanCommand : LocalizedEntityCommands
{
    [Dependency] private FloodSystem _flood = default!;
    [Dependency] private SharedMapSystem _map = default!;

    public override string Command => "makeocean";
    public override string Description => "Makes a map an ocean map: outside tiles become infinite water, outside air is breathable.";
    public override string Help => "makeocean <mapId> [depth in meters]";

    public override void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length is < 1 or > 2 || !int.TryParse(args[0], out var id))
        {
            shell.WriteLine(Help);
            return;
        }

        var map = _map.GetMapOrInvalid(new MapId(id));
        if (!map.IsValid())
        {
            shell.WriteError($"Map {id} does not exist.");
            return;
        }

        float? depth = null;
        if (args.Length == 2)
        {
            if (!float.TryParse(args[1], out var parsed) || parsed < 0)
            {
                shell.WriteError($"Invalid depth '{args[1]}'.");
                return;
            }

            depth = parsed;
        }

        _flood.MakeOcean(map, depth);
        shell.WriteLine($"Map {id} is now an ocean map.");
    }
}
