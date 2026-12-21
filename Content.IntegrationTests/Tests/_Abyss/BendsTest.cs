using Content.Server._Abyss.Flood;
using Content.Server.Power.Components;
using Content.Shared._Abyss.Bends;
using Content.Shared._Abyss.Depth;
using Content.Shared.Buckle;
using Content.Shared.Buckle.Components;
using Content.Shared.Inventory;
using Robust.Shared.GameObjects;
using System.Numerics;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Abyss;

[TestFixture]
public sealed class BendsTest
{
    private static async Task<MapId> MakeOcean(Robust.UnitTesting.RobustIntegrationTest.ServerIntegrationInstance server, float depth, float gradient = 0.2f)
    {
        MapId id = default;
        await server.WaitPost(() =>
        {
            var map = server.EntMan.System<SharedMapSystem>().CreateMap(out id);
            server.EntMan.System<FloodSystem>().MakeOcean(map, depth);
        });
        await server.WaitRunTicks(5);
        await server.WaitPost(() =>
        {
            var map = server.EntMan.System<SharedMapSystem>().GetMap(id);
            server.EntMan.GetComponent<OceanDepthComponent>(map).GradientPerTile = gradient;
        });
        return id;
    }

    [Test]
    public async Task LoadRisesOnlyWhenDeepAndUnsuited()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;

        var deep = await MakeOcean(server, 200f);
        var shallow = await MakeOcean(server, 20f);
        EntityUid deepDiver = default, shallowDiver = default, suited = default;

        await server.WaitPost(() =>
        {
            deepDiver = entMan.SpawnEntity("MobHuman", new MapCoordinates(0, 0, deep));
            shallowDiver = entMan.SpawnEntity("MobHuman", new MapCoordinates(0, 0, shallow));
            suited = entMan.SpawnEntity("MobHuman", new MapCoordinates(0, 0, deep));
            var suit = entMan.SpawnEntity("AbyssHeavyDiveSuit", new MapCoordinates(0, 0, deep));
            Assert.That(entMan.System<InventorySystem>().TryEquip(suited, suit, "outerClothing", force: true));
        });
        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            foreach (var uid in new[] { deepDiver, shallowDiver, suited })
                entMan.GetComponent<NitrogenLoadComponent>(uid).GainRate = 0.2f;
        });

        await server.WaitRunTicks(240);

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.GetComponent<NitrogenLoadComponent>(deepDiver).Load, Is.GreaterThan(0.2f));
            Assert.That(entMan.GetComponent<NitrogenLoadComponent>(shallowDiver).Load, Is.EqualTo(0f));
            Assert.That(entMan.GetComponent<NitrogenLoadComponent>(suited).Load, Is.EqualTo(0f));
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task FastAscentCausesBendsSlowDoesNot()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var xform = entMan.System<SharedTransformSystem>();

        // 10 m per tile: the deep spot is 300 m, one tile back is 100 m.
        var mapId = await MakeOcean(server, 100f, 10f);
        EntityUid fast = default, slow = default;
        await server.WaitPost(() =>
        {
            fast = entMan.SpawnEntity("MobHuman", new MapCoordinates(20, 0, mapId));
            slow = entMan.SpawnEntity("MobHuman", new MapCoordinates(20, 5, mapId));
        });
        await server.WaitRunTicks(130);
        await server.WaitPost(() =>
        {
            entMan.GetComponent<NitrogenLoadComponent>(fast).Load = 0.9f;
            entMan.GetComponent<NitrogenLoadComponent>(slow).Load = 0.9f;
        });
        await server.WaitRunTicks(70);

        await server.WaitPost(() =>
        {
            xform.SetMapCoordinates(fast, new MapCoordinates(0, 0, mapId));
            // About 0.2 m of ascent: far below the safe rate.
            xform.SetMapCoordinates(slow, new MapCoordinates(19.98f, 5, mapId));
        });
        await server.WaitRunTicks(130);

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.GetComponent<NitrogenLoadComponent>(fast).Severity, Is.EqualTo(3));
            Assert.That(entMan.GetComponent<NitrogenLoadComponent>(slow).Severity, Is.EqualTo(0));
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task HyperbaricChamberCuresBends()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var buckle = entMan.System<SharedBuckleSystem>();

        var mapSys = entMan.System<SharedMapSystem>();
        var tileMan = server.ResolveDependency<ITileDefinitionManager>();
        MapId dry = default;
        EntityUid patient = default, chamber = default;
        await server.WaitPost(() =>
        {
            mapSys.CreateMap(out dry);
            var grid = mapSys.CreateGridEntity(dry);
            for (var x = 0; x < 3; x++)
                for (var y = 0; y < 3; y++)
                    mapSys.SetTile(grid, new Vector2i(x, y), new Tile(tileMan["Plating"].TileId));
            patient = entMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, new Vector2(1.5f, 0.5f)));
            chamber = entMan.SpawnEntity("AbyssHyperbaricChamber", new EntityCoordinates(grid, new Vector2(1.5f, 1.5f)));
            entMan.GetComponent<ApcPowerReceiverComponent>(chamber).NeedsPower = false;
            var nitrogen = entMan.EnsureComponent<NitrogenLoadComponent>(patient);
            nitrogen.Load = 0.9f;
            nitrogen.Severity = 2;
            Assert.That(buckle.TryBuckle(patient, null, chamber));
            Assert.That(entMan.GetComponent<BuckleComponent>(patient).Buckled, Is.True);
        });
        await server.WaitRunTicks(1);
        await server.WaitAssertion(() => Assert.That(entMan.GetComponent<BuckleComponent>(patient).Buckled, Is.True));

        await server.WaitRunTicks(5);
        await server.WaitAssertion(() => Assert.That(entMan.GetComponent<BuckleComponent>(patient).Buckled, Is.True));
        await server.WaitRunTicks(2000);

        await server.WaitAssertion(() =>
        {
            var nitrogen = entMan.GetComponent<NitrogenLoadComponent>(patient);
            Assert.That(entMan.GetComponent<ApcPowerReceiverComponent>(chamber).Powered, Is.True);
            Assert.That(entMan.GetComponent<Content.Shared.Buckle.Components.StrapComponent>(chamber).BuckledEntities, Does.Contain(patient));
            Assert.That(nitrogen.Load, Is.LessThan(0.1f));
            Assert.That(nitrogen.Severity, Is.EqualTo(0));
            Assert.That(nitrogen.Load, Is.LessThan(0.1f));
        });

        await pair.CleanReturnAsync();
    }
}
