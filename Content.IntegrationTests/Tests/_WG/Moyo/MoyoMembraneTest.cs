#nullable enable
using System.Collections.Generic;
using Content.IntegrationTests.Tests._WG.Wolfmed;
using Content.Server._WG.Moyo;
using Content.Server.Temperature.Components;
using Content.Shared.Damage;
using Content.Shared.FixedPoint;
using Content.Shared.Inventory;
using Content.Shared.Nutrition.Components;
using Content.Shared.Nutrition.EntitySystems;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._WG.Moyo;

/// <summary>
/// The sealed membrane: in vacuum a Moyo spends water and keeps its heat, loses the seal once Parched and then
/// cools; in air, or in a suit that holds pressure, the membrane stays open and the water stays put.
/// </summary>
[TestFixture]
[TestOf(typeof(WGSealedMembraneSystem))]
public sealed class MoyoMembraneTest : WolfmedGameTest
{
    [Test]
    public async Task SealedMembraneSpendsWaterNotHeatTest()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();
        var map = await CreateVacuumTestMap();
        var thirstSystem = server.System<ThirstSystem>();

        EntityUid moyo = default;
        var thirstBefore = 0f;
        await server.WaitPost(() => moyo = SEntMan.SpawnEntity("WGMobMoyo", map.GridCoords));
        await Pair.RunTicksSync(5);
        await server.WaitAssertion(() => thirstBefore = SEntMan.GetComponent<ThirstComponent>(moyo).CurrentThirst);

        await Pair.RunSeconds(10);
        await server.WaitAssertion(() =>
        {
            var membrane = SEntMan.GetComponent<WGSealedMembraneComponent>(moyo);
            var thirst = SEntMan.GetComponent<ThirstComponent>(moyo);
            var temperature = SEntMan.GetComponent<TemperatureComponent>(moyo);
            var damage = SEntMan.GetComponent<DamageableComponent>(moyo).Damage.DamageDict;
            Assert.Multiple(() =>
            {
                Assert.That(membrane.Sealed, "The membrane did not seal in vacuum.");
                Assert.That(membrane.Hydrated, "The membrane counted a fresh Moyo as parched.");
                Assert.That(thirstBefore - thirst.CurrentThirst, Is.GreaterThan(5f),
                    $"Ten seconds of vacuum cost {thirstBefore - thirst.CurrentThirst} thirst; the membrane should spend about 1 a second.");
                Assert.That(temperature.CurrentTemperature, Is.GreaterThan(300f),
                    $"A sealed Moyo cooled to {temperature.CurrentTemperature} K in ten seconds of vacuum.");
                Assert.That(damage.GetValueOrDefault("Cold"), Is.EqualTo(FixedPoint2.Zero), "A sealed Moyo took cold damage.");
            });

            // Dry it out: the seal fails and the cold comes in.
            thirstSystem.SetThirst(moyo, thirst, thirst.ThirstThresholds[ThirstThreshold.Parched] - 10f);
        });

        await Pair.RunSeconds(15);
        await server.WaitAssertion(() =>
        {
            var membrane = SEntMan.GetComponent<WGSealedMembraneComponent>(moyo);
            var temperature = SEntMan.GetComponent<TemperatureComponent>(moyo);
            Assert.Multiple(() =>
            {
                Assert.That(membrane.Hydrated, Is.False, "A parched Moyo still counted as hydrated.");
                Assert.That(temperature.CurrentTemperature, Is.LessThan(290f),
                    $"A parched Moyo held {temperature.CurrentTemperature} K after fifteen seconds of vacuum; the failing seal should let the cold in.");
            });
        });
    }

    [Test]
    public async Task MembraneStaysOpenInAirTest()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();
        var map = await CreateTestMap();

        EntityUid moyo = default;
        var thirstBefore = 0f;
        await server.WaitPost(() => moyo = SEntMan.SpawnEntity("WGMobMoyo", map.GridCoords));
        await Pair.RunTicksSync(5);
        await server.WaitAssertion(() => thirstBefore = SEntMan.GetComponent<ThirstComponent>(moyo).CurrentThirst);

        await Pair.RunSeconds(10);
        await server.WaitAssertion(() =>
        {
            var membrane = SEntMan.GetComponent<WGSealedMembraneComponent>(moyo);
            var thirst = SEntMan.GetComponent<ThirstComponent>(moyo);
            Assert.Multiple(() =>
            {
                Assert.That(membrane.Sealed, Is.False, "The membrane sealed in station air.");
                Assert.That(thirstBefore - thirst.CurrentThirst, Is.LessThan(2f),
                    $"Ten seconds in air cost {thirstBefore - thirst.CurrentThirst} thirst; only the normal decay should run.");
            });
        });
    }

    [Test]
    public async Task HardsuitKeepsMembraneOpenTest()
    {
        var server = Pair.Server;
        await server.WaitIdleAsync();
        var map = await CreateVacuumTestMap();
        var inventory = server.System<InventorySystem>();

        EntityUid moyo = default, suit = default, helmet = default;
        var thirstBefore = 0f;
        await server.WaitPost(() =>
        {
            moyo = SEntMan.SpawnEntity("WGMobMoyo", map.GridCoords);
            suit = SEntMan.SpawnEntity("ClothingOuterHardsuitBasic", map.GridCoords);
            helmet = SEntMan.SpawnEntity("ClothingHeadHelmetHardsuitBasic", map.GridCoords);
        });
        await server.WaitAssertion(() =>
        {
            Assert.That(inventory.TryEquip(moyo, suit, "outerClothing", force: true), "Could not put the hardsuit on.");
            Assert.That(inventory.TryEquip(moyo, helmet, "head", force: true), "Could not put the helmet on.");
        });
        await Pair.RunTicksSync(5);
        await server.WaitAssertion(() => thirstBefore = SEntMan.GetComponent<ThirstComponent>(moyo).CurrentThirst);

        await Pair.RunSeconds(10);
        await server.WaitAssertion(() =>
        {
            var membrane = SEntMan.GetComponent<WGSealedMembraneComponent>(moyo);
            var thirst = SEntMan.GetComponent<ThirstComponent>(moyo);
            Assert.Multiple(() =>
            {
                Assert.That(membrane.Sealed, Is.False, "The membrane sealed inside a hardsuit that holds pressure.");
                Assert.That(thirstBefore - thirst.CurrentThirst, Is.LessThan(2f),
                    $"Ten seconds in a hardsuit in vacuum cost {thirstBefore - thirst.CurrentThirst} thirst; the suit holds pressure, so the membrane should stay open.");
            });
        });
    }
}
