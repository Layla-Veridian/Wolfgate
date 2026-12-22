using System.Numerics;
using Content.IntegrationTests.Tests._WG.Wolfmed;
using Content.Server._WG.Noise;
using Content.Server._WG.Psionics;
using Content.Server._WG.Psionics.Hush;
using Content.Server._WG.Psionics.Null;
using Content.Server._WG.Psionics.Scout;
using Content.Server._WG.Wolfmed.Life;
using Content.Server.Atmos.EntitySystems;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Null;
using Content.Shared._WG.Psionics.Scout;
using Content.Shared.ActionBlocker;
using Content.Shared.Alert;
using Content.Shared.Stunnable;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._WG.Psionics;

/// <summary>The core loop: a psion draws while still, loses Holds to noise, can borrow at a price, and Null answers the loud.</summary>
[TestFixture]
[TestOf(typeof(WGPsionicsSystem))]
public sealed class WGPsionicsCoreTest
{
    private const string Hush = "WGPsionicHush";

    [Test]
    public async Task APsionDrawsWhileStillAndLosesHoldsToNoise()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        var noise = server.System<WGNoiseSystem>();
        var alerts = server.System<AlertsSystem>();
        var transforms = server.System<SharedTransformSystem>();
        var mob = EntityUid.Invalid;
        WGPsionComponent psion = default!;

        await server.WaitAssertion(() =>
        {
            server.System<AtmosphereSystem>().SetMapAtmosphere(map.MapUid, false, WolfmedIvDripTest.StationAir());
            mob = entMan.SpawnEntity("MobHuman", new MapCoordinates(new Vector2(400f, 400f), map.MapId));
            var ent = psionics.MakePsion(mob, 2, Hush);
            psion = ent.Comp;
            Assert.That(psion.PrimaryDepth, Is.EqualTo(2));
            Assert.That(psionics.Capacity(psion), Is.EqualTo(3));
            Assert.That(psion.Powers, Does.Contain((Robust.Shared.Prototypes.ProtoId<WGPsionicPowerPrototype>) WGPsionics.BeStill));
            Assert.That(psion.Actions.ContainsKey(WGPsionics.BeStill), "the power has no action behind it.");
            Assert.That(alerts.IsShowingAlert(mob, "WGPsionicHolds3"), "the gauge isn't showing.");
            Assert.That(noise.InVacuum(mob), Is.False, "the test needs air to carry noise.");
            Assert.That(psionics.BeginStill(ent), "a psion in a quiet room couldn't go still.");
        });

        // Three Holds at four seconds each in true quiet.
        await pair.RunTicksSync((int) (server.Timing.TickRate * 14f));
        await server.WaitAssertion(() =>
        {
            Assert.That(psion.Holds, Is.EqualTo(3), "a still psion in silence should have filled their hex.");
            Assert.That(entMan.HasComponent<WGPsionicDrawingComponent>(mob), Is.False, "a full psion is still marked as drawing.");
            server.CfgMan.SetCVar(Content.Shared._WG.Noise.WGNoiseCVars.Linger, 60f);
            noise.Make(transforms.GetMapCoordinates(mob), 20f, WGNoiseKind.Device, 1.5f);
        });

