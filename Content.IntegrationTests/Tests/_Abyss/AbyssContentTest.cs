using System.Linq;
using Content.Shared.Maps;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Abyss;

[TestFixture]
public sealed class AbyssContentTest
{
    private static readonly string[] Walls =
    {
        "AbyssWallHabitatHull",
        "AbyssWallPressureHull",
        "AbyssWallWreck",
    };

    [Test]
    public async Task TilesAndWallsRegistered()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var protoMan = server.ResolveDependency<IPrototypeManager>();
        var tileMan = server.ResolveDependency<ITileDefinitionManager>();

        await server.WaitAssertion(() =>
        {
            var tiles = protoMan.EnumeratePrototypes<ContentTileDefinition>()
                .Where(t => t.ID.StartsWith("FloorAbyss")).ToList();
            Assert.That(tiles.Count(t => !t.ID.StartsWith("FloorAbyssHabitat")), Is.EqualTo(18));
            Assert.That(tiles.Count(t => t.ID.StartsWith("FloorAbyssHabitat")), Is.EqualTo(16));

            foreach (var tile in tiles)
            {
                Assert.That(tileMan.TryGetDefinition(tile.TileId, out _), Is.True, tile.ID);
                if (tile.ID.StartsWith("FloorAbyssHabitat"))
                {
                    Assert.That(tile.ItemDropPrototypeName, Does.StartWith("FloorTileItemAbyssHabitat"), tile.ID);
                    Assert.That(protoMan.HasIndex<EntityPrototype>(tile.ItemDropPrototypeName), Is.True, tile.ID);
                }
            }

            foreach (var wall in Walls)
                Assert.That(protoMan.HasIndex<EntityPrototype>(wall), Is.True, wall);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task HabitatTileItemPlacesTile()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var protoMan = server.ResolveDependency<IPrototypeManager>();

        await server.WaitAssertion(() =>
        {
            var item = protoMan.Index<EntityPrototype>("FloorTileItemAbyssHabitatDeckTeal");
            Assert.That(item.TryGetComponent<Content.Shared.Item.ItemComponent>(out _, server.ResolveDependency<IComponentFactory>()), Is.True);
            Assert.That(item.TryGetComponent<Content.Shared.Tiles.FloorTileComponent>(out var floor, server.ResolveDependency<IComponentFactory>()), Is.True);
            Assert.That(floor!.Outputs!.Select(o => o.ToString()), Does.Contain("FloorAbyssHabitatDeckTeal"));
        });

        await pair.CleanReturnAsync();
    }
}
