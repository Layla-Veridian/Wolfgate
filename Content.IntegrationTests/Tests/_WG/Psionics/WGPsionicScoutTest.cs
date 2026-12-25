using System.Collections.Generic;
using System.Numerics;
using Content.IntegrationTests.Tests._WG.Wolfmed;
using Content.Server._WG.AdsIncursion.Components;
using Content.Server._WG.Psionics;
using Content.Server._WG.Psionics.Scout;
using Content.Server._WG.Psionics.Undertow;
using Content.Server.Atmos.EntitySystems;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Scout;
using Robust.Shared;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._WG.Psionics;

/// <summary>The fleet's scout: only psion eyes see it, it strengthens the field, keeps clear of the ADS, goes by under a shrine and obeys a storyteller.</summary>
[TestFixture]
[TestOf(typeof(WGPsionicScoutSystem))]
public sealed class WGPsionicScoutTest
{
    private const string Hush = "WGPsionicHush";

    private static float FieldAt(IEntityManager entMan, EntityUid uid, MapCoordinates at)
    {
        var ev = new WGPsionicFieldEvent(uid, at, 1f);
        entMan.EventBus.RaiseEvent(EventSource.Local, ref ev);
        return ev.Strength;
    }

    [Test]
    public async Task TheFieldIsStrongerBesideTheScout()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var scouts = server.System<WGPsionicScoutSystem>();
        var psionics = server.System<WGPsionicsSystem>();
        var mob = EntityUid.Invalid;
        var scout = EntityUid.Invalid;
        var auto = false;

        await server.WaitAssertion(() =>
        {
            auto = server.CfgMan.GetCVar(WGPsionicScoutCVars.Auto);
            server.CfgMan.SetCVar(WGPsionicScoutCVars.Auto, false);
            server.System<AtmosphereSystem>().SetMapAtmosphere(map.MapUid, false, WolfmedIvDripTest.StationAir());
            mob = entMan.Spawn("MobHuman", new MapCoordinates(new Vector2(500f, 500f), map.MapId));
            psionics.MakePsion(mob, 1, Hush);
            scout = scouts.Summon(new MapCoordinates(new Vector2(510f, 500f), map.MapId));
            Assert.That(scouts.Scout(map.MapId), Is.EqualTo(scout));
            Assert.That(scouts.Summon(new MapCoordinates(new Vector2(520f, 500f), map.MapId)), Is.EqualTo(scout), "a second summon made a second scout.");

            var vis = entMan.GetComponent<VisibilityComponent>(scout);
            Assert.That(vis.Layer & WGPsionics.UndertowLayer, Is.Not.Zero, "the scout isn't on the Undertow's layer.");
            Assert.That(vis.Layer & 1, Is.Zero, "the scout is visible to ordinary eyes.");

            var near = FieldAt(entMan, mob, new MapCoordinates(new Vector2(500f, 500f), map.MapId));
            var far = FieldAt(entMan, mob, new MapCoordinates(new Vector2(500f, 500f + 100000f), map.MapId));
            var nowhere = FieldAt(entMan, mob, MapCoordinates.Nullspace);
            Assert.That(near, Is.GreaterThan(far), "the field is no stronger beside the scout.");
            Assert.That(far, Is.EqualTo(1f));
            Assert.That(nowhere, Is.EqualTo(1f), "a place no Lattice reaches was strengthened.");
        });

