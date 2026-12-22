using System.Numerics;
using Content.IntegrationTests.Tests._WG.Wolfmed;
using Content.Server._WG.Psionics;
using Content.Server._WG.Psionics.Keystones;
using Content.Server._WG.Psionics.Null;
using Content.Server.Atmos.EntitySystems;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Keystones;
using Content.Shared.Damage;
using Content.Shared.Gravity;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;
using Robust.UnitTesting;
using Robust.UnitTesting.Pool;

namespace Content.IntegrationTests.Tests._WG.Psionics;

/// <summary>Tempest and King Tide: who can have them, what they reach, and what shelters from them.</summary>
[TestFixture]
[TestOf(typeof(WGPsionicCelestialSystem))]
public sealed class WGPsionicCelestialTest
{
    private const string Hush = "WGPsionicHush";
    private static readonly ProtoId<WGPsionicPowerPrototype> Tempest = "WGPsionicTempest";
    private static readonly ProtoId<WGPsionicPowerPrototype> KingTide = "WGPsionicKingTide";

    [Test]
    public async Task AnyoneGrantedCanHoldThemButOnlyTheLastRankCanCallThem()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        var nullSystem = server.System<WGNullSystem>();
        await server.WaitAssertion(() =>
        {
            var ent = psionics.MakePsion(entMan.SpawnEntity("MobHuman", At(map, 0f)), 5, Hush);
            foreach (var keystone in new[] { Tempest, KingTide })
            {
                Assert.That(ent.Comp.Powers, Does.Not.Contain(keystone), $"{keystone} came without being granted.");
                Assert.That(psionics.GrantKeystone(ent, keystone));
                Assert.That(ent.Comp.Powers, Does.Contain(keystone), $"{keystone} was granted and isn't there.");
                nullSystem.SetKeystoneAllowed(keystone, false);
                Assert.That(ent.Comp.Powers, Does.Not.Contain(keystone), $"Null held {keystone} back and it stayed.");
                nullSystem.SetKeystoneAllowed(keystone, true);
                Assert.That(ent.Comp.Powers, Does.Contain(keystone));
            }

            // Four Holds and two borrowed make six, but not a last rank.
            psionics.SetHolds(ent, 4);
            ent.Comp.OverdrawArmed = true;
            var spot = server.System<SharedTransformSystem>().ToCoordinates(At(map, 3f));
            Assert.That(psionics.TryCast(ent, Tempest, null, spot), Is.False, "Rank 5 borrowed its way to Tempest.");
            Assert.That(psionics.TryCast(ent, KingTide, null, spot), Is.False, "Rank 5 borrowed its way to King Tide.");
            Assert.That(ent.Comp.Holds, Is.EqualTo(4), "A refused Keystone still cost Holds.");
            entMan.DeleteEntity(ent);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task TempestWarnsThenStrikesThreeTimesInsideItsSquare()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        EntityUid esper = default, under = default, outside = default, sheltered = default;
        await server.WaitAssertion(() =>
        {
            Floor(server, map);
            esper = entMan.SpawnEntity("MobHuman", At(map, 0f));
            under = entMan.SpawnEntity("MobHuman", At(map, 5f));
            outside = entMan.SpawnEntity("MobHuman", At(map, 9.5f));
            entMan.SpawnEntity("WallSolid", At(map, 6f, 1f));
            sheltered = entMan.SpawnEntity("MobHuman", At(map, 6.9f, 1.75f));
            var ent = psionics.MakePsion(esper, 6, Hush);
            psionics.GrantKeystone(ent, Tempest);
            psionics.SetHolds(ent, 6);
            Assert.That(psionics.TryCast(ent, Tempest, null, server.System<SharedTransformSystem>().ToCoordinates(At(map, 6f))));
            Assert.That(ent.Comp.Holds, Is.Zero, "Tempest should take the full hex.");
        });
        await pair.RunTicksSync((int) (server.Timing.TickRate * 0.8f));
        await server.WaitAssertion(() => Assert.That(Hurt(entMan, under, "Shock"), Is.Zero, "Tempest struck without warning."));
        await pair.RunTicksSync((int) (server.Timing.TickRate * 0.5f));
        var once = 0f;
        await server.WaitAssertion(() =>
        {
            once = Hurt(entMan, under, "Shock");
            Assert.That(once, Is.GreaterThan(0f), "The first strike missed who stood under it.");
        });
        await pair.RunTicksSync((int) (server.Timing.TickRate * 2f));
        await server.WaitAssertion(() =>
        {
            Assert.That(Hurt(entMan, under, "Shock"), Is.EqualTo(once * 3f).Within(once * 0.2f), "Tempest should strike three times.");
            Assert.That(Hurt(entMan, outside, "Shock"), Is.Zero, "Tempest struck outside its square.");
            Assert.That(Hurt(entMan, sheltered, "Shock"), Is.Zero, "Tempest struck through a wall.");
            Assert.That(entMan.Count<WGPsionicTempestComponent>(), Is.Zero, "The storm never ended.");
            entMan.DeleteEntity(esper);
            entMan.DeleteEntity(under);
            entMan.DeleteEntity(outside);
            entMan.DeleteEntity(sheltered);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task KingTideShovesWhatIsLooseAheadOfItOnce()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        var transform = server.System<SharedTransformSystem>();
        EntityUid esper = default, ahead = default, behind = default, item = default, sheltered = default;
        await server.WaitAssertion(() =>
        {
            Floor(server, map);
            esper = entMan.SpawnEntity("MobHuman", At(map, 0f));
            ahead = entMan.SpawnEntity("MobHuman", At(map, 3f));
            for (var y = -2; y <= 2; y++)
                entMan.SpawnEntity("WallSolid", At(map, 6f, y));
            sheltered = entMan.SpawnEntity("MobHuman", At(map, 6.9f));
            behind = entMan.SpawnEntity("MobHuman", At(map, -2f));
            item = entMan.SpawnEntity("Crowbar", At(map, 4f, 0.7f));
            var ent = psionics.MakePsion(esper, 6, Hush);
            psionics.GrantKeystone(ent, KingTide);
            psionics.SetHolds(ent, 6);
            Assert.That(psionics.TryCast(ent, KingTide, null, transform.ToCoordinates(At(map, 5f))));
            Assert.That(ent.Comp.Holds, Is.Zero, "King Tide should take the full hex.");
        });
        await pair.RunTicksSync((int) (server.Timing.TickRate * 2.5f));
        await server.WaitAssertion(() =>
        {
            float X(EntityUid uid) => transform.GetMapCoordinates(uid).Position.X - 0.5f;
            Assert.That(X(ahead), Is.GreaterThan(4f), "The wave didn't move who stood in front of it.");
            Assert.That(Hurt(entMan, ahead, "Blunt"), Is.GreaterThan(0f), "Being thrown into a wall didn't hurt.");
            Assert.That(Math.Abs(X(item) - 4f), Is.GreaterThan(0.1f), "The wave left a loose item where it was.");
            Assert.That(X(behind), Is.EqualTo(-2f).Within(0.2f), "The wave moved someone behind the Esper.");
            Assert.That(X(sheltered), Is.EqualTo(6.9f).Within(0.3f), "The wave went through a wall.");
            Assert.That(X(esper), Is.EqualTo(0f).Within(0.2f), "The wave moved the Esper.");
            Assert.That(entMan.Count<WGPsionicKingTideComponent>(), Is.Zero, "The wave never ended.");
            foreach (var uid in new[] { esper, ahead, behind, item, sheltered })
                entMan.DeleteEntity(uid);
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public void TheWaveWidensAndItsEdgesHangBack()
    {
        Assert.Multiple(() =>
        {
            Assert.That(WGPsionicTideShape.Half(0f), Is.EqualTo(0.25f));
            Assert.That(WGPsionicTideShape.Half(7f), Is.EqualTo(2.5f));
            Assert.That(WGPsionicTideShape.Front(1f), Is.EqualTo(7f));
            Assert.That(WGPsionicTideShape.Passed(new Vector2(0f, 6.9f), 1f), "It should reach seven tiles.");
            Assert.That(WGPsionicTideShape.Passed(new Vector2(0f, 7.5f), 1f), Is.False, "It went too far.");
            Assert.That(WGPsionicTideShape.Passed(new Vector2(2f, 1f), 1f), Is.False, "It should be narrow at the start.");
            Assert.That(WGPsionicTideShape.Passed(new Vector2(0f, -1f), 1f), Is.False, "It went backwards.");
            var life = 0.5f;
            var middle = WGPsionicTideShape.Front(life) + 0.1f;
            Assert.That(WGPsionicTideShape.Passed(new Vector2(0f, middle), life), "The middle of the front should lead.");
            Assert.That(WGPsionicTideShape.Passed(new Vector2(1.4f, middle), life), Is.False, "Its edges should hang back.");
        });
    }

    /// <summary>A floor with air and gravity, from three tiles behind the Esper to twelve ahead.</summary>
    private static void Floor(RobustIntegrationTest.ServerIntegrationInstance server, TestMapData map)
    {
        server.System<AtmosphereSystem>().SetMapAtmosphere(map.MapUid, false, WolfmedIvDripTest.StationAir());
        var maps = server.System<SharedMapSystem>();
        for (var x = -3; x <= 12; x++)
        for (var y = -4; y <= 4; y++)
            maps.SetTile(map.Grid, map.Grid.Comp, new Vector2i(x, y), map.Tile.Tile);
        var gravity = server.EntMan.EnsureComponent<GravityComponent>(map.Grid);
        gravity.Inherent = true;
        gravity.Enabled = true;
    }

    private static MapCoordinates At(TestMapData map, float x, float y = 0f)
    {
        return new MapCoordinates(new Vector2(0.5f + x, 0.5f + y), map.MapId);
    }

    private static float Hurt(IEntityManager entMan, EntityUid uid, string type)
    {
        return entMan.GetComponent<DamageableComponent>(uid).Damage.DamageDict.TryGetValue(type, out var amount) ? amount.Float() : 0f;
    }
}
