using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Server._Abyss.Flood;
using Content.Server.Atmos.Components;
using Content.Server.Body.Components;
using Content.Server.Body.Systems;
using Content.Shared._Abyss.Flood;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Abyss;

[TestFixture]
public sealed class FloodMachineryTest
{
    private const string WallProto = "WallSolid";
    private const string FloorTile = "Plating";

    /// <summary>
    /// Builds a 5x5 walled room (3x3 interior) with its lower-left corner at <paramref name="origin"/>.
    /// </summary>
    private static Dictionary<Vector2i, EntityUid> BuildRoom(
        IEntityManager entMan,
        SharedMapSystem mapSys,
        ITileDefinitionManager tileMan,
        Entity<MapGridComponent> grid,
        Vector2i origin)
    {
        var walls = new Dictionary<Vector2i, EntityUid>();
        var tile = new Tile(tileMan[FloorTile].TileId);
        for (var x = 0; x < 5; x++)
        {
            for (var y = 0; y < 5; y++)
            {
                var pos = origin + new Vector2i(x, y);
                mapSys.SetTile(grid, pos, tile);
                if (x is 0 or 4 || y is 0 or 4)
                    walls[pos] = entMan.SpawnEntity(WallProto, new EntityCoordinates(grid, pos + new Vector2(0.5f, 0.5f)));
            }
        }

        return walls;
    }

    private static IEnumerable<Vector2i> Interior(Vector2i origin)
    {
        for (var x = 1; x <= 3; x++)
        {
            for (var y = 1; y <= 3; y++)
            {
                yield return origin + new Vector2i(x, y);
            }
        }
    }

    [Test]
    public async Task PumpDrainsFloodedRoom()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var mapSys = entMan.System<SharedMapSystem>();
        var flood = entMan.System<FloodSystem>();
        var pumps = entMan.System<WaterPumpSystem>();
        var tileMan = server.ResolveDependency<ITileDefinitionManager>();

        Entity<MapGridComponent> grid = default;
        var origin = Vector2i.Zero;

        await server.WaitPost(() =>
        {
            var map = mapSys.CreateMap(out var mapId);
            flood.MakeOcean(map, 100f);
            grid = mapSys.CreateGridEntity(mapId);
            entMan.EnsureComponent<GridAtmosphereComponent>(grid);
            BuildRoom(entMan, mapSys, tileMan, grid, origin);
        });

        await server.WaitRunTicks(60);

        await server.WaitPost(() =>
        {
            foreach (var t in Interior(origin))
            {
                flood.SetWaterLevel(grid, t, 1f);
            }

            // A fixed pump with no APC connection must not run.
            var fixedPump = entMan.SpawnEntity("BilgePump", new EntityCoordinates(grid, new Vector2(2.5f, 2.5f)));
            pumps.SetEnabled((fixedPump, entMan.GetComponent<WaterPumpComponent>(fixedPump)), true);
        });

        await server.WaitRunTicks(150);

        await server.WaitAssertion(() =>
        {
            foreach (var t in Interior(origin))
            {
                Assert.That(flood.GetWaterLevel(grid, t), Is.GreaterThan(0.9f), $"Unpowered pump must not drain {t}.");
            }
        });

        await server.WaitPost(() =>
        {
            var portable = entMan.SpawnEntity("BilgePumpPortable", new EntityCoordinates(grid, new Vector2(2.5f, 2.5f)));
            pumps.SetEnabled((portable, entMan.GetComponent<WaterPumpComponent>(portable)), true);
        });

        await server.WaitRunTicks(450);