        await pair.RunTicksSync((int) (server.Timing.TickRate * 2.5f));
        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.GetComponent<WGPsionicScoutComponent>(scout).Pressed, Does.Contain(mob), "a psion beside the scout didn't feel it.");
            scouts.Dismiss(map.MapId);
            Assert.That(scouts.Scout(map.MapId), Is.Null, "dismiss left the scout.");
            Assert.That(entMan.Deleted(scout));
            entMan.DeleteEntity(mob);
            server.CfgMan.SetCVar(WGPsionicScoutCVars.Auto, auto);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ItNeverWandersNearTheAds()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var scouts = server.System<WGPsionicScoutSystem>();

        await server.WaitAssertion(() =>
        {
            var clear = server.CfgMan.GetCVar(WGPsionicScoutCVars.KeepClear);
            var min = server.CfgMan.GetCVar(WGPsionicScoutCVars.MinDistance);
            var max = server.CfgMan.GetCVar(WGPsionicScoutCVars.MaxDistance);
            var spots = new[] { new Vector2(2000f, 0f), new Vector2(-3000f, 1000f), new Vector2(0f, -4000f) };
            var ads = new List<EntityUid>();
            foreach (var spot in spots)
            {
                var uid = entMan.Spawn(null, new MapCoordinates(spot, map.MapId));
                entMan.EnsureComponent<WGAdsSweepComponent>(uid);
                ads.Add(uid);
            }

            var picked = 0;
            for (var i = 0; i < 300; i++)
            {
                if (!scouts.TryPickPoint(map.MapId, Vector2.Zero, out var point))
                    continue;

                picked++;
                Assert.That(point.Length(), Is.InRange(min - 1f, max + 1f));
                foreach (var spot in spots)
                {
                    Assert.That((point - spot).Length(), Is.GreaterThanOrEqualTo(clear), $"the scout picked {point}, within the keep-clear distance of an ADS ship at {spot}.");
                }
            }

            Assert.That(picked, Is.GreaterThan(250), "the scout could hardly find anywhere to go.");
            foreach (var uid in ads)
            {
                entMan.DeleteEntity(uid);
            }
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ItGoesWhereItIsSentAndStays()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var scouts = server.System<WGPsionicScoutSystem>();
        var transforms = server.System<SharedTransformSystem>();
        var scout = EntityUid.Invalid;
        var auto = false;
        var destination = new Vector2(300f, 500f);

        await server.WaitAssertion(() =>
        {
            auto = server.CfgMan.GetCVar(WGPsionicScoutCVars.Auto);
            server.CfgMan.SetCVar(WGPsionicScoutCVars.Auto, false);
            server.CfgMan.SetCVar(WGPsionicScoutCVars.Speed, 80f);
            server.CfgMan.SetCVar(WGPsionicScoutCVars.Turn, 360f);
            scout = scouts.Summon(new MapCoordinates(new Vector2(300f, 300f), map.MapId));
            scouts.SendTo(map.MapId, destination);
        });

        await pair.RunTicksSync((int) (server.Timing.TickRate * 6f));
        await server.WaitAssertion(() =>
        {
            Assert.That((transforms.GetWorldPosition(scout) - destination).Length(), Is.LessThan(30f), "the scout never reached the point it was sent to.");
            Assert.That(entMan.GetComponent<TransformComponent>(scout).MapID, Is.EqualTo(map.MapId));
        });

        await pair.RunTicksSync((int) (server.Timing.TickRate * 3f));
        await server.WaitAssertion(() =>
        {
            Assert.That((transforms.GetWorldPosition(scout) - destination).Length(), Is.LessThan(30f), "a held scout wandered off.");
            scouts.Release(map.MapId);
            var comp = entMan.GetComponent<WGPsionicScoutComponent>(scout);
            Assert.That(comp.Held, Is.False);
            scouts.Dismiss(map.MapId);
            server.CfgMan.SetCVar(WGPsionicScoutCVars.Speed, WGPsionicScoutCVars.Speed.DefaultValue);
            server.CfgMan.SetCVar(WGPsionicScoutCVars.Turn, WGPsionicScoutCVars.Turn.DefaultValue);
            server.CfgMan.SetCVar(WGPsionicScoutCVars.Auto, auto);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ItIsSeenComing()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var client = pair.Client;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var scouts = server.System<WGPsionicScoutSystem>();
        var undertow = server.System<WGPsionicUndertowSystem>();
        var mob = EntityUid.Invalid;
        var net = NetEntity.Invalid;

        await server.WaitAssertion(() =>
        {
            // Without it every client is sent everything.
            server.CfgMan.SetCVar(CVars.NetPVS, true);
            server.CfgMan.SetCVar(WGPsionicScoutCVars.Auto, false);
            mob = entMan.Spawn("MobHuman", new MapCoordinates(new Vector2(500f, 500f), map.MapId));
            server.PlayerMan.SetAttachedEntity(pair.Player!, mob);
            server.System<WGPsionicsSystem>().MakePsion(mob);
            net = entMan.GetNetEntity(scouts.Summon(new MapCoordinates(new Vector2(532f, 500f), map.MapId)));
        });

        await pair.RunTicksSync(10);
        await client.WaitAssertion(() => Assert.That(Sent(), Is.False, "somebody who wasn't looking was sent the scout."));
        await server.WaitAssertion(() =>
        {
            scouts.Summon(new MapCoordinates(new Vector2(590f, 500f), map.MapId));
            Assert.That(undertow.ToggleLook(mob));
        });

        await pair.RunTicksSync(10);
        await client.WaitAssertion(() => Assert.That(Sent(), Is.False, "somebody was sent the scout from far off."));
        await server.WaitAssertion(() => scouts.Summon(new MapCoordinates(new Vector2(532f, 500f), map.MapId)));
        await pair.RunTicksSync(10);
        await client.WaitAssertion(() => Assert.That(Sent(), "the scout was not sent before its nose was in view."));
        await pair.CleanReturnAsync();

        bool Sent() => client.EntMan.TryGetEntity(net, out _);
    }

    [Test]
    public async Task ItGoesByUnderneathAShrineAndOn()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var scouts = server.System<WGPsionicScoutSystem>();
        var transforms = server.System<SharedTransformSystem>();
        var place = new MapCoordinates(new Vector2(1500f, 0f), map.MapId);
        var scout = EntityUid.Invalid;
        var start = Vector2.Zero;
        var way = Vector2.Zero;
        var auto = false;

        await server.WaitAssertion(() =>
        {
            auto = server.CfgMan.GetCVar(WGPsionicScoutCVars.Auto);
            server.CfgMan.SetCVar(WGPsionicScoutCVars.Auto, false);
            server.CfgMan.SetCVar(WGPsionicScoutCVars.Speed, 80f);
            Assert.That(scouts.TryPassUnder(place), Is.False, "a map with no scout had one go by.");

            scout = scouts.Summon(new MapCoordinates(new Vector2(-1500f, 0f), map.MapId));
            var comp = entMan.GetComponent<WGPsionicScoutComponent>(scout);
            scouts.SendTo(map.MapId, new Vector2(-1600f, 0f));
            Assert.That(scouts.TryPassUnder(place), Is.False, "a scout somebody held was taken away.");
            scouts.Release(map.MapId);

            // Whoever sees it would see it vanish.
            var mob = entMan.Spawn("MobHuman", new MapCoordinates(new Vector2(-1520f, 0f), map.MapId));
            server.System<WGPsionicsSystem>().MakePsion(mob);
            Assert.That(server.System<WGPsionicUndertowSystem>().ToggleLook(mob));
            Assert.That(scouts.TryPassUnder(place), Is.False, "the scout vanished in front of somebody.");
            entMan.DeleteEntity(mob);

            var ads = entMan.Spawn(null, new MapCoordinates(new Vector2(1500f, 600f), map.MapId));
            entMan.EnsureComponent<WGAdsSweepComponent>(ads);
            Assert.That(scouts.TryPassUnder(place), Is.False, "the scout went near the ADS.");
            entMan.DeleteEntity(ads);

            Assert.That(scouts.TryPassUnder(place), "the scout wouldn't come.");
            Assert.That(comp.Passing);
            Assert.That(scouts.TryPassUnder(place), Is.False, "the scout was turned round on its way.");
            start = transforms.GetWorldPosition(scout);
            way = Vector2.Normalize(comp.Target!.Value - start);
            var to = place.Position - start;
            Assert.That(to.Length(), Is.GreaterThan(32f), "the scout came out of nowhere on top of the shrine.");
            Assert.That(Vector2.Dot(to, way), Is.GreaterThan(32f), "the scout is not coming towards the shrine.");
            Assert.That(Math.Abs(to.X * way.Y - to.Y * way.X), Is.InRange(3f, 6f), "the scout doesn't go by to one side of the shrine.");
        });

        await pair.RunTicksSync((int) (server.Timing.TickRate * 1f));
        await server.WaitAssertion(() =>
        {
            Assert.That(Vector2.Dot(transforms.GetWorldPosition(scout) - place.Position, way), Is.GreaterThan(20f), "the scout never came out on the other side.");
        });

        await pair.RunTicksSync((int) (server.Timing.TickRate * 2f));
        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.GetComponent<WGPsionicScoutComponent>(scout).Passing, Is.False, "the scout never went back to wandering.");
            scouts.Dismiss(map.MapId);
            server.CfgMan.SetCVar(WGPsionicScoutCVars.Speed, WGPsionicScoutCVars.Speed.DefaultValue);
            server.CfgMan.SetCVar(WGPsionicScoutCVars.Auto, auto);
        });

        await pair.CleanReturnAsync();
    }
}
