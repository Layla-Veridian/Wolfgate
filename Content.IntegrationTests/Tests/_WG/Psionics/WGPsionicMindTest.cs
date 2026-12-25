#nullable enable
using System.Linq;
using System.Numerics;
using Content.Client._WG.Psionics.Mind;
using Content.Client._WG.Psionics.Undertow;
using Content.Client._WG.Warmth;
using Content.Server._WG.Psionics;
using Content.Shared._WG.Psionics;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.FixedPoint;
using Robust.Client.UserInterface;
using Robust.Shared.ContentPack;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._WG.Psionics;

/// <summary>An Esper shuts their eyes, sees their powers round them, and is thrown out by pain.</summary>
[TestFixture]
[TestOf(typeof(WGPsionicMindSystem))]
public sealed class WGPsionicMindTest
{
    [Test]
    public async Task EveryPowerHasASignAndAnImpression()
    {
        await using var pair = await PoolManager.GetServerClient();
        var client = pair.Client;
        var files = client.ResolveDependency<IResourceManager>();
        var words = client.ResolveDependency<ILocalizationManager>();
        await client.WaitAssertion(() =>
        {
            Assert.Multiple(() =>
            {
                foreach (var power in client.ProtoMan.EnumeratePrototypes<WGPsionicPowerPrototype>())
                {
                    Assert.That(words.HasString($"wg-mind-power-{power.ID}"), $"{power.ID} has no impression in mind.ftl.");
                    if (power.Icon is SpriteSpecifier.Rsi icon)
                    {
                        Assert.That(files.ContentFileExists(new ResPath($"/Textures/_WG/Psionics/Mind/signs.rsi/{icon.RsiState}.png")),
                            $"{power.ID} has no sign. Run Tools/_WG/Psionics/gen_mind_signs.py.");
                    }
                }
            });
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ShuttingTheEyesAndBeingThrownOut()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true, DummyTicker = false });
        var server = pair.Server;
        var client = pair.Client;
        var map = await pair.CreateTestMap();
        EntityUid mob = default;
        await server.WaitPost(() =>
        {
            mob = server.EntMan.Spawn("MobHuman", new MapCoordinates(Vector2.Zero, map.MapId));
            server.PlayerMan.SetAttachedEntity(pair.Player!, mob);
            server.System<WGPsionicsSystem>().MakePsion(mob);
        });
        await pair.RunTicksSync(20);

        var mind = client.System<WGPsionicMindSystem>();
        var ui = client.ResolveDependency<IUserInterfaceManager>();
        await client.WaitAssertion(() =>
        {
            Assert.That(ui.ActiveScreen, Is.Not.Null);
            Assert.That(mind.Inside, Is.False);
            Assert.That(mind.Toggle(), "an Esper can shut their eyes.");
            Assert.That(mind.Inside);
            for (var i = 0; i < 20; i++)
            {
                mind.FrameUpdate(0.1f);
            }
        });
        await pair.RunTicksSync(20);
        await client.WaitAssertion(() =>
        {
            Assert.That(client.System<WGPsionicLookSystem>().Looking, "Sense comes on with the eyes shut.");
            Assert.That((mind.Away, Gauge()), Is.EqualTo((true, 0f)), "nothing of the room lies over it.");
            Assert.That(mind.OpenOnEscape(), "Escape opens them.");
            Assert.That(mind.OpenOnEscape(), Is.False, "and then does what it always did.");
            for (var i = 0; i < 20; i++)
            {
                mind.FrameUpdate(0.1f);
            }
        });
        await pair.RunTicksSync(20);
        await client.WaitAssertion(() =>
        {
            Assert.That(client.System<WGPsionicLookSystem>().Looking, Is.False, "Sense goes off again.");
            Assert.That((mind.Away, Gauge()), Is.EqualTo((false, 1f)), "and the gauges come back.");
            Assert.That(mind.Toggle());
            for (var i = 0; i < 20; i++)
            {
                mind.FrameUpdate(0.1f);
            }
        });

        // A scratch lets them be. A blow doesn't.
        await Hurt(1);
        await client.WaitAssertion(() => Assert.That(mind.Inside));
        await Hurt(10);
        await client.WaitAssertion(() => Assert.That(mind.Inside, Is.False));
        await pair.CleanReturnAsync();
        return;

        float Gauge() => ui.PopupRoot.Children.OfType<WGWarmthHud>().Single().Modulate.A;

        async Task Hurt(int amount)
        {
            await server.WaitPost(() =>
            {
                var blunt = server.ProtoMan.Index<DamageTypePrototype>("Blunt");
                server.System<DamageableSystem>().TryChangeDamage(mob, new DamageSpecifier(blunt, FixedPoint2.New(amount)), true);
            });
            await pair.RunTicksSync(10);
        }
    }
}
