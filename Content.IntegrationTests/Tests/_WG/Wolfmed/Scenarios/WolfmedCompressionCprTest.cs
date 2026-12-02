#nullable enable
using System;
using System.Linq;
using System.Threading.Tasks;
using Content.IntegrationTests.Fixtures;
using Content.Server._WG.Wolfmed.Life;
using Content.Server.Medical.CPR;
using Content.Shared._WG.Biotype;
using Content.Shared._WG.Wolfmed.Life;
using Content.Shared.Damage;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Mobs.Systems;
using Content.Shared.Preferences;
using Content.Shared.Verbs;
using NUnit.Framework;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WG.Wolfmed.Scenarios;

/// <summary>
/// CPR with no lungs at one end is chest compressions alone: every species gives it, a body with a heart and no lungs
/// takes it, and a machine does not. The shipped clocks, nothing pinned: compressions halve the arrest drain and hold
/// the brain at 0.25, under the damage line, so brain death is about 29 minutes from a full brain against about 7.5
/// with no hands on the chest, and a drain of the airway keeps its rate under them.
/// </summary>
[TestFixture]
[TestOf(typeof(WolfmedRevivalSystem))]
public sealed class WolfmedCompressionCprTest : WolfmedGameTest
{
    private const string Human = "MobHuman";
    private const string Shadekin = "MobShadekin";
    private const string Ipc = "MobIPC";
    private const string Synth = "MobSynth";
    private const string Skeleton = "MobSkeletonPerson";

    /// <summary>Species entries that are animals or a chassis picker, left without the verb on purpose.</summary>
    private static readonly string[] LeftOut = { "Monkey", "Kobold", "Cyborg" };

    /// <summary>One body per prototype in a room with air, or without.</summary>
    private async Task<(WolfmedScenario Scenario, EntityUid[] Bodies)> Ward(bool air, params string[] prototypes)
    {
        var map = await CreateTestMap();
        var s = new WolfmedScenario(SEntMan);
        var bodies = new EntityUid[prototypes.Length];

        await Server.WaitPost(() =>
        {
            s.SetAir(map.MapUid, air);
            s.KeepGrid(map.Grid);
            for (var i = 0; i < prototypes.Length; i++)
            {
                bodies[i] = SEntMan.SpawnEntity(prototypes[i], map.GridCoords);
            }
        });
        await RunSeconds(2);
        return (s, bodies);
    }

    [Test]
    public async Task EverySpeciesGivesCprTest()
    {
        await Server.WaitAssertion(() =>
        {
            var prototypes = Server.ResolveDependency<IPrototypeManager>();
            var training = SEntMan.ComponentFactory.GetComponentName(typeof(CPRTrainingComponent));
            Assert.Multiple(() =>
            {
                foreach (var species in prototypes.EnumeratePrototypes<SpeciesPrototype>())
                {
                    if (LeftOut.Contains(species.ID))
                        continue;

                    Assert.That(prototypes.Index<EntityPrototype>(species.Prototype).Components.ContainsKey(training),
                        $"{species.ID} ({species.Prototype}) cannot give CPR.");
                }
            });
        });
    }

