using System.Collections.Generic;
using System.Numerics;
using Content.Server._Abyss.Depth;
using Content.Server._Abyss.Flood;
using Content.Server.Atmos.Components;
using Content.Server.Power.Components;
using Content.Server.PowerCell;
using Content.Shared._Abyss.CVars;
using Content.Shared._Abyss.Depth;
using Content.Shared._Abyss.Diving;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Gravity;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Inventory;
using Content.Shared.Item.ItemToggle;
using Content.Shared.Movement.Components;
using Robust.Shared.Configuration;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Abyss;

[TestFixture]
public sealed class DepthCrushTest
{
    private static async Task<(EntityUid map, MapId mapId)> MakeOcean(Robust.UnitTesting.RobustIntegrationTest.ServerIntegrationInstance server, float depth)
    {
        EntityUid map = default;
        MapId id = default;
        await server.WaitPost(() =>
        {
            var mapSys = server.EntMan.System<SharedMapSystem>();
            map = mapSys.CreateMap(out id);
            server.EntMan.System<FloodSystem>().MakeOcean(map, depth);
        });
        return (map, id);
    }

    [Test]
    public async Task DepthAndZoneLookup()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var depthSys = entMan.System<OceanDepthSystem>();

        var (map, mapId) = await MakeOcean(server, 300f);
        var dryMap = default(MapId);
        await server.WaitPost(() => entMan.System<SharedMapSystem>().CreateMap(out dryMap));
        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(depthSys.GetDepth(new MapCoordinates(0, 0, mapId)), Is.EqualTo(300f).Within(0.01f));
            Assert.That(depthSys.GetDepth(new MapCoordinates(0, 0, dryMap)), Is.Null, "Non-ocean maps have no depth.");

            var comp = entMan.GetComponent<OceanDepthComponent>(map);
            comp.GradientPerTile = 10f;
            comp.MaxDepth = 1200f;
            Assert.That(depthSys.GetDepth(new MapCoordinates(50, 0, mapId)), Is.EqualTo(800f).Within(0.01f));
            Assert.That(depthSys.GetDepth(new MapCoordinates(0, 5000, mapId)), Is.EqualTo(1200f), "Depth is clamped.");

