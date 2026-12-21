using System.Numerics;
using Content.IntegrationTests.Tests._WG.Wolfmed;
using Content.Server._WG.Psionics;
using Content.Server._WG.Psionics.Focus;
using Content.Server._WG.Psionics.Manifest;
using Content.Server.Atmos.EntitySystems;
using Content.Shared._WG.Gags;
using Content.Shared.Hands.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._WG.Psionics;

[TestFixture]
[TestOf(typeof(WGManifestSystem))]
public sealed class WGManifestTest
{
    [Test]
    public async Task OneProjectionOneTimer()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entities = server.EntMan;
        var psionics = server.System<WGPsionicsSystem>();
        var manifest = server.System<WGManifestSystem>();
        var hands = server.System<SharedHandsSystem>();
        var focus = server.System<WGPsionicFocusSystem>();
        var owner = EntityUid.Invalid;
        var last = EntityUid.Invalid;

        await server.WaitAssertion(() =>
        {
            server.System<AtmosphereSystem>().SetMapAtmosphere(map.MapUid, false, WolfmedIvDripTest.StationAir());
            var pos = new MapCoordinates(new Vector2(200f, 200f), map.MapId);
            owner = entities.SpawnEntity("MobHuman", pos);
            var other = entities.SpawnEntity("MobHuman", pos);
            var psion = psionics.MakePsion(owner, 1, "WGPsionicKinesis");
            psionics.SetHolds(psion, 2);
            var real = entities.SpawnEntity("Crowbar", pos);
            Assert.That(hands.TryPickup(owner, real), Is.True);
            Assert.That(psionics.TryCast(psion, "WGPsionicManifest", null, null), Is.False);
            Assert.That(psion.Comp.Holds, Is.EqualTo(2));
            Assert.That(hands.GetActiveItem(owner), Is.EqualTo(real));
            entities.DeleteEntity(real);
            Assert.That(psionics.TryCast(psion, "WGPsionicManifest", null, null), Is.True);
            Assert.That(psion.Comp.Holds, Is.EqualTo(1));
            var first = hands.GetActiveItem(owner)!.Value;
            var deadline = entities.GetComponent<WGPsionicFocusComponent>(owner).Until;
            Assert.That(entities.GetComponent<WGGagsComponent>(first).Colors[0], Is.EqualTo(psion.Comp.Colour));
            Assert.That(manifest.Reshape(other, first, "WGManifestProbe"), Is.False);
            Assert.That(manifest.Reshape(owner, first, "WGManifestSabre"), Is.False);
            Assert.That(manifest.Reshape(owner, first, "WGManifestTwin"), Is.False);
            Assert.That(manifest.Reshape(owner, first, "WGManifestBuckler"), Is.False);
            Assert.That(manifest.Reshape(owner, first, "WGManifestProbe"), Is.True);
            last = hands.GetActiveItem(owner)!.Value;
            Assert.That(last, Is.Not.EqualTo(first));
            Assert.That(entities.EntityExists(first), Is.False);
            Assert.That(entities.GetComponent<WGPsionicFocusComponent>(owner).Until, Is.EqualTo(deadline));
            Assert.That(psion.Comp.Holds, Is.EqualTo(1));
            Assert.That(hands.TryDrop(owner, last), Is.True);
            Assert.That(focus.IsFocused(owner), Is.False);
            entities.DeleteEntity(other);
        });

        await pair.RunTicksSync(3);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.EntityExists(last), Is.False);
            entities.DeleteEntity(owner);
        });
        await pair.CleanReturnAsync();
    }
}
