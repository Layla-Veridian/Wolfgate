using System.Numerics;
using Content.Server._WG.Psionics;
using Content.Server._WG.Psionics.Perception;
using Content.Shared.Hands.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._WG.Psionics;

/// <summary>Only transfers and new mutual links spend a Hold.</summary>
[TestFixture]
[TestOf(typeof(WGEsperBenchSystem))]
public sealed class WGEsperBenchTest
{
    [Test]
    public async Task BenchConservesHeatAndOnlyChargesForTransfers()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        await server.WaitAssertion(() =>
        {
            server.System<SharedMapSystem>().SetTile(map.Grid.Owner, map.Grid.Comp, new Vector2i(1, 0), map.Tile.Tile);
            var at = new EntityCoordinates(map.Grid, 1.5f, 0.5f);
            var user = entities.SpawnEntity("MobHuman", at);
            var bench = entities.SpawnEntity("WGEsperThermalBench", new EntityCoordinates(map.Grid, 0.5f, 0.5f));
            var sink = entities.SpawnEntity("WGEsperHeatSink", at);
            var psion = psionics.MakePsion(user, 4, "WGPsionicKinesis", "WGPsionicEcho");
            psionics.SetHolds(psion, 3);
            var hot = entities.GetComponent<WGTestReservoirComponent>(bench);
            var cold = entities.GetComponent<WGTestReservoirComponent>(sink);
            const string power = "WGPsionicExchange";

            Assert.That(server.System<SharedHandsSystem>().TryPickupAnyHand(user, sink));
            Assert.That(psionics.TryCast(psion, power, bench, null), Is.False, "A loose bench accepted a cast.");
            Assert.That((hot.Joules, cold.Joules, psion.Comp.Holds), Is.EqualTo((90000, 20000, 3)));
            server.System<SharedTransformSystem>().AnchorEntity(bench);
            Assert.That(psionics.TryCast(psion, power, bench, null));
            Assert.That((hot.Joules, cold.Joules, psion.Comp.Holds), Is.EqualTo((70000, 40000, 2)));
            Assert.That(psionics.TryCast(psion, power, bench, null));
            Assert.That((hot.Joules, cold.Joules, psion.Comp.Holds), Is.EqualTo((55000, 55000, 1)));
            Assert.That(psionics.TryCast(psion, power, bench, null), Is.False);
            Assert.That((hot.Joules, cold.Joules, psion.Comp.Holds), Is.EqualTo((55000, 55000, 1)));

            entities.DeleteEntity(sink);
            entities.DeleteEntity(bench);
            entities.DeleteEntity(user);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task PairNeedsAFreePadAndOneInHand()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        await server.WaitAssertion(() =>
        {
            var at = new MapCoordinates(new Vector2(80, 80), map.MapId);
            var user = entities.SpawnEntity("MobHuman", at);
            var first = entities.SpawnEntity("WGEsperRelayPad", at);
            var second = entities.SpawnEntity("WGEsperRelayPad", new MapCoordinates(new Vector2(81, 80), map.MapId));
            var psion = psionics.MakePsion(user, 1, "WGPsionicKinesis");
            psionics.SetHolds(psion, 2);
            Assert.That(psionics.TryCast(psion, "WGPsionicPair", second, null), Is.False);
            Assert.That(psion.Comp.Holds, Is.EqualTo(2));
            Assert.That(server.System<SharedHandsSystem>().TryPickupAnyHand(user, first));
            Assert.That(psionics.TryCast(psion, "WGPsionicPair", second, null));
            Assert.That(entities.GetComponent<WGRelayPadComponent>(first).Partner, Is.EqualTo(second));
            Assert.That(entities.GetComponent<WGRelayPadComponent>(second).Partner, Is.EqualTo(first));
            Assert.That(psionics.TryCast(psion, "WGPsionicPair", second, null), Is.False);
            Assert.That(psion.Comp.Holds, Is.EqualTo(1));
            entities.DeleteEntity(first);
            entities.DeleteEntity(second);
            entities.DeleteEntity(user);
        });
        await pair.CleanReturnAsync();
    }
}
