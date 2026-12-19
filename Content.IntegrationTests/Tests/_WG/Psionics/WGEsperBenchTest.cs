using System.Numerics;
using Content.Server._WG.Psionics;
using Content.Server._WG.Psionics.Perception;
using Content.Shared.Hands.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._WG.Psionics;

/// <summary>Only a new mutual link spends a Hold. No flags or data are taken from another character.</summary>
[TestFixture]
[TestOf(typeof(WGEsperBenchSystem))]
public sealed class WGEsperBenchTest
{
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