        // Loudness 1.5 strips an edge about every seven seconds.
        await pair.RunTicksSync((int) (server.Timing.TickRate * 12f));
        await server.WaitAssertion(() =>
        {
            Assert.That(psion.Holds, Is.LessThan(3), "noise never took a Hold.");
            Assert.That(psion.Quiet, Is.EqualTo(WGPsionicQuiet.Loud));
            var before = psion.Holds;
            psionics.EndStill((mob, psion));
            Assert.That(psionics.BeginStill((mob, psion)), "going still is allowed anywhere; only drawing needs quiet.");
            Assert.That(psion.Holds, Is.EqualTo(before));
            server.CfgMan.SetCVar(Content.Shared._WG.Noise.WGNoiseCVars.Linger, Content.Shared._WG.Noise.WGNoiseCVars.Linger.DefaultValue);
            entMan.DeleteEntity(mob);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task NullAnswersTheLoud()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        var nullSystem = server.System<WGNullSystem>();
        var hush = server.System<WGPsionicHushSystem>();
        var blocker = server.System<ActionBlockerSystem>();
        var mob = EntityUid.Invalid;
        WGPsionComponent psion = default!;

        await server.WaitAssertion(() =>
        {
            mob = entMan.SpawnEntity("MobHuman", new MapCoordinates(new Vector2(-400f, 400f), map.MapId));
            var ent = psionics.MakePsion(mob, 6, Hush);
            psion = ent.Comp;
            psionics.SetHolds(ent, 6);
            Assert.That(psion.Holds, Is.EqualTo(6));
            Assert.That(blocker.CanSpeak(mob), "a fresh psion can't speak.");

            // Attention past the fourth rung is answered once, at the highest rung reached.
            nullSystem.SetAttention(ent, 90f, answer: true);
        });

        await pair.RunTicksSync(40);
        await server.WaitAssertion(() =>
        {
            Assert.That(psion.Rung, Is.EqualTo(WGNullSystem.EyesRung), "Null didn't answer a loud psion.");
            Assert.That(psion.Holds, Is.EqualTo(6), "her eyes alone should take nothing.");

            nullSystem.BeSilent(mob);
            Assert.That(psion.Holds, Is.Zero, "the order to be silent left them their Holds.");
            Assert.That(hush.IsHushed(mob), "the order to be silent left them their voice.");
            Assert.That(blocker.CanSpeak(mob), Is.False);
            Assert.That(entMan.HasComponent<StunnedComponent>(mob), "the order to be silent didn't hold them still.");

            nullSystem.Still((mob, psion), System.TimeSpan.FromMinutes(1));
            Assert.That(WGPsionicsSystem.Stilled(psion, server.Timing.CurTime));
            Assert.That(psionics.BeginStill((mob, psion)), Is.False, "a stilled psion could still draw.");

            nullSystem.Release((mob, psion));
            Assert.That(WGPsionicsSystem.Stilled(psion, server.Timing.CurTime), Is.False);
            Assert.That(hush.IsHushed(mob), Is.False, "release left them voiceless.");
            entMan.DeleteEntity(mob);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task CorePowersGoThroughTheGate()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        var mob = EntityUid.Invalid;

        await server.WaitAssertion(() =>
        {
            mob = entMan.SpawnEntity("MobHuman", new MapCoordinates(new Vector2(400f, -400f), map.MapId));
            var ent = psionics.MakePsion(mob, 1, Hush);
            var psion = ent.Comp;

            // Arming and disarming is itself a power, and free.
            Assert.That(psionics.TryCast(ent, WGPsionics.Overdraw, null, null));
            Assert.That(psion.OverdrawArmed);
            Assert.That(psion.Holds, Is.Zero);
            Assert.That(psionics.TryCast(ent, WGPsionics.Overdraw, null, null));
            Assert.That(psion.OverdrawArmed, Is.False);

            // A power the psion hasn't earned is refused outright.
            Assert.That(psionics.TryCast(ent, "WGPsionicNoSuchPower", null, null), Is.False);
            entMan.DeleteEntity(mob);
        });

        await pair.CleanReturnAsync();
    }

    [TestCase(0f)]
    [TestCase(1f)]
    public async Task OverdrawHurtsTheBrainOnlyByChance(float chance)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        await server.WaitAssertion(() =>
        {
            var usual = server.CfgMan.GetCVar(WGPsionicsCVars.OverdrawBrainChance);
            server.CfgMan.SetCVar(WGPsionicsCVars.OverdrawBrainChance, chance);
            var mob = entMan.SpawnEntity("MobHuman", new MapCoordinates(new Vector2(450f, -400f), map.MapId));
            var ent = psionics.MakePsion(mob, 1, "WGPsionicKinesis");
            var brain = server.System<WolfmedLifeSystem>().GetBrainOrgan(mob)!.Value;
            var before = brain.Comp.Health;
            psionics.SetHolds(ent, 0);
            ent.Comp.OverdrawArmed = true;
            Assert.That(psionics.TryCast(ent, "WGPsionicManifest", null, null), "Overdraw wouldn't borrow one Hold.");
            Assert.That(ent.Comp.Debt, Is.EqualTo(1));
            Assert.That((before - brain.Comp.Health).Float(), Is.EqualTo(chance * server.CfgMan.GetCVar(WGPsionicsCVars.OverdrawBrain)).Within(0.01f));
            server.CfgMan.SetCVar(WGPsionicsCVars.OverdrawBrainChance, usual);
            entMan.DeleteEntity(mob);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task AStorytellerHoldsTheScoutFromThePanel()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var nullSystem = server.System<WGNullSystem>();
        var scouts = server.System<WGPsionicScoutSystem>();
        var player = pair.Player!;

        await server.WaitAssertion(() =>
        {
            var mob = entMan.SpawnEntity("MobHuman", new MapCoordinates(new Vector2(300f, -200f), map.MapId));
            server.PlayerMan.SetAttachedEntity(player, mob);
            Assert.That(scouts.Scout(map.MapId), Is.Null);
            Assert.That(nullSystem.HandlePanel(player, new WGNullScoutMessage(WGNullScoutOrder.Release)).Error, "releasing a scout that isn't there went through.");

            Assert.That(nullSystem.HandlePanel(player, new WGNullScoutMessage(WGNullScoutOrder.Summon)).Error, Is.False);
            var scout = scouts.Scout(map.MapId);
            Assert.That(scout, Is.Not.Null, "the panel summoned no scout.");
            var comp = entMan.GetComponent<WGPsionicScoutComponent>(scout!.Value);
            Assert.That(comp.Held, "a scout brought from the panel isn't held where it was put.");
            var at = server.System<SharedTransformSystem>().GetWorldPosition(scout.Value);
            Assert.That((at - new Vector2(300f, -200f)).Length(), Is.LessThan(1f));
            Assert.That(nullSystem.PanelState(null, false, player).Scout, Is.Not.Empty);

            Assert.That(nullSystem.HandlePanel(player, new WGNullScoutMessage(WGNullScoutOrder.Release)).Error, Is.False);
            Assert.That(comp.Held, Is.False);

            Assert.That(nullSystem.HandlePanel(player, new WGNullScoutMessage(WGNullScoutOrder.Dismiss)).Error, Is.False);
            Assert.That(scouts.Scout(map.MapId), Is.Null, "the panel didn't send the scout away.");
        });

        await pair.CleanReturnAsync();
    }
}
