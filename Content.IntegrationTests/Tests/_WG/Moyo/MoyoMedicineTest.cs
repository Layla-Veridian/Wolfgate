#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Content.IntegrationTests.Tests._WG.Wolfmed;
using Content.Shared._Onyx.Wounds;
using Content.Server._WG.Moyo;
using Content.Server._WG.Wolfmed.Life;
using Content.Server.Medical;
using Content.Server.Body.Components;
using Content.Server.Body.Systems;
using Content.Shared._Mono.Traits.Physical;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._WG.Wolfmed.Compat;
using Content.Shared._WG.Wolfmed.Consciousness;
using Content.Shared._WG.Wolfmed.Life;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Damage;
using Content.Shared.FixedPoint;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Content.Shared.Stacks;
using Content.Shared.Traits;
using NUnit.Framework;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WG.Moyo;

/// <summary>
/// Moyo medicine, from the playtest of 2026-11-24: the analyzer told the medic to transfuse a patient no blood pack
/// could refill, and read "no oxygen" and "Not breathing" off a body that never breathed. The deep-blue pack refills
/// a Moyo and heals the Bloodloss the gap stood for and refuses anyone else; the analyzer and the explanation card
/// say it all in Moyo words. The membrane knits its own Brute and Burn for water, never deep-blue.
/// </summary>
[TestFixture]
public sealed class MoyoMedicineTest : WolfmedGameTest
{
    private static readonly ProtoId<TraitPrototype> PlateletFactories = "PlateletFactories";

    [Test]
    public async Task DeepBluePackRefillsAMoyoOnlyTest()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();
        var map = await CreateTestMap();
        var bloodstream = server.System<BloodstreamSystem>();
        var damageable = server.System<WolfmedDamageableSystem>();
        var deepBlue = server.System<WGMoyoDeepBlueSystem>();

        EntityUid moyo = default, human = default, pack = default;
        await server.WaitPost(() =>
        {
            moyo = SEntMan.SpawnEntity("WGMobMoyo", map.GridCoords);
            human = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
            pack = SEntMan.SpawnEntity("WGDeepBluePack", map.GridCoords);
        });
        await Pair.RunTicksSync(5);