        await server.WaitAssertion(() =>
        {
            foreach (var t in Interior(origin))
            {
                Assert.That(flood.GetWaterLevel(grid, t), Is.LessThan(0.05f), $"Pumped room tile {t} should be drained.");
            }
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task RepairedBreachStopsRefillingAndCanBeDrained()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var mapSys = entMan.System<SharedMapSystem>();
        var flood = entMan.System<FloodSystem>();
        var tileMan = server.ResolveDependency<ITileDefinitionManager>();

        EntityUid map = default;
        Entity<MapGridComponent> grid = default;
        Dictionary<Vector2i, EntityUid> walls = default!;
        var breach = new Vector2i(0, 2);

        await server.WaitPost(() =>
        {
            map = mapSys.CreateMap(out var mapId);
            flood.MakeOcean(map, 300f);
            grid = mapSys.CreateGridEntity(mapId);
            entMan.EnsureComponent<GridAtmosphereComponent>(grid);
            walls = BuildRoom(entMan, mapSys, tileMan, grid, Vector2i.Zero);
        });

        await server.WaitRunTicks(60);
        await server.WaitPost(() => entMan.DeleteEntity(walls[breach]));
        await server.WaitRunTicks(1500);

        await server.WaitAssertion(() =>
        {
            Assert.That(flood.GetWaterLevel(grid, new Vector2i(2, 2)), Is.GreaterThan(0.9f), "Room should be flooded.");
        });

        // Repair, then drain every interior tile.
        await server.WaitPost(() =>
        {
            entMan.SpawnEntity(WallProto, new EntityCoordinates(grid, breach + new Vector2(0.5f, 0.5f)));
            foreach (var t in Interior(Vector2i.Zero))
                Assert.That(flood.RemoveWater(grid, t, 1f), Is.GreaterThan(0.5f));
        });

        await server.WaitRunTicks(600);

        await server.WaitAssertion(() =>
        {
            Assert.That(flood.IsSource(grid, new Vector2i(1, 2)), Is.False);
            foreach (var t in Interior(Vector2i.Zero))
                Assert.That(flood.GetWaterLevel(grid, t), Is.LessThan(0.05f), $"Repaired room tile {t} must stay dry.");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task BulkheadBlocksWaterAndResistsPressure()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var mapSys = entMan.System<SharedMapSystem>();
        var flood = entMan.System<FloodSystem>();
        var doors = entMan.System<SharedDoorSystem>();
        var tileMan = server.ResolveDependency<ITileDefinitionManager>();

        Entity<MapGridComponent> grid = default;
        EntityUid door = default;
        var doorTile = new Vector2i(0, 2);

        await server.WaitPost(() =>
        {
            var map = mapSys.CreateMap(out var mapId);
            flood.MakeOcean(map, 300f);
            grid = mapSys.CreateGridEntity(mapId);
            entMan.EnsureComponent<GridAtmosphereComponent>(grid);
            var walls = BuildRoom(entMan, mapSys, tileMan, grid, Vector2i.Zero);
            entMan.DeleteEntity(walls[doorTile]);
            door = entMan.SpawnEntity("WatertightBulkhead", new EntityCoordinates(grid, doorTile + new Vector2(0.5f, 0.5f)));
        });

        await server.WaitRunTicks(600);

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.GetComponent<DoorComponent>(door).State, Is.EqualTo(DoorState.Closed));
            Assert.That(flood.GetWaterLevel(grid, new Vector2i(2, 2)), Is.EqualTo(0f), "Closed bulkhead must hold back water.");
            Assert.That(doors.TryOpen(door), Is.False, "Bulkhead must resist opening against a large level difference.");
            entMan.GetComponent<WatertightBulkheadComponent>(door).ForcingOpen = true;
            Assert.That(doors.TryOpen(door), Is.True, "A forced open attempt should succeed.");
            entMan.GetComponent<WatertightBulkheadComponent>(door).ForcingOpen = false;
        });

        await server.WaitRunTicks(900);

        await server.WaitAssertion(() =>
        {
            Assert.That(flood.GetWaterLevel(grid, new Vector2i(2, 2)), Is.GreaterThan(0.3f), "Open bulkhead lets water in.");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SubmergedMobWithoutInternalsGetsNoAir()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var mapSys = entMan.System<SharedMapSystem>();
        var flood = entMan.System<FloodSystem>();
        var tileMan = server.ResolveDependency<ITileDefinitionManager>();

        Entity<MapGridComponent> grid = default;
        EntityUid mob = default;
        var tile = new Vector2i(2, 2);

        await server.WaitPost(() =>
        {
            var map = mapSys.CreateMap(out var mapId);
            flood.MakeOcean(map, 100f);
            grid = mapSys.CreateGridEntity(mapId);
            entMan.EnsureComponent<GridAtmosphereComponent>(grid);
            BuildRoom(entMan, mapSys, tileMan, grid, Vector2i.Zero);
            mob = entMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, new Vector2(2.5f, 2.5f)));
        });

        await server.WaitRunTicks(10);

        await server.WaitAssertion(() =>
        {
            var respirator = entMan.GetComponent<RespiratorComponent>(mob);

            var dry = new InhaleLocationEvent(null, respirator);
            entMan.EventBus.RaiseLocalEvent(mob, ref dry, true);
            Assert.That(dry.Gas, Is.Null, "A dry tile leaves inhaling to the normal tile air path.");

            flood.SetWaterLevel(grid, tile, 1f);
            var wet = new InhaleLocationEvent(null, respirator);
            entMan.EventBus.RaiseLocalEvent(mob, ref wet, true);
            Assert.That(wet.Gas, Is.Not.Null);
            Assert.That(wet.Gas!.TotalMoles, Is.EqualTo(0f), "Submerged mob must get no breathable gas.");
        });

        await pair.CleanReturnAsync();
    }
}
