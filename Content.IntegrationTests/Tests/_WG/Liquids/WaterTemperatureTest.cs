#nullable enable
using System.Numerics;
using System.Threading.Tasks;
using Content.Server._WG.Liquids;
using Content.Shared._WG.Liquids;
using Content.Shared.Gravity;
using Content.Shared.Maps;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._WG.Liquids;

/// <summary>The sea cools with depth to its deep temperature, a recipe can fix the surface, and off a world water stays 25 C.</summary>
[TestFixture]
[TestOf(typeof(WGSeaSpillSystem))]
public sealed class WaterTemperatureTest
{
    [Test]
    public void DepthRunsFromSurfaceToDeep()
    {
        Assert.Multiple(() =>
        {
            Assert.That(WGWaterTemperature.AtDepth(298.15f, 277.15f, 0f), Is.EqualTo(298.15f).Within(0.001f));
            Assert.That(WGWaterTemperature.AtDepth(298.15f, 277.15f, 4f), Is.EqualTo(287.65f).Within(0.001f));
            Assert.That(WGWaterTemperature.AtDepth(298.15f, 277.15f, 20f), Is.EqualTo(277.15f).Within(0.001f));
            Assert.That(WGWaterTemperature.AtDepth(275f, 277.15f, 8f), Is.EqualTo(275f).Within(0.001f),
                "Water below is never warmer than at the surface.");
            Assert.That(WGWaterTemperature.FromAir(180f), Is.EqualTo(WGWaterTemperature.Coldest));
            Assert.That(WGWaterTemperature.FromAir(330f), Is.EqualTo(WGWaterTemperature.Warmest));
        });
    }

    [TestCase("WGTrenchBed", 277.15f)]
    [TestCase("WGChannelBed", 285.18f)]
    [TestCase("WGSandBed", 289.6f)]
    public async Task DiversFeelTheDepthOfTheBed(string bed, float kelvin)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var em = server.EntMan;
        var scene = await pair.CreateTestMap();
        var maps = server.System<SharedMapSystem>();
        var tiles = server.ResolveDependency<ITileDefinitionManager>();
        var spills = server.System<WGSeaSpillSystem>();
        await server.WaitAssertion(() =>
        {
            var grid = scene.Grid;
            maps.SetTile(grid, Vector2i.Zero, new Tile(tiles[bed].TileId));
            em.EnsureComponent<WGSwimBelowComponent>(grid);
            var gravity = em.EnsureComponent<GravityComponent>(grid);
            gravity.Enabled = gravity.Inherent = true;
            em.Dirty(grid, gravity);
            var ocean = em.EnsureComponent<WGOceanLayerComponent>(scene.MapUid);
            ocean.Submerged = true;
            ocean.SeaTemperature = 290f;
            ocean.DeepTemperature = 277.15f;
            var diver = em.SpawnAttachedTo("MobHuman", maps.GridTileToLocal(grid, grid.Comp, Vector2i.Zero));
            Assert.That(spills.Immersion(diver, out var fraction), Is.EqualTo(kelvin).Within(0.05f));
            Assert.That(fraction, Is.EqualTo(1f));
            Assert.That(spills.FloodWater(grid, Vector2i.Zero), Is.EqualTo(277.15f).Within(0.05f),
                "A seabed compartment with no sea mapped above it takes trench water.");
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task WaterOffAWorldStaysAtTwentyFive()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var scene = await pair.CreateTestMap();
        var spills = server.System<WGSeaSpillSystem>();
        await server.WaitAssertion(() =>
        {
            Assert.That(spills.SurfaceWater(scene.MapUid), Is.EqualTo(WGWaterTemperature.Default));
            Assert.That(spills.SeaWater(scene.MapUid, 8f), Is.EqualTo(WGWaterTemperature.Default));
        });
        await pair.CleanReturnAsync();
    }
}