            Assert.That(depthSys.GetZone(10f)?.ID, Is.EqualTo("AbyssZoneShelf"));
            Assert.That(depthSys.GetZone(300f)?.ID, Is.EqualTo("AbyssZoneTwilight"));
            Assert.That(depthSys.GetZone(700f)?.ID, Is.EqualTo("AbyssZoneMidnight"));
            Assert.That(depthSys.GetZone(1100f)?.ID, Is.EqualTo("AbyssZoneAbyss"));
            Assert.That(depthSys.GetZone(new MapCoordinates(50, 0, mapId))?.ID, Is.EqualTo("AbyssZoneMidnight"));
        });

        // The client sees the depth too.
        await pair.RunTicksSync(10);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task DiverCrushDamageDependsOnRating()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var inventory = entMan.System<InventorySystem>();
        var cfg = server.CfgMan;

        EntityUid bare = default, helmeted = default, suited = default;

        // Depth 300: bare divers (50 m) are crushed, a heavy suit (800 m) is fine, a dive helmet (200 m) is not.
        var (_, deep) = await MakeOcean(server, 300f);
        var (_, shallow) = await MakeOcean(server, 40f);
        EntityUid shallowDiver = default;

        await server.WaitPost(() =>
        {
            cfg.SetCVar(AbyssCVars.CrushDiverGrace, 0f);
            bare = entMan.SpawnEntity("MobHuman", new MapCoordinates(0, 0, deep));
            helmeted = entMan.SpawnEntity("MobHuman", new MapCoordinates(0, 0, deep));
            suited = entMan.SpawnEntity("MobHuman", new MapCoordinates(0, 0, deep));
            shallowDiver = entMan.SpawnEntity("MobHuman", new MapCoordinates(0, 0, shallow));

            var helmet = entMan.SpawnEntity("AbyssDiveHelmet", new MapCoordinates(0, 0, deep));
            Assert.That(inventory.TryEquip(helmeted, helmet, "head", force: true));
            var suit = entMan.SpawnEntity("AbyssHeavyDiveSuit", new MapCoordinates(0, 0, deep));
            Assert.That(inventory.TryEquip(suited, suit, "outerClothing", force: true));
        });

        // Crush ticks once per second; allow several.
        await server.WaitRunTicks(150);

        await server.WaitAssertion(() =>
        {
            var damageable = entMan.GetEntityQuery<DamageableComponent>();
            Assert.That(damageable.GetComponent(bare).TotalDamage.Float(), Is.GreaterThan(0f), "Bare diver is crushed at 300 m.");
            Assert.That(damageable.GetComponent(helmeted).TotalDamage.Float(), Is.GreaterThan(0f), "200 m helmet is not enough.");
            Assert.That(damageable.GetComponent(suited).TotalDamage.Float(), Is.EqualTo(0f), "Heavy suit is rated for 800 m.");
            Assert.That(damageable.GetComponent(shallowDiver).TotalDamage.Float(), Is.EqualTo(0f), "40 m is within the default rating.");
        });

        await server.WaitPost(() => cfg.SetCVar(AbyssCVars.CrushDiverGrace, 6f));
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task GridBelowRatingDamagesExteriorWalls()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var mapSys = entMan.System<SharedMapSystem>();
        var tileMan = server.ResolveDependency<ITileDefinitionManager>();
        var crush = entMan.System<HullCrushSystem>();

        var (_, mapId) = await MakeOcean(server, 300f);
        Entity<MapGridComponent> weak = default, strong = default;
        var weakWalls = new List<EntityUid>();
        var strongWalls = new List<EntityUid>();

        await server.WaitPost(() =>
        {
            weak = mapSys.CreateGridEntity(mapId);
            strong = mapSys.CreateGridEntity(mapId);
            entMan.EnsureComponent<CrushRatingComponent>(weak).MaxDepth = 100f;
            entMan.EnsureComponent<CrushRatingComponent>(strong).MaxDepth = 1000f;
            BuildRoom(entMan, mapSys, tileMan, weak, weakWalls);
            BuildRoom(entMan, mapSys, tileMan, strong, strongWalls);
        });

        await server.WaitRunTicks(10);

        await server.WaitAssertion(() =>
        {
            for (var i = 0; i < 6; i++)
                crush.RunPass();

            var weakDamage = 0f;
            foreach (var wall in weakWalls)
            {
                if (entMan.TryGetComponent(wall, out DamageableComponent? d))
                    weakDamage += d.TotalDamage.Float();
                else
                    weakDamage += 1000f; // destroyed
            }

            var strongDamage = 0f;
            foreach (var wall in strongWalls)
                strongDamage += entMan.GetComponent<DamageableComponent>(wall).TotalDamage.Float();

            Assert.That(weakDamage, Is.GreaterThan(0f), "Hull below its rating takes damage.");
            Assert.That(strongDamage, Is.EqualTo(0f), "Hull within its rating is safe.");
        });

        await pair.CleanReturnAsync();
    }

    private static void BuildRoom(IEntityManager entMan, SharedMapSystem mapSys, ITileDefinitionManager tileMan,
        Entity<MapGridComponent> grid, List<EntityUid> walls)
    {
        var tile = new Tile(tileMan["Plating"].TileId);
        for (var x = 0; x < 5; x++)
        {
            for (var y = 0; y < 5; y++)
            {
                mapSys.SetTile(grid, new Vector2i(x, y), tile);
                if (x is 0 or 4 || y is 0 or 4)
                    walls.Add(entMan.SpawnEntity("WallSolid", new EntityCoordinates(grid, new Vector2(x + 0.5f, y + 0.5f))));
            }
        }
    }

    [Test]
    public async Task HeavyGearPreventsSwimming()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var inventory = entMan.System<InventorySystem>();
        var gravity = entMan.System<SharedGravitySystem>();

        var (_, mapId) = await MakeOcean(server, 100f);
        EntityUid mob = default, belt = default, suit = default;
        await server.WaitPost(() =>
        {
            mob = entMan.SpawnEntity("MobHuman", new MapCoordinates(0, 0, mapId));
            belt = entMan.SpawnEntity("AbyssWeightBelt", new MapCoordinates(0, 0, mapId));
            suit = entMan.SpawnEntity("AbyssHeavyDiveSuit", new MapCoordinates(0, 0, mapId));
        });
        await server.WaitRunTicks(5);

        await server.WaitAssertion(() => Assert.That(gravity.IsWeightless(mob), Is.True, "Plain swimmers float."));

        await server.WaitPost(() => Assert.That(inventory.TryEquip(mob, belt, "belt", force: true)));
        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.HasComponent<SwimmingComponent>(mob));
            Assert.That(gravity.IsWeightless(mob), Is.False, "Weight belt makes the wearer sink.");
        });

        await server.WaitPost(() => inventory.TryUnequip(mob, "belt", force: true));
        await server.WaitAssertion(() => Assert.That(gravity.IsWeightless(mob), Is.True));

        await server.WaitPost(() => Assert.That(inventory.TryEquip(mob, suit, "outerClothing", force: true)));
        await server.WaitAssertion(() => Assert.That(gravity.IsWeightless(mob), Is.False, "Heavy suit makes the wearer sink."));

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ScooterSpeedsSwimmingAndDrainsCharge()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var hands = entMan.System<SharedHandsSystem>();
        var toggle = entMan.System<ItemToggleSystem>();
        var cells = entMan.System<PowerCellSystem>();

        var (_, mapId) = await MakeOcean(server, 100f);
        EntityUid mob = default, scooter = default;
        await server.WaitPost(() =>
        {
            mob = entMan.SpawnEntity("MobHuman", new MapCoordinates(0, 0, mapId));
            scooter = entMan.SpawnEntity("AbyssDiveScooter", new MapCoordinates(0, 0, mapId));
            Assert.That(hands.TryPickupAnyHand(mob, scooter));
        });
        await server.WaitRunTicks(5);

        var baseSpeed = 0f;
        var charge = 0f;
        await server.WaitAssertion(() =>
        {
            baseSpeed = entMan.GetComponent<MovementSpeedModifierComponent>(mob).WeightlessWalkSpeed;
            Assert.That(cells.TryGetBatteryFromSlot(scooter, out var battery));
            charge = battery!.CurrentCharge;
            Assert.That(toggle.TryActivate(scooter, mob), "Scooter should turn on with a charged cell.");
        });

        await server.WaitRunTicks(90);

        await server.WaitAssertion(() =>
        {
            var speed = entMan.GetComponent<MovementSpeedModifierComponent>(mob).WeightlessWalkSpeed;
            Assert.That(speed / baseSpeed, Is.EqualTo(1.8f).Within(0.01f));
            Assert.That(cells.TryGetBatteryFromSlot(scooter, out var battery));
            Assert.That(battery!.CurrentCharge, Is.LessThan(charge), "Scooter drains its cell.");
            toggle.TryDeactivate(scooter, mob);
        });

        await server.WaitAssertion(() =>
        {
            var speed = entMan.GetComponent<MovementSpeedModifierComponent>(mob).WeightlessWalkSpeed;
            Assert.That(speed, Is.EqualTo(baseSpeed).Within(0.01f));
        });

        await pair.CleanReturnAsync();
    }
}
