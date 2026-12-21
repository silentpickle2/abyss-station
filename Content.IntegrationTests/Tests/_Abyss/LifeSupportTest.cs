using System.Numerics;
using System.Threading.Tasks;
using Content.Server._Abyss.Flood;
using Content.Server._Abyss.LifeSupport;
using Content.Server.Atmos.Components;
using Content.Server.NodeContainer.EntitySystems;
using Content.Server.NodeContainer.Nodes;
using Content.Server.Power.Components;
using Content.Shared._Abyss.LifeSupport;
using Content.Shared.Atmos;
using Content.Shared.Chemistry.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Abyss;

[TestFixture]
public sealed class LifeSupportTest
{
    private static readonly Vector2i Pos = new(5, 5);

    private sealed record Setup(Entity<MapGridComponent> Grid, EntityUid Map);

    private static async Task<Setup> MakeWorld(Robust.UnitTesting.RobustIntegrationTest.ServerIntegrationInstance server)
    {
        var entMan = server.EntMan;
        var mapSys = entMan.System<SharedMapSystem>();
        var flood = entMan.System<FloodSystem>();
        var tileMan = server.ResolveDependency<ITileDefinitionManager>();
        Entity<MapGridComponent> grid = default;
        EntityUid map = default;
        await server.WaitPost(() =>
        {
            map = mapSys.CreateMap(out var mapId);
            flood.MakeOcean(map, 100f);
            grid = mapSys.CreateGridEntity(mapId);
            entMan.EnsureComponent<GridAtmosphereComponent>(grid);
            // A single floor tile: its neighbours are open sea.
            mapSys.SetTile(grid, Pos, new Tile(tileMan["Plating"].TileId));
        });
        return new Setup(grid, map);
    }

    private static EntityUid Spawn(IEntityManager entMan, Entity<MapGridComponent> grid, string proto, bool powered)
    {
        var uid = entMan.SpawnEntity(proto, new EntityCoordinates(grid, new Vector2(5.5f, 5.5f)));
        if (powered)
            entMan.GetComponent<ApcPowerReceiverComponent>(uid).NeedsPower = false;
        return uid;
    }

    private static float Oxygen(IEntityManager entMan, EntityUid uid)
    {
        var node = entMan.System<NodeContainerSystem>();
        Assert.That(node.TryGetNode(uid, "pipe", out PipeNode? pipe), Is.True);
        return pipe!.Air.GetMoles(Gas.Oxygen);
    }

    [Test]
    public async Task ElectrolyzerNeedsPowerAndWater()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var sys = entMan.System<ElectrolyzerSystem>();
        var world = await MakeWorld(server);

        EntityUid powered = default, unpowered = default;
        await server.WaitPost(() =>
        {
            powered = Spawn(entMan, world.Grid, "AbyssElectrolyzer", true);
            sys.SetEnabled((powered, entMan.GetComponent<ElectrolyzerComponent>(powered)), true);
        });
        await server.WaitRunTicks(90);
        await server.WaitAssertion(() => Assert.That(Oxygen(entMan, powered), Is.GreaterThan(0.5f)));

        await server.WaitPost(() =>
        {
            entMan.DeleteEntity(powered);
            unpowered = Spawn(entMan, world.Grid, "AbyssElectrolyzer", false);
            sys.SetEnabled((unpowered, entMan.GetComponent<ElectrolyzerComponent>(unpowered)), true);
        });
        await server.WaitRunTicks(90);
        await server.WaitAssertion(() => Assert.That(Oxygen(entMan, unpowered), Is.EqualTo(0f)));

        // Powered but dry: not on an ocean map's open edge.
        EntityUid dry = default;
        await server.WaitPost(() =>
        {
            var mapSys = entMan.System<SharedMapSystem>();
            var tileMan = server.ResolveDependency<ITileDefinitionManager>();
            var otherMap = mapSys.CreateMap(out var otherId);
            var g = mapSys.CreateGridEntity(otherId);
            mapSys.SetTile(g, Pos, new Tile(tileMan["Plating"].TileId));
            dry = Spawn(entMan, g, "AbyssElectrolyzer", true);
            sys.SetEnabled((dry, entMan.GetComponent<ElectrolyzerComponent>(dry)), true);
        });
        await server.WaitRunTicks(90);
        await server.WaitAssertion(() => Assert.That(Oxygen(entMan, dry), Is.EqualTo(0f)));

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task DesalinatorFillsTankAndDrainsFlood()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var solutions = entMan.System<SharedSolutionContainerSystem>();
        var flood = entMan.System<FloodSystem>();
        var sys = entMan.System<DesalinatorSystem>();
        var world = await MakeWorld(server);

        EntityUid still = default;
        await server.WaitPost(() =>
        {
            still = Spawn(entMan, world.Grid, "AbyssDesalinator", true);
            sys.SetEnabled((still, entMan.GetComponent<DesalinatorComponent>(still)), true);
        });
        await server.WaitRunTicks(90);
        await server.WaitAssertion(() =>
        {
            Assert.That(solutions.TryGetSolution(still, "tank", out _, out var sol), Is.True);
            Assert.That(sol!.GetTotalPrototypeQuantity("Water").Float(), Is.GreaterThan(1f));
        });

        // On a dry (non-ocean) map, a flooded tile is the only water source and gets drained by the draw.
        EntityUid wet = default;
        Entity<MapGridComponent> dryGrid = default;
        await server.WaitPost(() =>
        {
            var mapSys = entMan.System<SharedMapSystem>();
            var tileMan = server.ResolveDependency<ITileDefinitionManager>();
            mapSys.CreateMap(out var otherId);
            dryGrid = mapSys.CreateGridEntity(otherId);
            entMan.EnsureComponent<GridAtmosphereComponent>(dryGrid);
            for (var x = -1; x <= 1; x++)
            {
                for (var y = -1; y <= 1; y++)
                {
                    var tile = Pos + new Vector2i(x, y);
                    mapSys.SetTile(dryGrid, tile, new Tile(tileMan["Plating"].TileId));
                }
            }
        });
        // Let the atmosphere register the new tiles before flooding them.
        await server.WaitRunTicks(60);
        await server.WaitPost(() =>
        {
            for (var x = -1; x <= 1; x++)
            {
                for (var y = -1; y <= 1; y++)
                {
                    flood.SetWaterLevel(dryGrid, Pos + new Vector2i(x, y), 0.5f);
                }
            }
            wet = Spawn(entMan, dryGrid, "AbyssDesalinator", true);
            sys.SetEnabled((wet, entMan.GetComponent<DesalinatorComponent>(wet)), true);
        });
        await server.WaitRunTicks(90);
        await server.WaitAssertion(() =>
        {
            Assert.That(flood.GetWaterLevel(dryGrid, Pos), Is.LessThan(0.5f));
            Assert.That(solutions.TryGetSolution(wet, "tank", out _, out var sol), Is.True);
            Assert.That(sol!.GetTotalPrototypeQuantity("Water").Float(), Is.GreaterThan(1f));
        });

        await pair.CleanReturnAsync();
    }
}
