#nullable enable
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Content.IntegrationTests.Tests._WG.Wolfmed;
using Content.Server._WG.Moyo;
using Content.Server._WG.Wolfmed.Life;
using Content.Server.Medical;
using Content.Server.Body.Components;
using Content.Server.Body.Systems;
using Content.Shared._WG.Wolfmed.Compat;
using Content.Shared._WG.Wolfmed.Consciousness;
using Content.Shared._WG.Wolfmed.Life;
using Content.Shared.Damage;
using Content.Shared.FixedPoint;
using Content.Shared.Stacks;
using NUnit.Framework;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WG.Moyo;

/// <summary>
/// Moyo medicine, from the playtest of 2026-11-24: the analyzer told the medic to transfuse a patient no blood pack
/// could refill, and read "no oxygen" and "Not breathing" off a body that never breathed. The deep-blue pack refills
/// a Moyo and heals the Bloodloss the gap stood for and refuses anyone else; the analyzer and the explanation card
/// say it all in Moyo words.
/// </summary>
[TestFixture]
public sealed class MoyoMedicineTest : WolfmedGameTest
{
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
}
