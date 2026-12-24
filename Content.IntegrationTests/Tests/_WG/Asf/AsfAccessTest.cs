using System.Linq;
using Content.Shared._Mono.Company;
using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Content.Shared.Roles;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WG.Asf;

/// <summary>Checks which ASF ID cards open which Lantern Post doors and lockers, and that every ASF role can use the shipyard console.</summary>
[TestFixture]
public sealed class AsfAccessTest
{
    private static readonly string[] Roles = ["WGAsfEnvoy", "WGAsfConcord", "WGAsfEnforcer", "WGAsfFieldResearcher", "WGAsfColonist"];

    private static readonly string[] Pathfinders = ["WGAsfSurveyor", "WGAsfFieldResearcher", "WGAsfPilot", "WGAsfRecovery"];
    private static readonly string[] Wardens = ["WGAsfEnforcer", "WGAsfEscort", "WGAsfRescue"];
    private static readonly string[] Concord = ["WGAsfWatchOfficer", "WGAsfDiplomat", "WGAsfMedic", "WGAsfHandler"];
    private static readonly string[] Stewards = ["WGAsfEngineer", "WGAsfQuartermaster", "WGAsfCook", "WGAsfColonist"];

    /// <summary>Every ASF ID card, without its "IDCard" ending.</summary>
    private static readonly string[] Cards = ["WGAsfEnvoy", .. Concord, .. Pathfinders, .. Stewards, .. Wardens];

    /// <summary>Lock, then the ID cards that open it.</summary>
    private static readonly (string Target, string[] Allowed)[] Locks =
    [
        ("WGAsfAirlock", Cards),
        ("WGAsfAirlockBridge", ["WGAsfEnvoy", "WGAsfWatchOfficer", .. Pathfinders, .. Wardens]),
        ("WGAsfAirlockSecurity", ["WGAsfEnvoy", .. Wardens]),
        ("WGAsfLockerSecurity", ["WGAsfEnvoy", .. Wardens]),
        ("WGAsfAirlockCommand", ["WGAsfEnvoy"]),
        ("WGAsfAirlockInfirmary", ["WGAsfEnvoy", .. Concord, "WGAsfRescue"]),
        ("WGAsfAirlockEsperLab", ["WGAsfEnvoy", .. Concord]),
        ("WGAsfAirlockHangar", ["WGAsfEnvoy", .. Pathfinders, "WGAsfEscort", "WGAsfRescue"]),
        ("WGAsfAirlockEngineering", ["WGAsfEnvoy", .. Stewards]),
    ];

    private static readonly EntProtoId ShipyardConsole = "WGAsfComputerShipyard";

    [Test]
    public async Task AsfCardsOpenTheirLocks()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.ResolveDependency<IEntityManager>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var factory = server.ResolveDependency<IComponentFactory>();
        var access = entities.System<AccessReaderSystem>();
        var map = await pair.CreateTestMap();

        await server.WaitAssertion(() =>
        {
            foreach (var id in Cards)
            {
                var card = entities.SpawnAttachedTo(id + "IDCard", map.GridCoords);
                foreach (var (target, allowed) in Locks)
                {
                    var lockEnt = entities.SpawnAttachedTo(target, map.GridCoords);
                    Assert.That(access.IsAllowed(card, lockEnt), Is.EqualTo(allowed.Contains(id)),
                        allowed.Contains(id) ? $"{id} should open {target}." : $"{id} shouldn't open {target}.");
                    entities.DeleteEntity(lockEnt);
                }
            }

            foreach (var role in Roles)
            {
                Assert.That(prototypes.Index<JobPrototype>(role).AssignedCompany.Id, Is.EqualTo("WGAsf"));
            }

            // A buyer's only ID card is in the console's slot while they buy, so the console must not check ID access.
            var console = prototypes.Index(ShipyardConsole);
            Assert.That(console.TryComp<AccessReaderComponent>(out _, factory), Is.False,
                $"{ShipyardConsole} checks ID access, which denies a buyer whose card is in its slot.");
            Assert.That(console.TryComp<CompanyAccessReaderComponent>(out var company, factory), Is.True);
            Assert.That(company!.RequiredCompanies.Select(c => c.Id), Does.Contain("WGAsf"));
        });

        await pair.CleanReturnAsync();
    }
}
