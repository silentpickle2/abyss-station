using Content.Server.GameTicking;
using Content.Server._Abyss.Flood;
using Content.Shared.Roles;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Abyss;

[TestFixture]
public sealed class OceanSectorTest
{
    [Test]
    public async Task MainMapIsOcean()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            DummyTicker = false,
            Dirty = true,
        });
        var server = pair.Server;
        var entMan = server.ResolveDependency<IEntityManager>();
        var ticker = entMan.System<GameTicker>();

        await server.WaitPost(() => ticker.RestartRound());
        await server.WaitRunTicks(5);

        await server.WaitAssertion(() =>
        {
            var map = entMan.System<SharedMapSystem>().GetMapOrInvalid(ticker.DefaultMap);
            Assert.That(entMan.HasComponent<OceanMapComponent>(map), "Main map should be an ocean map");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task RenamedJobsResolve()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var proto = server.ResolveDependency<IPrototypeManager>();
        var loc = server.ResolveDependency<ILocalizationManager>();

        var expected = new (string Job, string Name)[]
        {
            ("Captain", "Habitat Director"),
            ("HeadOfPersonnel", "Operations Chief"),
            ("ChiefEngineer", "Chief Engineer"),
            ("ChiefMedicalOfficer", "Chief Medical Officer"),
            ("ResearchDirector", "Research Director"),
            ("HeadOfSecurity", "Security Chief"),
            ("Quartermaster", "Logistics Officer"),
            ("StationRepresentative", "Corporate Liaison"),
            ("StationEngineer", "Hull Engineer"),
            ("AtmosphericTechnician", "Flood Control Technician"),
            ("Scientist", "Marine Researcher"),
            ("CargoTechnician", "Logistics Technician"),
            ("SalvageSpecialist", "Vent Miner"),
            ("SecurityOfficer", "Corporate Security Officer"),
            ("Sheriff", "Patrol Commander"),
            ("Deputy", "Patrol Deputy"),
            ("Pilot", "Sub Pilot"),
        };

        await server.WaitAssertion(() =>
        {
            foreach (var (job, name) in expected)
            {
                var jobProto = proto.Index<JobPrototype>(job);
                Assert.That(loc.GetString(jobProto.Name), Does.Contain(name), job);
            }
        });

        await pair.CleanReturnAsync();
    }
}
