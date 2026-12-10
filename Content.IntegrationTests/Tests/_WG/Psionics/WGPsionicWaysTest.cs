using System.Linq;
using System.Numerics;
using Content.Server._WG.Psionics;
using Content.Server._WG.Psionics.Ways;
using Content.Shared._WG.Psionics.Ways;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Mind;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._WG.Psionics;

/// <summary>The ways in: the Still Mind trait, the quiescent lobe and the relic each leave a latent, and none takes a synthetic.</summary>
[TestFixture]
[TestOf(typeof(WGPsionicWaysSystem))]
public sealed class WGPsionicWaysTest
{
    private const string Slot = "psionic_lobe";

    [Test]
    public async Task StillMindWakesALatentButNotASynthetic()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        var ways = server.System<WGPsionicWaysSystem>();

        await server.WaitAssertion(() =>
        {
            var human = entMan.SpawnEntity("MobHuman", new MapCoordinates(new Vector2(200f, 200f), map.MapId));
            var synth = entMan.SpawnEntity("MobIPC", new MapCoordinates(new Vector2(205f, 200f), map.MapId));
            entMan.AddComponent<WGStillMindComponent>(human);
            entMan.AddComponent<WGStillMindComponent>(synth);

            Assert.That(psionics.IsPsion(human), "the Still Mind trait didn't make a latent.");
            Assert.That(entMan.GetComponent<Content.Shared._WG.Psionics.WGPsionComponent>(human).Rank, Is.Zero, "the trait made more than a latent.");
            Assert.That(psionics.IsPsion(synth), Is.False, "the Still Mind trait woke a synthetic.");
            Assert.That(ways.TryWake(synth, "a test"), Is.False, "a synthetic was woken.");
            Assert.That(ways.TryWake(human, "a test"), Is.False, "a psion was woken twice.");

            entMan.DeleteEntity(human);
            entMan.DeleteEntity(synth);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task TheLobeWakesOneBodyAndIsSpent()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        var body = server.System<SharedBodySystem>();

        await server.WaitAssertion(() =>
        {
            var first = entMan.SpawnEntity("MobHuman", new MapCoordinates(new Vector2(-200f, 200f), map.MapId));
            var second = entMan.SpawnEntity("MobHuman", new MapCoordinates(new Vector2(-205f, 200f), map.MapId));
            var lobe = entMan.SpawnEntity("WGOrganPsionicLobe", new MapCoordinates(new Vector2(-200f, 202f), map.MapId));
            var lobeComp = entMan.GetComponent<WGPsionicLobeComponent>(lobe);

            var head = body.GetBodyChildrenOfType(first, BodyPartType.Head).First().Id;
            Assert.That(body.TryCreateOrganSlot(head, Slot, out _), "the head has no room for a lobe.");
            Assert.That(body.InsertOrgan(head, lobe, Slot), "the lobe couldn't be set.");
            Assert.That(psionics.IsPsion(first), "the lobe didn't wake the body it was set in.");
            Assert.That(lobeComp.Spent, "the lobe isn't spent.");
            var name = entMan.GetComponent<MetaDataComponent>(lobe).EntityName;

            Assert.That(body.RemoveOrgan(lobe), "the lobe couldn't be taken out.");
            Assert.That(psionics.IsPsion(first), "taking the lobe out undid it.");

            var otherHead = body.GetBodyChildrenOfType(second, BodyPartType.Head).First().Id;
            Assert.That(body.TryCreateOrganSlot(otherHead, Slot, out _));
            Assert.That(body.InsertOrgan(otherHead, lobe, Slot), "the spent lobe couldn't be set again.");
            Assert.That(psionics.IsPsion(second), Is.False, "a spent lobe woke a second body.");
            Assert.That(entMan.GetComponent<MetaDataComponent>(lobe).EntityName, Is.EqualTo(name));

            var synth = entMan.SpawnEntity("MobIPC", new MapCoordinates(new Vector2(-210f, 200f), map.MapId));
            var fresh = entMan.SpawnEntity("WGOrganPsionicLobe", new MapCoordinates(new Vector2(-210f, 202f), map.MapId));
            var synthHead = body.GetBodyChildrenOfType(synth, BodyPartType.Head).FirstOrDefault().Id;
            if (synthHead.IsValid() && body.TryCreateOrganSlot(synthHead, Slot, out _))
                body.InsertOrgan(synthHead, fresh, Slot);

            Assert.That(psionics.IsPsion(synth), Is.False, "the lobe woke a synthetic.");
            Assert.That(entMan.GetComponent<WGPsionicLobeComponent>(fresh).Spent, Is.False, "a lobe was spent on a synthetic.");

            entMan.DeleteEntity(first);
            entMan.DeleteEntity(second);
            entMan.DeleteEntity(synth);
            entMan.DeleteEntity(lobe);
            entMan.DeleteEntity(fresh);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task TheRelicWakesTheMindedNearIt()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        var relic = server.System<WGXAEStillnessSystem>();
        var minds = server.System<SharedMindSystem>();

        await server.WaitAssertion(() =>
        {
            var node = entMan.SpawnEntity("WGXenoArtifactStillness", MapCoordinates.Nullspace);
            Assert.That(entMan.HasComponent<WGXAEStillnessComponent>(node), "the relic's node has no effect.");
            entMan.DeleteEntity(node);

            var at = new MapCoordinates(new Vector2(200f, -200f), map.MapId);
            var minded = Minded(entMan, minds, new MapCoordinates(new Vector2(201f, -200f), map.MapId), "MobHuman");
            var mindless = entMan.SpawnEntity("MobHuman", new MapCoordinates(new Vector2(199f, -200f), map.MapId));
            var far = Minded(entMan, minds, new MapCoordinates(new Vector2(210f, -200f), map.MapId), "MobHuman");
            var synth = Minded(entMan, minds, new MapCoordinates(new Vector2(200f, -201f), map.MapId), "MobIPC");

            Assert.That(relic.Wake(at, 4f, 0f), Is.Zero, "the relic woke someone at no chance.");
            Assert.That(psionics.IsPsion(minded), Is.False);

            Assert.That(relic.Wake(at, 4f, 1f), Is.EqualTo(1), "the relic should wake exactly the one minded person near it.");
            Assert.That(psionics.IsPsion(minded), "the relic didn't wake a minded person beside it.");
            Assert.That(psionics.IsPsion(mindless), Is.False, "the relic woke a body with no mind.");
            Assert.That(psionics.IsPsion(far), Is.False, "the relic reached too far.");
            Assert.That(psionics.IsPsion(synth), Is.False, "the relic woke a synthetic.");

            foreach (var mob in new[] { minded, mindless, far, synth })
            {
                if (minds.TryGetMind(mob, out var mind, out _))
                    entMan.DeleteEntity(mind);

                entMan.DeleteEntity(mob);
            }
        });

        await pair.CleanReturnAsync();
    }

    private static EntityUid Minded(IEntityManager entMan, SharedMindSystem minds, MapCoordinates at, string proto)
    {
        var mob = entMan.SpawnEntity(proto, at);
        var mind = minds.CreateMind(null);
        minds.TransferTo(mind, mob);
        return mob;
    }
}
