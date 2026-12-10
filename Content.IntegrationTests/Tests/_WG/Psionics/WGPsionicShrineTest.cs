using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Client._WG.Psionics.Progression;
using Content.Server._WG.Psionics;
using Content.Server._WG.Psionics.Progression;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Progression;
using Content.Shared.Gravity;
using Robust.Client.UserInterface;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;

namespace Content.IntegrationTests.Tests._WG.Psionics;

/// <summary>A shrine takes a ready psion deeper, asks what they are, turns away a wrong answer and pulls from afar.</summary>
[TestFixture]
[TestOf(typeof(WGPsionicShrineSystem))]
public sealed class WGPsionicShrineTest
{
    private const string Hush = "WGPsionicHush";
    private const string Kinesis = "WGPsionicKinesis";

    [Test]
    public async Task ATrialTakesAPsionDeeperAndThenAsksWhatTheyAre()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var client = pair.Client;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        var shrines = server.System<WGPsionicShrineSystem>();
        var progression = server.System<WGPsionicProgressionSystem>();
        EntityUid mob = default;
        EntityUid shrine = default;

        await server.WaitAssertion(() =>
        {
            shrine = entMan.SpawnEntity(WGPsionicShrineSystem.RelicShrine, map.GridCoords);
            mob = entMan.SpawnEntity("MobHuman", new EntityCoordinates(map.Grid, new Vector2(1.5f, 0.5f)));
            server.PlayerMan.SetAttachedEntity(pair.Player!, mob);
            var comp = entMan.GetComponent<WGPsionicShrineComponent>(shrine);

            Assert.That(shrines.Approach((shrine, comp), mob), Is.False, "a shrine answered someone who is no psion.");
            var ent = psionics.MakePsion(mob);
            Assert.That(shrines.CallingOf(ent.Comp), Is.EqualTo(WGPsionicShrineSystem.Calling.Nothing));
            Assert.That(shrines.Approach((shrine, comp), mob), Is.False, "a shrine answered a psion with nothing behind them.");

            progression.Grant(ent, 100000f);
            Assert.That(ent.Comp.TrialReady, "enough experience opened no trial.");
            Assert.That(shrines.CallingOf(ent.Comp), Is.EqualTo(WGPsionicShrineSystem.Calling.Trial));
            Assert.That(shrines.Approach((shrine, comp), mob), "a shrine had no trial for a psion who was ready.");
            Assert.That(shrines.Approach((shrine, comp), mob), Is.False, "a second trial opened over the first.");
        });

        await pair.RunTicksSync(10);
        await client.WaitAssertion(() =>
        {
            Assert.That(Windows<WGPsionicRelicWindow>(client), Is.EqualTo(1), "the relic never opened on the client.");
        });

        await server.WaitAssertion(() =>
        {
            var psion = entMan.GetComponent<WGPsionComponent>(mob);
            shrines.Passed(mob, shrine);
            Assert.That(psion.Rank, Is.EqualTo(1), "passing the trial took the psion no deeper.");
            Assert.That(psion.TrialReady, Is.False);
            Assert.That(psion.Experience, Is.EqualTo(0f));
            Assert.That(psion.PrimaryDepth, Is.EqualTo(0), "a discipline nobody chose has depth.");
            Assert.That(shrines.CallingOf(psion), Is.EqualTo(WGPsionicShrineSystem.Calling.Primary));
        });

        await pair.RunTicksSync(10);
        await client.WaitAssertion(() =>
        {
            Assert.That(Windows<WGPsionicRelicWindow>(client), Is.EqualTo(0), "the relic stayed open after it was passed.");
            Assert.That(Windows<WGPsionicChoiceWindow>(client), Is.EqualTo(1), "the choice of a discipline never opened.");
        });

