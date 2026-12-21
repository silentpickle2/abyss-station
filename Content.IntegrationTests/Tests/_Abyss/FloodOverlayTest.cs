using Robust.Shared.Maths;
using Robust.Shared.GameObjects;
using Content.Server._Abyss.Flood;
using Content.Shared._Abyss.Flood;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;

namespace Content.IntegrationTests.Tests._Abyss;

[TestFixture]
public sealed class FloodOverlayTest
{
    [Test]
    public async Task OverlayChunksAndMovementModifier()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var testMap = await pair.CreateTestMap();

        var overlay = entMan.System<Content.Server._Abyss.Flood.FloodOverlaySystem>();
        var tile = new Robust.Shared.Maths.Vector2i(3, 9);
        var level = FloodConstants.NetworkLevels;

        await server.WaitPost(() => overlay.OnWaterLevelChanged(testMap.Grid, tile, level));

        var comp = entMan.GetComponent<FloodTileOverlayComponent>(testMap.Grid);
        var chunkIndex = SharedFloodOverlaySystem.GetChunkIndex(tile);
        Assert.That(comp.Chunks.ContainsKey(chunkIndex));
        Assert.That(overlay.GetQuantizedLevel(comp, tile), Is.EqualTo(level));
        Assert.That(overlay.GetNetworkedLevel(testMap.Grid, tile), Is.EqualTo(1f));

        await server.WaitPost(() =>
        {
            var mob = entMan.Spawn();
            entMan.EnsureComponent<MovementSpeedModifierComponent>(mob);
            var xform = entMan.System<SharedTransformSystem>();
            xform.SetCoordinates(mob, new Robust.Shared.Map.EntityCoordinates(testMap.Grid, new System.Numerics.Vector2(3.5f, 9.5f)));
            entMan.System<MovementSpeedModifierSystem>().RefreshMovementSpeedModifiers(mob);
            var move = entMan.GetComponent<MovementSpeedModifierComponent>(mob);
            Assert.That(move.WalkSpeedModifier, Is.LessThan(1f));
            Assert.That(move.WalkSpeedModifier, Is.EqualTo(FloodMovementSystem.FullFloodSpeedModifier).Within(0.01f));
        });

        await server.WaitPost(() => overlay.OnWaterLevelChanged(testMap.Grid, tile, 0));
        Assert.That(comp.Chunks, Is.Empty);

        await pair.CleanReturnAsync();
    }
}