    [Test]
    public async Task LungsDecideWhatCprIsWorthTest()
    {
        var (s, bodies) = await Ward(true, Human, Human, Shadekin, Shadekin, Ipc, Synth, Skeleton, Human);
        var (human, other, shadekin, kin, ipc, synth, skeleton, synthetic) =
            (bodies[0], bodies[1], bodies[2], bodies[3], bodies[4], bodies[5], bodies[6], bodies[7]);

        await Server.WaitPost(() => SEntMan.System<SharedHumanoidAppearanceSystem>()
            .LoadProfile(synthetic, HumanoidCharacterProfile.RandomWithSpecies("Human").WithBiotype(WGBiotype.Synthetic)));
        await RunSeconds(1);

        await Server.WaitAssertion(() =>
        {
            WolfmedCprKind Kind(EntityUid rescuer, EntityUid patient) => s.Revival.GetCprKind(rescuer, patient);
            Assert.Multiple(() =>
            {
                Assert.That(Kind(other, human), Is.EqualTo(WolfmedCprKind.Full));

                // No lungs in the rescuer: no breaths to give.
                Assert.That(Kind(shadekin, human), Is.EqualTo(WolfmedCprKind.Compressions));
                Assert.That(Kind(ipc, human), Is.EqualTo(WolfmedCprKind.Compressions));
                Assert.That(Kind(synth, human), Is.EqualTo(WolfmedCprKind.Compressions));
                Assert.That(Kind(skeleton, human), Is.EqualTo(WolfmedCprKind.Compressions));
                Assert.That(Kind(synthetic, human), Is.EqualTo(WolfmedCprKind.Compressions));
                Assert.That(SEntMan.HasComponent<CPRTrainingComponent>(synthetic), "a synthetic body lost the CPR verb.");

                // No lungs in the patient: a heart is still a heart.
                Assert.That(Kind(human, shadekin), Is.EqualTo(WolfmedCprKind.Compressions));
                Assert.That(Kind(kin, shadekin), Is.EqualTo(WolfmedCprKind.Compressions));

                // No lungs and no brain on the oxygen clock: nothing for hands to do.
                Assert.That(Kind(human, ipc), Is.EqualTo(WolfmedCprKind.None));
                Assert.That(Kind(human, synth), Is.EqualTo(WolfmedCprKind.None));
                Assert.That(Kind(human, synthetic), Is.EqualTo(WolfmedCprKind.None));
                Assert.That(Kind(human, skeleton), Is.EqualTo(WolfmedCprKind.None));
            });
        });
    }

    [TestCase(Human)]
    [TestCase(Shadekin)]
    public async Task CompressionsHoldTheBrainUnderTheLineTest(string prototype)
    {
        var (s, bodies) = await Ward(true, prototype);
        var body = bodies[0];

        await Server.WaitAssertion(() =>
        {
            Assert.That(s.Life.StartArrest(body, "oxygen"), Is.True);
            Assert.That(s.Revival.StartCpr(body, TimeSpan.FromMinutes(60), breaths: false), Is.True);
            Assert.That(s.Life.InCpr(body) && !s.Life.InCprWithBreaths(body), "the compressions came with breaths.");
            var brain = s.Life.GetBrainOrgan(body);
            Assert.That(brain, Is.Not.Null);
            var whole = brain!.Value.Comp.Health;

            // Half the drain: twice as long to the damage line as a bare arrest's 108 s.
            var toLine = s.Advance(body, 900, _ => s.Life.GetOxygenation(body) < 0.4f);
            var toHold = toLine + s.Advance(body, 900, _ => s.Life.GetOxygenation(body) <= 0.2501f);
            s.Advance(body, 120);
            Assert.Multiple(() =>
            {
                Assert.That(toLine, Is.InRange(205, 228), "compressions did not halve the arrest drain.");
                Assert.That(s.Life.GetOxygenation(body), Is.EqualTo(0.25f).Within(0.01f), "compressions did not hold the brain at 0.25.");
                Assert.That(brain.Value.Comp.Health, Is.LessThan(whole), "a brain held under the damage line lost nothing.");
                Assert.That(s.Life.GetBrainDeathSeconds(body), Is.Not.Null, "the analyzer has no countdown under compressions alone.");
                Assert.That(s.Life.InArrest(body), Is.True, "compressions restarted the heart.");
            });

            var dead = toHold + 120 + s.Advance(body, 3600, _ => s.Life.IsBrainDead(body));
            TestContext.Out.WriteLine($"CompressionsHoldTheBrainUnderTheLineTest({prototype}): a {whole} brain, damage line at {toLine} s, " +
                                      $"the hold at {toHold} s, brain dead at {dead} s.");
            Assert.That(s.Life.IsBrainDead(body), Is.True, "the brain never died under compressions alone.");
            Assert.That(dead, Is.InRange(1650, 1850), "brain death under compressions alone is not about 29 minutes out.");
        });
    }