        await server.WaitAssertion(() =>
        {
            var psion = entMan.GetComponent<WGPsionComponent>(mob);
            Assert.That(shrines.Chosen(mob, Kinesis, true), Is.False, "a second discipline was taken before the first.");
            Assert.That(shrines.Chosen(mob, "WGPsionicNothing", false), Is.False);
            Assert.That(shrines.Chosen(mob, Hush, false), "the choice was refused.");
            Assert.That(psion.Primary?.Id, Is.EqualTo(Hush));
            Assert.That(psion.PrimaryDepth, Is.EqualTo(1));
            Assert.That(psionics.Capacity(psion), Is.EqualTo(2));
            Assert.That(shrines.Chosen(mob, Kinesis, false), Is.False, "a discipline was chosen twice.");
            Assert.That(shrines.CallingOf(psion), Is.EqualTo(WGPsionicShrineSystem.Calling.Nothing));

            // Two more ranks: the third has room for a second discipline, which can't be the first again.
            shrines.RankUp((mob, psion));
            shrines.RankUp((mob, psion));
            Assert.That(psion.Rank, Is.EqualTo(3));
            Assert.That(shrines.CallingOf(psion), Is.EqualTo(WGPsionicShrineSystem.Calling.Secondary));
            Assert.That(shrines.Chosen(mob, Hush, true), Is.False, "one discipline was taken twice.");
            Assert.That(shrines.Chosen(mob, Kinesis, true));
            Assert.That(psion.Secondary?.Id, Is.EqualTo(Kinesis));
            Assert.That(psion.SecondaryDepth, Is.EqualTo(1));

            entMan.DeleteEntity(shrine);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task AWrongAnswerTurnsAPsionAwayAndAShrinePullsFromAfar()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        var shrines = server.System<WGPsionicShrineSystem>();
        var xforms = server.System<SharedTransformSystem>();
        EntityUid mob = default;
        EntityUid near = default;
        EntityUid far = default;

        await server.WaitAssertion(() =>
        {
            mob = entMan.SpawnEntity("MobHuman", new MapCoordinates(new Vector2(600f, 600f), map.MapId));
            near = entMan.SpawnEntity(WGPsionicShrineSystem.PhantomShrine, new MapCoordinates(new Vector2(602f, 600f), map.MapId));
            far = entMan.SpawnEntity(WGPsionicShrineSystem.RelicShrine, new MapCoordinates(new Vector2(600f, 1400f), map.MapId));
            var ent = psionics.MakePsion(mob);
            Assert.That(ent.Comp.Pulled, Is.False);

            server.System<WGPsionicProgressionSystem>().Grant(ent, 100000f);
            Assert.That(shrines.InReach(mob, near));
            Assert.That(shrines.InReach(mob, far), Is.False);

            shrines.Failed(mob, near);
            var comp = entMan.GetComponent<WGPsionicShrineComponent>(near);
            Assert.That(comp.TurnedAway.TryGetValue(mob, out var until) && until > server.Timing.CurTime, "a wrong answer cost nothing.");
            Assert.That(ent.Comp.TrialReady, "a wrong answer took the trial away for good.");
        });

        await pair.RunTicksSync(pair.SecondsToTicks(5f));
        await server.WaitAssertion(() =>
        {
            var psion = entMan.GetComponent<WGPsionComponent>(mob);
            Assert.That(psion.Pulled, "a psion with a trial waiting felt no shrine.");
            Assert.That((psion.PullAt - xforms.GetWorldPosition(near)).Length(), Is.LessThan(1f), "the pull is not towards the nearest shrine.");
            entMan.DeleteEntity(near);
        });

        await pair.RunTicksSync(pair.SecondsToTicks(5f));
        await server.WaitAssertion(() =>
        {
            var psion = entMan.GetComponent<WGPsionComponent>(mob);
            Assert.That(psion.Pulled);
            Assert.That((psion.PullAt - xforms.GetWorldPosition(far)).Length(), Is.LessThan(1f), "the pull did not move on to the next shrine.");
            entMan.DeleteEntity(far);
        });

        await pair.RunTicksSync(pair.SecondsToTicks(5f));
        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.GetComponent<WGPsionComponent>(mob).Pulled, Is.False, "the pull outlasted the last shrine.");
            entMan.DeleteEntity(mob);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ShrinesAreSetAdriftClearOfEverything()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var shrines = server.System<WGPsionicShrineSystem>();
        var xforms = server.System<SharedTransformSystem>();
        var maps = server.System<SharedMapSystem>();

        await server.WaitAssertion(() =>
        {
            var centre = new MapCoordinates(new Vector2(5000f, 5000f), map.MapId);
            Assert.That(shrines.Seed(centre, 3), Is.EqualTo(3), "three shrines found no room in empty space.");

            var found = new List<(EntityUid Shrine, WGPsionicTrial Trial)>();
            var query = entMan.EntityQueryEnumerator<WGPsionicShrineComponent, TransformComponent>();
            while (query.MoveNext(out var uid, out var comp, out var xform))
            {
                if (xform.MapID == map.MapId)
                    found.Add((uid, comp.Trial));
            }

            Assert.That(found, Has.Count.EqualTo(3));
            Assert.That(found.Select(f => f.Trial).Distinct().Count(), Is.EqualTo(2), "only one kind of trial was set adrift.");
            foreach (var (shrine, _) in found)
            {
                var xform = entMan.GetComponent<TransformComponent>(shrine);
                Assert.That(xform.Anchored, "a shrine is loose on its platform.");
                Assert.That(xform.GridUid, Is.Not.Null);
                var grid = xform.GridUid!.Value;
                Assert.That(entMan.GetComponent<GravityComponent>(grid).Enabled, "a shrine's platform holds nobody down.");
                Assert.That(maps.GetAllTiles(grid, entMan.GetComponent<MapGridComponent>(grid)).Count(), Is.GreaterThan(20));
                var away = (xforms.GetWorldPosition(shrine) - centre.Position).Length();
                Assert.That(away, Is.InRange(899f, 2601f), "a shrine drifted outside its band.");
                entMan.DeleteEntity(grid);
            }
        });

        await pair.CleanReturnAsync();
    }

    private static int Windows<T>(Robust.UnitTesting.RobustIntegrationTest.ClientIntegrationInstance client) where T : Control
    {
        return client.ResolveDependency<IUserInterfaceManager>().WindowRoot.Children.OfType<T>().Count();
    }
}