        await server.WaitAssertion(() =>
        {
            var packComp = SEntMan.GetComponent<WGMoyoDeepBluePackComponent>(pack);
            var count = SEntMan.GetComponent<StackComponent>(pack).Count;

            // Bled by a third, with the Bloodloss ledger the bloodstream would have written for it.
            var blood = SEntMan.GetComponent<BloodstreamComponent>(moyo);
            FixedPoint2 maxBlood = blood.BloodMaxVolume;
            Assert.That(bloodstream.TryModifyBloodLevel(moyo, -(maxBlood.Float() / 3f)), "Could not bleed the Moyo.");
            damageable.ChangeDamage(moyo, new DamageSpecifier { DamageDict = { ["Bloodloss"] = FixedPoint2.New(50) } },
                ignoreResistances: true, interruptsDoAfters: false);
            var before = bloodstream.GetBloodLevelPercentage(moyo);
            var ledgerBefore = SEntMan.GetComponent<DamageableComponent>(moyo).Damage.DamageDict.GetValueOrDefault("Bloodloss").Float();
            Assert.That(ledgerBefore, Is.GreaterThan(0f), "The Bloodloss ledger did not take the entry.");

            Assert.That(deepBlue.CanTransfuse(human, null, false), Is.False, "A deep-blue pack found something to give a human.");
            Assert.That(deepBlue.Transfuse((pack, packComp), human), Is.EqualTo(0f), "A deep-blue pack went into a human.");

            var added = deepBlue.Transfuse((pack, packComp), moyo);
            var ledger = SEntMan.GetComponent<DamageableComponent>(moyo).Damage.DamageDict.GetValueOrDefault("Bloodloss").Float();
            Assert.Multiple(() =>
            {
                Assert.That(added, Is.EqualTo(packComp.Amount).Within(0.01f), "The pack did not give its full amount.");
                Assert.That(bloodstream.GetBloodLevelPercentage(moyo), Is.EqualTo(before + packComp.Amount / maxBlood.Float()).Within(0.01f),
                    "The deep-blue did not reach the bloodstream.");
                Assert.That(ledgerBefore - ledger, Is.EqualTo(packComp.Amount).Within(0.5f),
                    $"The Bloodloss ledger went from {ledgerBefore} to {ledger}; the pack should heal it a unit for a unit.");
                Assert.That(SEntMan.GetComponent<StackComponent>(pack).Count, Is.EqualTo(count - 1), "The pack was not spent.");
            });

            // Full: nothing to give.
            deepBlue.Refill(moyo, 1000f);
            Assert.That(deepBlue.CanTransfuse(moyo, null, false), Is.False, "A pack found room in a full Moyo.");
        });
    }

    /// <summary>
    /// The membrane knits itself: a hurt Moyo heals a little Brute and Burn a second for water, nothing while it bleeds,
    /// nothing once Parched, and never the Bloodloss its deep-blue gap stands for. The Platelet Factories trait is
    /// refused to the species, and taken off a Moyo that somehow has it.
    /// </summary>
    [Test]
    public async Task MembraneKnitsItselfForWaterTest()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();
        var map = await CreateTestMap();
        var bleeding = server.System<WoundBleedingSystem>();
        var damageable = server.System<WolfmedDamageableSystem>();
        var upstreamDamage = server.System<DamageableSystem>();
        var life = server.System<WolfmedLifeSystem>();
        var regeneration = server.System<WGMoyoRegenerationSystem>();
        var thirstSystem = server.System<ThirstSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();

        EntityUid moyo = default;
        await server.WaitPost(() => moyo = SEntMan.SpawnEntity("WGMobMoyo", map.GridCoords));
        await Pair.RunTicksSync(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(prototypes.Index(PlateletFactories).SpeciesBlacklist.Contains("WGMoyo"),
                "Platelet Factories is still offered to a Moyo.");

            var comp = SEntMan.GetComponent<WGMoyoRegenerationComponent>(moyo);
            var damage = SEntMan.GetComponent<DamageableComponent>(moyo);
            var thirst = SEntMan.GetComponent<ThirstComponent>(moyo);

            // A bruise, a burn and the Bloodloss of a deep-blue gap. Half a minute of knitting.
            damageable.ChangeDamage(moyo, new DamageSpecifier { DamageDict = { ["Blunt"] = FixedPoint2.New(20), ["Heat"] = FixedPoint2.New(20), ["Bloodloss"] = FixedPoint2.New(10) } },
                ignoreResistances: true);
            Assert.That(life.GetBleedRate(moyo), Is.EqualTo(0f), "A bruise and a burn should not bleed.");
            var totalBefore = damage.TotalDamage;
            var thirstBefore = thirst.CurrentThirst;
            for (var second = 0; second < 30; second++)
                regeneration.Heal((moyo, comp), damage, 1f);

            var blunt = damage.Damage.DamageDict.GetValueOrDefault("Blunt");
            var heat = damage.Damage.DamageDict.GetValueOrDefault("Heat");
            var points = (totalBefore - damage.TotalDamage).Float();
            Assert.Multiple(() =>
            {
                Assert.That(blunt.Float(), Is.InRange(8f, 19f), $"Blunt is at {blunt} after half a minute; the membrane should knit about 3 of it.");
                Assert.That(heat.Float(), Is.InRange(8f, 19f), $"Heat is at {heat} after half a minute; the membrane should knit about 3 of it.");
                Assert.That(damage.Damage.DamageDict.GetValueOrDefault("Bloodloss"), Is.EqualTo(FixedPoint2.New(10)), "Knitting restored deep-blue; only a pack and the body's own making do that.");
                Assert.That(thirstBefore - thirst.CurrentThirst, Is.EqualTo(points * 0.5f).Within(0.3f), $"Knitting {points} points cost {thirstBefore - thirst.CurrentThirst} thirst; it should cost half a point of water each.");
            });

            // Bleeding, nothing knits: the deep-blue has to stay in first.
            upstreamDamage.TryChangeDamage(moyo, new DamageSpecifier { DamageDict = { ["Slash"] = FixedPoint2.New(30) } },
                ignoreResistances: true, origin: null, targetPart: TargetBodyPart.Torso);
            Assert.That(life.GetBleedRate(moyo), Is.GreaterThan(0f), "A deep cut to the trunk should bleed.");
            for (var second = 0; second < 10; second++)
                regeneration.Heal((moyo, comp), damage, 1f);
            Assert.That(damage.Damage.DamageDict.GetValueOrDefault("Blunt"), Is.EqualTo(blunt), "The membrane knitted while the body bled.");
            Assert.That(bleeding.StopBodyBleeding(moyo), "The bleeding would not stop.");
        });

        await Pair.RunTicksSync(2);
        await server.WaitAssertion(() =>
        {
            var comp = SEntMan.GetComponent<WGMoyoRegenerationComponent>(moyo);
            var damage = SEntMan.GetComponent<DamageableComponent>(moyo);
            var thirst = SEntMan.GetComponent<ThirstComponent>(moyo);
            Assert.That(life.GetBleedRate(moyo), Is.EqualTo(0f), "The bleeding did not stop.");
            var blunt = damage.Damage.DamageDict.GetValueOrDefault("Blunt");
            regeneration.Heal((moyo, comp), damage, 1f);
            Assert.That(damage.Damage.DamageDict.GetValueOrDefault("Blunt"), Is.LessThan(blunt), "The membrane did not take up knitting once the bleeding stopped.");

            // Parched, there is no water to knit with.
            thirstSystem.SetThirst(moyo, thirst, thirst.ThirstThresholds[ThirstThreshold.Parched] - 1f);
            var heat = damage.Damage.DamageDict.GetValueOrDefault("Heat");
            regeneration.Heal((moyo, comp), damage, 1f);
            Assert.That(damage.Damage.DamageDict.GetValueOrDefault("Heat"), Is.EqualTo(heat), "A Parched membrane knitted.");

            SEntMan.AddComponent<PlateletFactoriesComponent>(moyo);
        });

        await Pair.RunTicksSync(2);
        await server.WaitAssertion(() =>
            Assert.That(SEntMan.HasComponent<PlateletFactoriesComponent>(moyo), Is.False, "A Moyo kept Platelet Factories on top of its own knitting."));
    }

    [Test]
    public async Task AnalyzerAndCardSpeakMoyoTest()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();
        var map = await CreateTestMap();
        var analyzer = server.System<HealthAnalyzerSystem>();
        var life = server.System<WolfmedLifeSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();

        EntityUid moyo = default, human = default;
        await server.WaitPost(() =>
        {
            moyo = SEntMan.SpawnEntity("WGMobMoyo", map.GridCoords);
            human = SEntMan.SpawnEntity("MobHuman", map.GridCoords);
        });
        await Pair.RunTicksSync(5);

        await server.WaitAssertion(() =>
        {
            foreach (var body in new[] { moyo, human })
                Assert.That(life.StartArrest(body, "oxygen", atOnce: true), "The fixture could not stop the heart.");
        });
        await Pair.RunSeconds(2);

        await server.WaitAssertion(() =>
        {
            var report = analyzer.BuildVitals(moyo);
            var control = analyzer.BuildVitals(human);
            Assert.That(report, Is.Not.Null, "The analyzer has no vitals for a Moyo.");
            Assert.That(control, Is.Not.Null, "The analyzer has no vitals for a human.");

            var state = WolfmedVitalsText.StateLine(report!);
            var vitals = WolfmedVitalsText.VitalsLine(report!);
            var controlState = WolfmedVitalsText.StateLine(control!);
            var controlVitals = WolfmedVitalsText.VitalsLine(control!);
            var rows = WolfmedExplanationCard.Rows(prototypes, SEntMan.GetComponent<WolfmedConsciousnessComponent>(moyo), null);
            var card = string.Join("\n", rows.Select(row => row.Text));
            var controlRows = WolfmedExplanationCard.Rows(prototypes, SEntMan.GetComponent<WolfmedConsciousnessComponent>(human), null);
            var controlCard = string.Join("\n", controlRows.Select(row => row.Text));
            Assert.Multiple(() =>
            {
                Assert.That(report!.Words, Is.EqualTo("moyo"), "The Moyo's vitals carry no species words.");
                Assert.That(controlState, Does.Contain("oxygen"), $"The human's state line reads {controlState}.");
                Assert.That(controlVitals, Does.Contain("Not breathing"), $"The human's vitals line reads {controlVitals}.");
                Assert.That(controlCard, Does.Contain("oxygen").And.Contain("Not breathing"), $"The human's card reads:\n{controlCard}");

                Assert.That(state, Does.Contain("deep-blue starved").And.Not.Contain("oxygen"), $"The Moyo's state line reads {state}.");
                Assert.That(vitals, Does.Not.Contain("breathing").IgnoreCase, $"The Moyo's vitals line reads {vitals}.");
                Assert.That(card, Does.Contain("deep-blue starved").And.Not.Contain("oxygen").And.Not.Contain("breathing"),
                    $"The Moyo's card reads:\n{card}");

                Assert.That(WolfmedVitalsText.Worded("wolfmed-vitals-aid-circulation", report.Words), Is.EqualTo("transfuse deep-blue"));
                Assert.That(WolfmedVitalsText.Worded("wolfmed-vitals-aid-circulation", null), Is.EqualTo("transfuse"));
                Assert.That(WolfmedVitalsText.Worded("wolfmed-vitals-aid-arrest", report.Words), Is.EqualTo(WolfmedVitalsText.Worded("wolfmed-vitals-aid-arrest", null)),
                    "A key with no Moyo string should fall back to the plain one.");
            });
        });
    }

    /// <summary>
    /// Wounds outlast the damage behind them: the knitting takes damage off faster than it closes wounds, and it used
    /// to stop at zero damage with Minor wounds left on every limb (playtest of 2026-11-30). It goes on, for the same
    /// water, until the last wound it can close has closed, and then costs nothing.
    /// </summary>
    [Test]
    public async Task MembraneKnitsUntilTheWoundsCloseTest()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();
        var map = await CreateTestMap();
        var bleeding = server.System<WoundBleedingSystem>();
        var upstreamDamage = server.System<DamageableSystem>();
        var life = server.System<WolfmedLifeSystem>();
        var regeneration = server.System<WGMoyoRegenerationSystem>();
        var thirstSystem = server.System<ThirstSystem>();

        EntityUid moyo = default;
        await server.WaitPost(() => moyo = SEntMan.SpawnEntity("WGMobMoyo", map.GridCoords));
        await Pair.RunTicksSync(5);

        await server.WaitAssertion(() =>
        {
            // Bruises and a burn over three parts, as a few hits leave them, and the bleeding staunched.
            foreach (var (part, type) in new[] { (TargetBodyPart.LeftArm, "Blunt"), (TargetBodyPart.RightLeg, "Blunt"), (TargetBodyPart.Torso, "Heat") })
            {
                upstreamDamage.TryChangeDamage(moyo, new DamageSpecifier { DamageDict = { [type] = FixedPoint2.New(15) } },
                    ignoreResistances: true, origin: null, targetPart: part);
            }

            if (life.GetBleedRate(moyo) > 0f)
                Assert.That(bleeding.StopBodyBleeding(moyo), "The bleeding would not stop.");
        });

        await Pair.RunTicksSync(2);
        await server.WaitAssertion(() =>
        {
            var comp = SEntMan.GetComponent<WGMoyoRegenerationComponent>(moyo);
            var damage = SEntMan.GetComponent<DamageableComponent>(moyo);
            var thirst = SEntMan.GetComponent<ThirstComponent>(moyo);
            thirstSystem.SetThirst(moyo, thirst, thirst.ThirstThresholds[ThirstThreshold.Okay]);

            Assert.That(life.GetBleedRate(moyo), Is.EqualTo(0f), "The bleeding did not stop.");
            Assert.That(OpenWoundSeverity(moyo), Is.GreaterThan(FixedPoint2.Zero), "The hits left no wounds to close.");

            var seconds = 0;
            for (; seconds < 900 && damage.TotalDamage > FixedPoint2.Zero; seconds++)
                regeneration.Heal((moyo, comp), damage, 1f);
            Assert.That(damage.TotalDamage, Is.EqualTo(FixedPoint2.Zero), $"The damage did not knit away in {seconds} seconds.");

            // What the damage left behind, and a bruise with no damage behind it at all, as a damage-only heal leaves.
            var arm = SEntMan.System<SharedBodySystem>().GetBodyChildren(moyo)
                .First(part => part.Component.PartType == BodyPartType.Arm).Id;
            Assert.That(SEntMan.System<WoundSystem>().CreateOrMergeWound(arm, "WGMoyoBluntWound", 4), Is.Not.Null,
                "The arm took no bruise.");
            var left = OpenWoundSeverity(moyo);
            var thirstAtZero = thirst.CurrentThirst;
            for (var second = 0; second < 600 && OpenWoundSeverity(moyo) > FixedPoint2.Zero; second++)
                regeneration.Heal((moyo, comp), damage, 1f);

            Assert.That(OpenWoundSeverity(moyo), Is.EqualTo(FixedPoint2.Zero),
                $"{left} of wound severity was left when the damage reached zero after {seconds} seconds, and {OpenWoundSeverity(moyo)} never closed.");
            Assert.That(thirstAtZero - thirst.CurrentThirst, Is.EqualTo(left.Float() * comp.ThirstPerPoint).Within(0.3f),
                $"Closing {left} of wound severity with no damage left cost {thirstAtZero - thirst.CurrentThirst} thirst; it should cost half a point of water each.");

            // Whole again: nothing to knit, nothing to pay.
            var thirstWhole = thirst.CurrentThirst;
            regeneration.Heal((moyo, comp), damage, 1f);
            Assert.That(thirst.CurrentThirst, Is.EqualTo(thirstWhole), "A whole Moyo paid water for knitting nothing.");
        });
    }

    /// <summary>The severity of every wound on the body the knitting can close: open flesh wounds that heal at all.</summary>
    private FixedPoint2 OpenWoundSeverity(EntityUid body)
    {
        var prototypes = Pair.Server.ResolveDependency<IPrototypeManager>();
        var wounds = SEntMan.System<WoundSystem>();
        var total = FixedPoint2.Zero;
        foreach (var (part, _) in SEntMan.System<SharedBodySystem>().GetBodyChildren(body))
        {
            foreach (var wound in wounds.GetWounds(part))
            {
                if (wound.Comp.State is WoundState.Open or WoundState.Stabilized &&
                    prototypes.Index(wound.Comp.Prototype).HealingMultiplier > 0f)
                    total += wound.Comp.Severity;
            }
        }

        return total;
    }
}
