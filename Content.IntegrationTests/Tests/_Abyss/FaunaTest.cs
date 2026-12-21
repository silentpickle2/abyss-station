using System.Linq;
using Content.Server._Abyss.Fauna;
using Content.Server._Abyss.Flood;
using Content.Shared._Abyss.Depth;
using Content.Shared._Abyss.Fauna;
using Content.Shared.Damage;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Abyss;

[TestFixture]
public sealed class FaunaTest
{
    [Test]
    public async Task AllFaunaSpawnOnOceanMap()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var proto = server.ProtoMan;

        var ids = proto.EnumeratePrototypes<EntityPrototype>()
            .Where(p => !p.Abstract && p.ID.StartsWith("MobAbyss"))
            .Select(p => p.ID)
            .ToList();

        Assert.That(ids.Count, Is.GreaterThanOrEqualTo(33), "Expected all fauna to be defined.");

        await server.WaitPost(() =>
        {
            var map = entMan.System<SharedMapSystem>().CreateMap(out var mapId);
            entMan.System<FloodSystem>().MakeOcean(map, 100f);
            foreach (var id in ids)
            {
                var uid = entMan.SpawnEntity(id, new MapCoordinates(0, 0, mapId));
                Assert.That(entMan.HasComponent<AquaticComponent>(uid), $"{id} should be aquatic.");
            }
        });

        await server.WaitRunTicks(10);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task AquaticMobsSuffocateOnlyOutOfWater()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var mapSys = entMan.System<SharedMapSystem>();

        EntityUid wet = default;
        EntityUid dry = default;

        await server.WaitPost(() =>
        {
            var oceanMap = mapSys.CreateMap(out var oceanId);
            entMan.System<FloodSystem>().MakeOcean(oceanMap, 100f);
            wet = entMan.SpawnEntity("MobAbyssBlobfish", new MapCoordinates(0, 0, oceanId));

            var dryMap = mapSys.CreateMap(out var dryId);
            var grid = mapSys.CreateGridEntity(dryId);
            mapSys.SetTile(grid, Vector2i.Zero, new Tile(1));
            dry = entMan.SpawnEntity("MobAbyssBlobfish", new EntityCoordinates(grid, 0.5f, 0.5f));
        });

        await server.WaitRunTicks(100);

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.GetComponent<DamageableComponent>(wet).TotalDamage.Float(), Is.EqualTo(0f), "Fauna in water takes no damage.");
            Assert.That(entMan.GetComponent<DamageableComponent>(dry).TotalDamage.Float(), Is.GreaterThan(0f), "Fauna out of water suffocates.");
            Assert.That(entMan.GetComponent<AquaticComponent>(dry).Dry);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SpawnTableResolvesPerZone()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var proto = server.ProtoMan;
        var spawner = server.EntMan.System<FaunaSpawnSystem>();

        await server.WaitAssertion(() =>
        {
            var table = proto.Index<FaunaTablePrototype>(FaunaTablePrototype.DefaultId);
            foreach (var zone in proto.EnumeratePrototypes<DepthZonePrototype>())
            {
                Assert.That(table.Zones.TryGetValue(zone.ID, out var entries) && entries.Count > 0, $"No entries for {zone.ID}.");
                for (var i = 0; i < 50; i++)
                {
                    var picked = spawner.PickFauna(zone.ID);
                    Assert.That(picked, Is.Not.Null);
                    Assert.That(proto.HasIndex<EntityPrototype>(picked!.Value));
                }
            }

            foreach (var (zone, entries) in table.Zones)
            {
                foreach (var entry in entries)
                {
                    Assert.That(proto.HasIndex<EntityPrototype>(entry.Proto), $"Missing {entry.Proto}.");
                    if (entry.Proto == "MobAbyssTrenchLeviathan")
                        Assert.That(zone.Id, Is.EqualTo("AbyssZoneAbyss"), "Leviathans only spawn in the Abyss.");
                }
            }
        });

        await pair.CleanReturnAsync();
    }
}
