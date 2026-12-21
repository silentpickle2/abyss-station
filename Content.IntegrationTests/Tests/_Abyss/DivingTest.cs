using Content.Server.Body.Components;
using Content.Server.Body.Systems;
using Content.Shared._Abyss.Diving;
using Content.Shared._Abyss.Flood;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Gravity;
using Content.Shared.Inventory;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Events;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Abyss;

[TestFixture]
public sealed class DivingTest
{
    private static readonly string[] DivingPrototypes =
    {
        "AbyssScubaTank", "AbyssRebreather", "AbyssDiveMask", "AbyssDiveHelmet",
        "AbyssSwimFins", "AbyssDiveLight", "AbyssLockerDiving",
    };

    [Test]
    public async Task DivingPrototypesSpawn()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var mapSys = entMan.System<SharedMapSystem>();

        await server.WaitAssertion(() =>
        {
            mapSys.CreateMap(out var mapId);
            foreach (var proto in DivingPrototypes)
            {
                Assert.That(server.ProtoMan.HasIndex<EntityPrototype>(proto), proto);
                var uid = entMan.SpawnEntity(proto, new MapCoordinates(0, 0, mapId));
                Assert.That(entMan.EntityExists(uid), proto);
            }
        });

        // Let the client see them too so sprite state errors would be logged.
        await pair.RunTicksSync(10);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task OffGridMobOnOceanMapSwims()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var mapSys = entMan.System<SharedMapSystem>();
        var flood = entMan.System<Content.Server._Abyss.Flood.FloodSystem>();
        var gravity = entMan.System<SharedGravitySystem>();

        EntityUid map = default;
        EntityUid mob = default;
        EntityUid dryMob = default;

        await server.WaitPost(() =>
        {
            map = mapSys.CreateMap(out var mapId);
            // Give the map gravity so an ordinary mob would be walking, not floating.
            entMan.EnsureComponent<GravityComponent>(map).Enabled = true;
            flood.MakeOcean(map, 100f);
            mob = entMan.SpawnEntity("MobHuman", new MapCoordinates(0, 0, mapId));

            var dryMap = mapSys.CreateMap(out var dryMapId);
            dryMob = entMan.SpawnEntity("MobHuman", new MapCoordinates(0, 0, dryMapId));
        });

        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.HasComponent<OceanWaterComponent>(map), "Ocean map needs the shared marker.");
            Assert.That(entMan.HasComponent<SwimmingComponent>(mob), "Off-grid mob on an ocean map should swim.");
            Assert.That(gravity.IsWeightless(mob), Is.True);
            Assert.That(entMan.HasComponent<SwimmingComponent>(dryMob), Is.False);

            var ev = new CanWeightlessMoveEvent(mob);
            entMan.EventBus.RaiseLocalEvent(mob, ref ev, true);
            Assert.That(ev.CanMove, "Swimmers can always propel themselves.");

            var speed = entMan.GetComponent<MovementSpeedModifierComponent>(mob);
            Assert.That(speed.WeightlessWalkSpeed, Is.LessThan(speed.BaseWalkSpeed));
            Assert.That(speed.WeightlessFriction, Is.GreaterThan(1f), "Swimming drag should be strong.");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task DiveGearBreathesSubmerged()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var mapSys = entMan.System<SharedMapSystem>();
        var flood = entMan.System<Content.Server._Abyss.Flood.FloodSystem>();
        var inventory = entMan.System<InventorySystem>();
        var internals = entMan.System<SharedInternalsSystem>();

        EntityUid mob = default;
        EntityUid tank = default;

        await server.WaitPost(() =>
        {
            var map = mapSys.CreateMap(out var mapId);
            flood.MakeOcean(map, 100f);
            mob = entMan.SpawnEntity("MobHuman", new MapCoordinates(0, 0, mapId));
            var mask = entMan.SpawnEntity("AbyssDiveMask", new MapCoordinates(0, 0, mapId));
            tank = entMan.SpawnEntity("AbyssScubaTank", new MapCoordinates(0, 0, mapId));
            Assert.That(inventory.TryEquip(mob, mask, "mask", force: true));
            Assert.That(inventory.TryEquip(mob, tank, "back", force: true));
        });

        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            var comp = entMan.GetComponent<InternalsComponent>(mob);
            Assert.That(internals.TryConnectTank((mob, comp), tank), "Tank should connect.");
            Assert.That(internals.AreInternalsWorking(mob), "Internals should work with dive mask and scuba tank.");

            var respirator = entMan.GetComponent<RespiratorComponent>(mob);
            var ev = new InhaleLocationEvent(null, respirator);
            entMan.EventBus.RaiseLocalEvent(mob, ref ev, true);
            Assert.That(ev.Gas, Is.Not.Null);
            Assert.That(ev.Gas!.TotalMoles, Is.GreaterThan(0f), "Tank air should be inhaled while submerged.");
        });

        await pair.CleanReturnAsync();
    }
}
