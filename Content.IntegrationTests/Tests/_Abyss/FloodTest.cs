using System.Collections.Generic;
using System.Linq;
using Robust.Shared.Maths;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using System.Numerics;
using Content.Server._Abyss.Flood;
using Content.Server.Atmos.Components;
using Content.Shared._Abyss.Flood;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;

namespace Content.IntegrationTests.Tests._Abyss;

[TestFixture]
public sealed class FloodTest
{
    private const string WallProto = "WallSolid";
    private const string FloorTile = "Plating";

    /// <summary>
    /// Builds a 5x5 walled room whose interior is 3x3, with its lower-left corner at <paramref name="origin"/>.
    /// Returns the wall entities by tile.
    /// </summary>
    private static Dictionary<Vector2i, EntityUid> BuildRoom(
        IEntityManager entMan,
        SharedMapSystem mapSys,
        SharedTransformSystem xformSys,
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
                {
                    var wall = entMan.SpawnEntity(WallProto, new EntityCoordinates(grid, pos + new Vector2(0.5f, 0.5f)));
                    walls[pos] = wall;
                }
            }
        }

        return walls;
    }

    [Test]
    public async Task BreachFloodsRoomAndSealedRoomStaysDry()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;

        var entMan = server.EntMan;
        var mapSys = entMan.System<SharedMapSystem>();
        var xformSys = entMan.System<SharedTransformSystem>();
        var flood = entMan.System<FloodSystem>();
        var tileMan = server.ResolveDependency<ITileDefinitionManager>();

        EntityUid map = default;
        Entity<MapGridComponent> grid = default;
        Dictionary<Vector2i, EntityUid> breachedWalls = default!;
        var breachedOrigin = Vector2i.Zero;
        var sealedOrigin = new Vector2i(10, 0);

        await server.WaitPost(() =>
        {
            map = mapSys.CreateMap(out var mapId);
            flood.MakeOcean(map, 300f);
            grid = mapSys.CreateGridEntity(mapId);
            entMan.EnsureComponent<GridAtmosphereComponent>(grid);

            breachedWalls = BuildRoom(entMan, mapSys, xformSys, tileMan, grid, breachedOrigin);
            BuildRoom(entMan, mapSys, xformSys, tileMan, grid, sealedOrigin);
        });

        // Let atmos settle with both rooms sealed.
        await server.WaitRunTicks(60);

        var breachedInterior = new Vector2i(2, 2);
        var sealedInterior = new Vector2i(12, 2);

        await server.WaitAssertion(() =>
        {
            Assert.That(flood.GetWaterLevel(grid, breachedInterior), Is.EqualTo(0f), "Sealed room must start dry.");
            Assert.That(flood.GetFloodedTiles(grid), Is.Empty);
        });

        // Breach: remove the left wall at the middle of the breached room.
        await server.WaitPost(() => entMan.DeleteEntity(breachedWalls[new Vector2i(0, 2)]));

        // 15 seconds of simulation.
        await server.WaitRunTicks(450);

        await server.WaitAssertion(() =>
        {
            Assert.That(flood.GetWaterLevel(grid, new Vector2i(0, 2)), Is.GreaterThan(0.5f), "Breach tile should flood.");
            Assert.That(flood.GetWaterLevel(grid, new Vector2i(1, 2)), Is.GreaterThan(0.3f), "Water should enter the room.");
            Assert.That(flood.GetWaterLevel(grid, breachedInterior), Is.GreaterThan(0.1f), "Water should reach the room interior.");
            Assert.That(flood.GetWaterLevel(grid, sealedInterior), Is.EqualTo(0f), "Sealed room must stay dry.");
            Assert.That(flood.GetFloodedTiles(grid).All(t => t.Tile.X < 5), "No flooding outside the breached room.");
        });

        // A long time later the room is essentially full.
        await server.WaitRunTicks(1500);
        await server.WaitAssertion(() =>
        {
            TestContext.Out.WriteLine("LEVELS: " + string.Join(", ", flood.GetFloodedTiles(grid).OrderBy(t => t.Tile.X).ThenBy(t => t.Tile.Y).Select(t => $"{t.Tile}={t.Level:0.00}")));
            Assert.That(flood.GetWaterLevel(grid, breachedInterior), Is.GreaterThan(0.9f));
            Assert.That(flood.GetWaterLevel(grid, sealedInterior), Is.EqualTo(0f));
        });

        await pair.CleanReturnAsync();
    }
}
