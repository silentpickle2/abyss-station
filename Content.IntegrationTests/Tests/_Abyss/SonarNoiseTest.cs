using Content.Server._Abyss.Noise;
using Content.Server._Abyss.Sonar;
using Content.Shared._Abyss.Flood;
using Content.Shared._Abyss.Noise;
using Content.Shared._Abyss.Sonar;
using Content.Shared.Shuttles.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._Abyss;

[TestFixture]
public sealed class SonarNoiseTest
{
    [TestPrototypes]
    private const string Prototypes = @"
- type: entity
  id: AbyssTestNoiseSource
  components:
  - type: NoiseEmitter
    baseNoise: 50
    radius: 20

- type: entity
  id: AbyssTestSonarConsole
  components:
  - type: RadarConsole
    maxRange: 200
";

    [Test]
    public async Task NoiseEmitterValuesDecayAndLoudestQuery()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var mapSys = entMan.System<SharedMapSystem>();
        var noise = entMan.System<NoiseSystem>();

        EntityUid quiet = default, loud = default;
        MapId mapId = default;

        await server.WaitPost(() =>
        {
            mapSys.CreateMap(out mapId);
            quiet = entMan.SpawnEntity("AbyssTestNoiseSource", new MapCoordinates(15f, 0f, mapId));
            loud = entMan.SpawnEntity("AbyssTestNoiseSource", new MapCoordinates(2f, 0f, mapId));
            entMan.GetComponent<NoiseEmitterComponent>(loud).BaseNoise = 80f;
        });

        await server.WaitAssertion(() =>
        {
            Assert.That(noise.GetNoise(quiet), Is.EqualTo(50f));
            Assert.That(noise.TryGetLoudestNoise(new MapCoordinates(0f, 0f, mapId), 100f, out var source, out var level), Is.True);
            Assert.That(source, Is.EqualTo(loud));
            Assert.That(level, Is.EqualTo(80f * (1f - 2f / 20f)).Within(0.01f));

            // Hearing range limits what can be heard.
            Assert.That(noise.TryGetLoudestNoise(new MapCoordinates(0f, 0f, mapId), 1f, out _, out _), Is.False);
            // Outside every emitter radius.
            Assert.That(noise.TryGetLoudestNoise(new MapCoordinates(100f, 0f, mapId), 500f, out _, out _), Is.False);

            noise.AddSpike(quiet, 40f, 20f, 2f);
            Assert.That(noise.GetNoise(quiet), Is.EqualTo(90f));
        });

        // Spike decays over its duration, leaving only the base noise.
        await server.WaitRunTicks(server.CfgMan.GetCVar(Robust.Shared.CVars.NetTickrate) * 3);

        await server.WaitAssertion(() =>
        {
            Assert.That(noise.GetNoise(quiet), Is.EqualTo(50f).Within(0.01f));
            entMan.GetComponent<NoiseEmitterComponent>(quiet).Active = false;
            Assert.That(noise.GetNoise(quiet), Is.EqualTo(0f));
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SonarPingBoostsRangeTemporarilyAndRespectsCooldown()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var mapSys = entMan.System<SharedMapSystem>();
        var sonar = entMan.System<SonarSystem>();
        var noise = entMan.System<NoiseSystem>();
        var tickRate = server.CfgMan.GetCVar(Robust.Shared.CVars.NetTickrate);

        EntityUid console = default;

        await server.WaitPost(() =>
        {
            var map = mapSys.CreateMap(out var mapId);
            entMan.AddComponent<OceanWaterComponent>(map);
            console = entMan.SpawnEntity("AbyssTestSonarConsole", new MapCoordinates(0f, 0f, mapId));
        });

        // Sonar is attached on the next scan.
        await server.WaitRunTicks((int) (tickRate * 1.5f));

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.HasComponent<SonarConsoleComponent>(console));
            Assert.That(entMan.GetComponent<RadarConsoleComponent>(console).MaxRange, Is.EqualTo(120f).Within(0.01f));

            var comp = entMan.GetComponent<SonarConsoleComponent>(console);
            Assert.That(sonar.TryPing((console, comp)), Is.True);
            Assert.That(entMan.GetComponent<RadarConsoleComponent>(console).MaxRange, Is.EqualTo(300f).Within(0.01f));
            // Cooldown blocks an immediate second ping.
            Assert.That(sonar.TryPing((console, comp)), Is.False);
            // The ping makes the console noisy.
            Assert.That(noise.GetNoise(console), Is.GreaterThan(50f));
        });

        // Past the ping duration, before the cooldown ends.
        await server.WaitRunTicks((int) (tickRate * 5.5f));

        await server.WaitAssertion(() =>
        {
            var comp = entMan.GetComponent<SonarConsoleComponent>(console);
            Assert.That(entMan.GetComponent<RadarConsoleComponent>(console).MaxRange, Is.EqualTo(120f).Within(0.01f));
            Assert.That(sonar.TryPing((console, comp)), Is.False);
        });

        await server.WaitRunTicks((int) (tickRate * 3f));

        await server.WaitAssertion(() =>
        {
            var comp = entMan.GetComponent<SonarConsoleComponent>(console);
            Assert.That(sonar.TryPing((console, comp)), Is.True);
        });

        await pair.CleanReturnAsync();
    }
}
