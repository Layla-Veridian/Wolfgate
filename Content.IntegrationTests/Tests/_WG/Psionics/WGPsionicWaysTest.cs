using System.Linq;
using System.Numerics;
using System.Reflection;
using Content.Server._WG.Psionics;
using Content.Server._WG.Psionics.Persistence;
using Content.Server._WG.Psionics.Ways;
using Content.Shared._Shitmed.Medical.Surgery;
using Content.Shared._WG.Psionics.Ways;
using Content.Shared.Body.Organ;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Mind;
using Content.Shared.Standing;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WG.Psionics;

/// <summary>The ways in: the Still Mind trait, the quiescent lobe and the relic each leave a latent, and none takes a synthetic.</summary>
[TestFixture]
[TestOf(typeof(WGPsionicWaysSystem))]
public sealed class WGPsionicWaysTest
{
    private const string Slot = "psionic_lobe";
    private const string Carve = "WGSurgeryCarveLobeCavity";
    private const string Insert = "WGSurgeryInsertPsionicLobe";
    private const string Remove = "WGSurgeryRemovePsionicLobe";
    private const string StepCarve = "SurgeryStepOpenOrganSlot";
    private const string StepInsert = "SurgeryStepInsertOrgan";
    private const string StepRemove = "SurgeryStepRemoveOrgan";
    private const string StepSeal = "SurgeryStepSealOrganWound";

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

            // The line waits for a player. A saved record that makes them what they already were cancels it.
            var still = entMan.GetComponent<WGStillMindComponent>(human);
            Assert.That(still.Owed, "a body woken with nobody in it isn't owed its line.");
            Assert.That(entMan.GetComponent<WGStillMindComponent>(synth).Owed, Is.False, "a synthetic is owed the line.");
            var persistence = server.System<WGPsionicPersistenceSystem>();
            var row = WGPsionicPersistenceSystem.Snapshot(1, entMan.GetComponent<Content.Shared._WG.Psionics.WGPsionComponent>(human));
            row.Rank = 2;
            persistence.Apply(human, row);
            Assert.That(still.Owed, Is.False, "a psion remembered from an earlier round is told they have just woken.");
            Assert.That(entMan.GetComponent<Content.Shared._WG.Psionics.WGPsionComponent>(human).Rank, Is.EqualTo(2));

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

    [Test]
    public async Task ASurgeonCarvesTheCavityAndSetsTheLobe()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        var body = server.System<SharedBodySystem>();
        EntityUid surgeon = default, patient = default, lobe = default, head = default;

        await server.WaitAssertion(() =>
        {
            surgeon = entMan.SpawnEntity("MobHuman", map.GridCoords);
            patient = entMan.SpawnEntity("MobHuman", map.GridCoords);
            lobe = entMan.SpawnEntity("WGOrganPsionicLobe", map.GridCoords);
            head = body.GetBodyChildrenOfType(patient, BodyPartType.Head).First().Id;

            Assert.That(Valid(entMan, patient, head, Insert, StepInsert, surgeon), Is.False, "the lobe can be set before a cavity is carved.");
            Assert.That(Valid(entMan, patient, head, Remove, StepRemove, surgeon), Is.False, "a lobe that isn't there can be taken out.");
            var torso = body.GetBodyChildrenOfType(patient, BodyPartType.Torso).First().Id;
            Assert.That(Valid(entMan, patient, torso, Carve, StepCarve, surgeon), Is.False, "the cavity can be carved in the torso.");
            Assert.That(Valid(entMan, patient, head, Carve, StepCarve, surgeon), "carving the cavity was refused.");
            Step(entMan, surgeon, patient, head, Carve, StepCarve);
        });

        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            Assert.That(body.CanInsertOrgan(head, Slot), "carving left no room for a lobe.");
            Assert.That(Valid(entMan, patient, head, Carve, StepCarve, surgeon), Is.False, "a second cavity can be carved.");
            Assert.That(Valid(entMan, patient, head, Insert, StepInsert, surgeon), "setting the lobe was refused.");
            Step(entMan, surgeon, patient, head, Insert, StepInsert, lobe);
        });

        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.GetComponent<OrganComponent>(lobe).Body, Is.EqualTo(patient), "the lobe isn't in the patient.");
            Assert.That(psionics.IsPsion(patient), "a lobe set by surgery didn't wake the patient.");
            Assert.That(entMan.GetComponent<WGPsionicLobeComponent>(lobe).Spent, "the lobe isn't spent.");
            Assert.That(Valid(entMan, patient, head, Insert, StepSeal, surgeon), "sealing the wound was refused.");
            Step(entMan, surgeon, patient, head, Insert, StepSeal);
        });

        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            Assert.That(Valid(entMan, patient, head, Insert, StepInsert, surgeon), Is.False, "a second lobe can be set once the wound is sealed.");
            Assert.That(Valid(entMan, patient, head, Remove, StepRemove, surgeon), "taking the lobe out was refused.");
            Step(entMan, surgeon, patient, head, Remove, StepRemove);
        });

        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.GetComponent<OrganComponent>(lobe).Body, Is.Null, "the lobe is still in the patient.");
            Assert.That(psionics.IsPsion(patient), "taking the lobe out undid it.");
            entMan.DeleteEntity(surgeon);
            entMan.DeleteEntity(patient);
            entMan.DeleteEntity(lobe);
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>Whether the surgery system would let this surgeon do this step on this part of a patient lying down.</summary>
    private static bool Valid(IEntityManager entMan, EntityUid body, EntityUid part, string surgery, string step, EntityUid user)
    {
        entMan.System<StandingStateSystem>().Down(body, playSound: false);
        var method = typeof(SharedSurgerySystem).GetMethod("IsSurgeryValid", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null, "SharedSurgerySystem.IsSurgeryValid was not found.");
        var args = new object[] { body, part, new EntProtoId(surgery), new EntProtoId(step), user, null, null, null };
        return (bool) method!.Invoke(entMan.System<SharedSurgerySystem>(), args)!;
    }

    /// <summary>Does one step of a surgery, as its do-after would on finishing.</summary>
    private static void Step(IEntityManager entMan, EntityUid surgeon, EntityUid body, EntityUid part, string surgery, string step, params EntityUid[] tools)
    {
        var surgeries = entMan.System<SharedSurgerySystem>();
        var surgeryEnt = surgeries.GetSingleton(surgery);
        var stepEnt = surgeries.GetSingleton(step);
        Assert.That(surgeryEnt, Is.Not.Null, $"{surgery} has no singleton.");
        Assert.That(stepEnt, Is.Not.Null, $"{step} has no singleton.");
        var ev = new SurgeryStepEvent(surgeon, body, part, tools.ToList(), surgeryEnt!.Value);
        entMan.EventBus.RaiseLocalEvent(stepEnt!.Value, ref ev);
    }
}