    [Test]
    public async Task CompressionsLeaveTheAirwayItsDrainTest()
    {
        var (s, bodies) = await Ward(false, Human);
        var body = bodies[0];

        var suffocating = false;
        for (var second = 0; second < 30 && !suffocating; second++)
        {
            await RunSeconds(1);
            await Server.WaitPost(() => suffocating = s.Breathing.IsSuffocating(body));
        }

        Assert.That(suffocating, Is.True, "the respirator never ran short.");

        await Server.WaitAssertion(() =>
        {
            // Past the point where suffocation drains at its full rate.
            var missing = 100f - s.Damage(body, "Asphyxiation").Float();
            if (missing > 0f)
                SEntMan.System<DamageableSystem>().TryChangeDamage(body, WolfmedScenario.Spec("Asphyxiation", missing), ignoreResistances: true);

            var brain = s.Life.GetBrain(body);
            Assert.That(brain, Is.Not.Null);
            var bare = s.Life.DrainRate(body, brain!.Value);
            Assert.That(bare, Is.GreaterThan(0f), "an airless room drains nothing.");

            Assert.That(s.Revival.StartCpr(body, TimeSpan.FromMinutes(10), breaths: false), Is.True);
            var pressed = s.Life.DrainRate(body, brain.Value);

            Assert.That(s.Revival.StartCpr(body, TimeSpan.FromMinutes(10)), Is.True);
            var breathed = s.Life.DrainRate(body, brain.Value);

            TestContext.Out.WriteLine($"CompressionsLeaveTheAirwayItsDrainTest: no air drains {bare}/s, {pressed}/s under compressions, " +
                                      $"{breathed}/s under CPR with breaths.");
            Assert.Multiple(() =>
            {
                Assert.That(pressed, Is.EqualTo(bare).Within(0.0001f), "chest compressions slowed a drain that is the airway's.");
                Assert.That(breathed, Is.EqualTo(0f), "rescue breaths did not answer for the airway.");
            });
        });
    }

    [Test]
    public async Task TheVerbGivesWhatTheRescuerHasTest()
    {
        var (s, bodies) = await Ward(true, Human, Ipc, Human);
        var (patient, ipc, human) = (bodies[0], bodies[1], bodies[2]);
        var mobState = SEntMan.System<MobStateSystem>();

        await Server.WaitAssertion(() =>
        {
            Assert.That(s.Life.StartArrest(patient, "oxygen", atOnce: true), Is.True);
            s.Advance(patient, 5);
            Assert.That(mobState.IsAlive(patient), Is.False, "an arrested body is still up.");
            Press(ipc, patient);
        });

        // One cycle of the do-after, and the next one is under way.
        await RunSeconds(5);
        await Server.WaitAssertion(() =>
        {
            Assert.That(s.Life.InCpr(patient), Is.True, "an IPC's hands did nothing.");
            Assert.That(s.Life.InCprWithBreaths(patient), Is.False, "an IPC gave rescue breaths.");
            Press(human, patient);
        });

        // A second rescuer with lungs brings the breaths; the first one's compressions do not take them away.
        await RunSeconds(5);
        await Server.WaitAssertion(() =>
        {
            Assert.That(s.Life.InCprWithBreaths(patient), Is.True, "a rescuer with lungs gave no breaths.");
        });
    }

    private void Press(EntityUid rescuer, EntityUid patient)
    {
        var verbs = SEntMan.System<SharedVerbSystem>();
        var name = Server.ResolveDependency<ILocalizationManager>().GetString("cpr-verb");
        var verb = verbs.GetLocalVerbs(patient, rescuer, typeof(InnateVerb)).FirstOrDefault(v => v.Text == name);
        Assert.That(verb, Is.Not.Null, $"{SEntMan.ToPrettyString(rescuer)} has no CPR verb on the patient.");
        verbs.ExecuteVerb(verb!, rescuer, patient);
    }
}
