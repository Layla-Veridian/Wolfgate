using System.Numerics;
using Content.IntegrationTests.Tests._WG.Wolfmed;
using Content.Server._WG.Psionics;
using Content.Server._WG.Psionics.Undercurrent;
using Content.Server.Atmos.EntitySystems;
using Content.Shared._Common.Consent;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Undercurrent;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.FixedPoint;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WG.Psionics;

/// <summary>The Undercurrent reaches only those who said yes, never during a fight, and one click ends it for the round.</summary>
[TestFixture]
[TestOf(typeof(WGUndercurrentSystem))]
public sealed class WGUndercurrentTest
{
    private const string Reach = "WGPsionicReach";

    [Test]
    public async Task ReachNeedsConsentAndShakingItOffShutsThePsionOut()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        var undercurrent = server.System<WGUndercurrentSystem>();

        await server.WaitAssertion(() =>
        {
            server.System<AtmosphereSystem>().SetMapAtmosphere(map.MapUid, false, WolfmedIvDripTest.StationAir());
            var psion = entMan.Spawn("MobHuman", new MapCoordinates(new Vector2(380f, -400f), map.MapId));
            var target = entMan.Spawn("MobHuman", new MapCoordinates(new Vector2(382f, -400f), map.MapId));
            var ent = psionics.MakePsion(psion).Value;
            Assert.That(ent.Comp.Powers, Does.Contain((ProtoId<WGPsionicPowerPrototype>) Reach), "a latent has no Undercurrent page.");

            // Someone who has played this body and said nothing: the toggle starts off.
            var consent = entMan.EnsureComponent<ConsentComponent>(target);
            Assert.That(psionics.TryCast(ent, Reach, target, null), Is.False, "the reach held someone who never said yes.");

            consent.ConsentSettings.Toggles[WGUndercurrentSystem.Gentle] = "on";
            consent.ConsentSettings.Toggles[WGUndercurrentSystem.AskFirst] = "off";
            Assert.That(psionics.TryCast(ent, Reach, target, null), "the reach found nothing in someone who said yes.");
            Assert.That(undercurrent.IsReaching(psion, target));

            var tint = new WGUndercurrentPickMessage { Colour = Color.Red, Pattern = WGUndercurrentPattern.Breath, Clear = true, Seconds = 9999f };
            undercurrent.Use(psion, WGUndercurrentKind.Tint, tint);
            var under = entMan.GetComponent<WGUndercurrentComponent>(target);
            var now = server.Timing.CurTime;
            Assert.That(under.TintUntil, Is.GreaterThan(now), "the tint never arrived.");
            Assert.That(under.TintUntil - now, Is.LessThanOrEqualTo(System.TimeSpan.FromSeconds(WGUndercurrentLimits.MaxTint)), "a tint outlasted its cap.");
            Assert.That(under.Reaching, Has.Count.EqualTo(1), "the reached person isn't told who is reaching.");

            // The old switch never enables an emote. The new switch is required on both sides.
            var sender = entMan.EnsureComponent<ConsentComponent>(psion);
            sender.ConsentSettings.Toggles[WGUndercurrentSystem.Gentle] = "on";
            consent.ConsentSettings.Toggles[WGUndercurrentSystem.Written] = "on";
            consent.ConsentSettings.Toggles[WGUndercurrentSystem.Adult] = "on";
            undercurrent.Use(psion, WGUndercurrentKind.Urge, new WGUndercurrentPickMessage { Option = "WGUrgeHum" });
            Assert.That(under.Prompt, Is.Null, "an urge reached someone who only allowed the gentle half.");

            consent.ConsentSettings.Toggles[WGUndercurrentSystem.Urges] = "on";
            sender.ConsentSettings.Toggles[WGUndercurrentSystem.Urges] = "on";
            undercurrent.Use(psion, WGUndercurrentKind.Urge, new WGUndercurrentPickMessage { Option = "WGUrgeHum" });
            Assert.That(under.Prompt?.Id, Is.EqualTo("WGUrgeHum"), "an urge didn't reach someone who allowed it.");

            // An option of another kind is not an urge.
            Assert.That(undercurrent.Reply(target, under.PromptId, WGUndercurrentReplyEvent.Dismiss), Is.True);
            undercurrent.Use(psion, WGUndercurrentKind.Urge, new WGUndercurrentPickMessage { Option = "WGTouchNose" });
            Assert.That(under.Prompt, Is.Null);

            // Paced: the same power again at once does nothing.
            undercurrent.Use(psion, WGUndercurrentKind.Urge, new WGUndercurrentPickMessage { Option = "WGUrgeSmile" });
            Assert.That(under.Prompt, Is.Null, "the Undercurrent isn't paced.");

            undercurrent.ShakeOff(target);
            Assert.That(undercurrent.IsReaching(psion, target), Is.False, "shaking it off left the reach.");
            Assert.That(under.TintUntil, Is.LessThanOrEqualTo(now), "shaking it off left the tint.");
            Assert.That(under.Reaching, Is.Empty);
            Assert.That(psionics.TryCast(ent, Reach, target, null), Is.False, "a psion who was shaken off could reach again.");

            entMan.DeleteEntity(psion);
            entMan.DeleteEntity(target);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task RepliesStayWithTheirOfferAndRespectBothPlayers()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var powers = server.System<WGPsionicsSystem>();
        var system = server.System<WGUndercurrentSystem>();

        await server.WaitAssertion(() =>
        {
            server.System<AtmosphereSystem>().SetMapAtmosphere(map.MapUid, false, WolfmedIvDripTest.StationAir());
            EntityUid Spawn(float x)
            {
                var uid = entities.Spawn("MobHuman", new MapCoordinates(new Vector2(x, -410f), map.MapId));
                var consent = entities.EnsureComponent<ConsentComponent>(uid);
                consent.ConsentSettings.Toggles[WGUndercurrentSystem.Gentle] = "on";
                consent.ConsentSettings.Toggles[WGUndercurrentSystem.AskFirst] = "off";
                return uid;
            }

            var first = Spawn(380);
            var second = Spawn(381);
            var target = Spawn(382);
            var sender = entities.GetComponent<ConsentComponent>(first).ConsentSettings.Toggles;
            var receiver = entities.GetComponent<ConsentComponent>(target).ConsentSettings.Toggles;
            Assert.That(powers.TryCast(powers.MakePsion(first).Value, Reach, target, null));
            Assert.That(powers.TryCast(powers.MakePsion(second).Value, Reach, target, null));
            var under = entities.GetComponent<WGUndercurrentComponent>(target);
            var guard = entities.GetComponent<WGUndercurrentGuardComponent>(target);
            var nose = new WGUndercurrentPickMessage { Option = "WGTouchNose" };
            sender[WGUndercurrentSystem.Touches] = "on";
            system.Use(first, WGUndercurrentKind.Touch, nose);
            Assert.That(under.Prompt, Is.Null, "Both sides must opt in.");
            receiver[WGUndercurrentSystem.Touches] = "on";
            system.Use(first, WGUndercurrentKind.Touch, nose);
            Assert.That(under.Prompt?.Id, Is.EqualTo("WGTouchNose"));
            var id = under.PromptId;
            Assert.That(system.Reply(first, id, 0), Is.False);
            Assert.That(system.Reply(target, id, 99), Is.False);

            entities.GetComponent<ConsentComponent>(second).ConsentSettings.Toggles[WGUndercurrentSystem.Touches] = "on";
            system.Use(second, WGUndercurrentKind.Touch, nose);
            Assert.That(guard.PromptFrom, Is.EqualTo(first));
            Assert.That(system.Reply(target, id, 0));
            Assert.That(under.Prompt, Is.Null);
            Assert.That(system.Reply(target, id, 0), Is.False, "A reply was replayed.");
            Assert.That(entities.HasComponent<WGPsionComponent>(target), Is.False);

            system.Use(second, WGUndercurrentKind.Touch, nose);
            Assert.That(guard.PromptFrom, Is.EqualTo(second));
            Assert.That(system.Reply(target, id, 0), Is.False, "A stale click answered a new prompt.");
            under.PromptUntil = server.Timing.CurTime;
            Assert.That(system.Reply(target, under.PromptId, 0), Is.False, "An expired reply went through.");

            sender[WGUndercurrentSystem.Urges] = receiver[WGUndercurrentSystem.Urges] = "on";
            var urge = new WGUndercurrentPickMessage { Option = "WGUrgeWave" };
            system.Use(first, WGUndercurrentKind.Urge, urge);
            Assert.That(under.Prompt?.Id, Is.EqualTo("WGUrgeWave"));
            sender[WGUndercurrentSystem.Urges] = "off";
            Assert.That(system.Reply(target, under.PromptId, 0), Is.False);
            Assert.That(under.Prompt, Is.Null);
            Assert.That(system.IsReaching(first, target));

            var thought = WGUndercurrentKind.Thought;
            var written = new WGUndercurrentPickMessage { Option = "WGThoughtOwn", Words = "Hello" };
            var preset = new WGUndercurrentPickMessage { Option = "WGThoughtAir", Words = "Injected" };
            sender[WGUndercurrentSystem.Thoughts] = receiver[WGUndercurrentSystem.Thoughts] = "on";
            system.Use(first, thought, written);
            system.Use(first, thought, preset);
            Assert.That(guard.Next.ContainsKey((first, thought)), Is.False);
            preset.Words = null;
            system.Use(first, thought, preset);
            Assert.That(guard.Next.Remove((first, thought)), "A fixed thought required Adult content.");

            sender[WGUndercurrentSystem.Written] = receiver[WGUndercurrentSystem.Written] = "on";
            sender[WGUndercurrentSystem.Adult] = "on";
            system.Use(first, thought, written);
            Assert.That(guard.Next.ContainsKey((first, thought)), Is.False);
            receiver[WGUndercurrentSystem.Adult] = "on";
            receiver[WGUndercurrentSystem.Thoughts] = "off";
            system.Use(first, thought, preset);
            Assert.That(guard.Next.ContainsKey((first, thought)), Is.False);
            system.Use(first, thought, written);
            Assert.That(guard.Next.ContainsKey((first, thought)));

            guard.Next.Remove((first, WGUndercurrentKind.Touch));
            system.Use(first, WGUndercurrentKind.Touch, nose);
            Assert.That(under.Prompt, Is.Not.Null);
            system.ShakeOff(target);
            Assert.That(under.Prompt, Is.Null);
            Assert.That(system.Reply(target, under.PromptId, 0), Is.False);

            entities.DeleteEntity(first);
            entities.DeleteEntity(second);
            entities.DeleteEntity(target);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task AFightEndsItAndKeepsItOutForAWhile()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        var undercurrent = server.System<WGUndercurrentSystem>();

        await server.WaitAssertion(() =>
        {
            server.System<AtmosphereSystem>().SetMapAtmosphere(map.MapUid, false, WolfmedIvDripTest.StationAir());
            var psion = entMan.Spawn("MobHuman", new MapCoordinates(new Vector2(380f, -420f), map.MapId));
            var target = entMan.Spawn("MobHuman", new MapCoordinates(new Vector2(382f, -420f), map.MapId));
            var ent = psionics.MakePsion(psion).Value;
            var consent = entMan.EnsureComponent<ConsentComponent>(target);
            consent.ConsentSettings.Toggles[WGUndercurrentSystem.Gentle] = "on";
            consent.ConsentSettings.Toggles[WGUndercurrentSystem.AskFirst] = "off";

            Assert.That(psionics.TryCast(ent, Reach, target, null));
            undercurrent.Use(psion, WGUndercurrentKind.Thread, new WGUndercurrentPickMessage { Seconds = 120f });
            var under = entMan.GetComponent<WGUndercurrentComponent>(target);
            Assert.That(under.ThreadUntil, Is.GreaterThan(server.Timing.CurTime));

            var blunt = new DamageSpecifier(server.ProtoMan.Index<DamageTypePrototype>("Blunt"), FixedPoint2.New(5));
            server.System<DamageableSystem>().TryChangeDamage(target, blunt, true);
            Assert.That(undercurrent.IsReaching(psion, target), Is.False, "being hurt didn't end the reach.");
            Assert.That(under.ThreadUntil, Is.LessThanOrEqualTo(server.Timing.CurTime), "being hurt didn't cut the thread.");
            Assert.That(psionics.TryCast(ent, Reach, target, null), Is.False, "someone who was just hurt could be reached.");

            // Half a minute on, with nothing more happening to them, they can be reached again.
            var guard = entMan.GetComponent<WGUndercurrentGuardComponent>(target);
            guard.LastFight = server.Timing.CurTime - WGUndercurrentSystem.FightLock - System.TimeSpan.FromSeconds(1);
            Assert.That(psionics.TryCast(ent, Reach, target, null), "the fight never wore off.");

            entMan.DeleteEntity(psion);
            entMan.DeleteEntity(target);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public void APsionsOwnWordsAreMadeSafe()
    {
        Assert.That(WGUndercurrentSystem.Clean("  a [bold]walk[/bold]\n to   the deck "), Is.EqualTo("a boldwalk/bold to the deck"));
        Assert.That(WGUndercurrentSystem.Clean("see http://example.invalid/x www.example.invalid now"), Is.EqualTo("see now"));
        Assert.That(WGUndercurrentSystem.Clean("\"quoted\""), Is.EqualTo("quoted"), "a thought must never read as speech.");
        Assert.That(WGUndercurrentSystem.Clean(new string('a', 300)), Has.Length.EqualTo(WGUndercurrentLimits.MaxWords));
        Assert.That(WGUndercurrentSystem.Clean(" \n "), Is.Empty);
        Assert.That(WGUndercurrentSystem.Clean(null), Is.Empty);
    }
}
