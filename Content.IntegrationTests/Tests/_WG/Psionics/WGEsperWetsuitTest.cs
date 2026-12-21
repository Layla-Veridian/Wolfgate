using System.Numerics;
using Content.Shared._WG.Genitals;
using Content.Shared._WG.Genitals.Systems;
using Content.Shared._WG.Psionics.Clothing;
using Content.Shared.Foldable;
using Content.Shared.Inventory;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._WG.Psionics;

[TestFixture]
[TestOf(typeof(WGEsperWetsuitSystem))]
public sealed class WGEsperWetsuitTest
{
    [Test]
    public async Task UnzipWhileWornChangesOnlyChestCoverage()
    {
        await using var pair = await PoolManager.GetServerClient();
        var map = await pair.CreateTestMap();
        var server = pair.Server;
        var ents = server.EntMan;
        var folds = server.System<FoldableSystem>();
        var inventory = server.System<InventorySystem>();
        var coverage = server.System<GenitalCoverageSystem>();

        await server.WaitAssertion(() =>
        {
            var position = new MapCoordinates(Vector2.Zero, map.MapId);
            var wearer = ents.SpawnEntity("MobHuman", position);
            foreach (var name in new[] { "Sounding", "Current", "Mantle", "Riptide", "Nacre" })
            {
                var item = ents.SpawnEntity($"WGClothingUniformJumpsuitEsper{name}", position);
                Assert.That(ents.HasComponent<WGEsperWetsuitComponent>(item), Is.True, name);
                var fold = ents.GetComponent<FoldableComponent>(item);
                Assert.That(inventory.TryEquip(wearer, item, "jumpsuit", silent: true, force: true), Is.True, name);
                Assert.That(folds.IsFolded(item), Is.False);
                Assert.That(coverage.GetItemRegions(item), Is.EqualTo(GenitalRegion.All));

                Assert.That(folds.TryToggleFold(item, fold), Is.True, name);
                Assert.That(coverage.GetItemRegions(item), Is.EqualTo(GenitalRegion.Groin));
                Assert.That(coverage.IsRegionCoveredByClothing(wearer, GenitalRegion.Chest), Is.False);
                Assert.That(coverage.IsRegionCoveredByClothing(wearer, GenitalRegion.Groin), Is.True);

                Assert.That(folds.TryToggleFold(item, fold), Is.True, name);
                Assert.That(coverage.GetItemRegions(item), Is.EqualTo(GenitalRegion.All));
                Assert.That(coverage.IsRegionCoveredByClothing(wearer, GenitalRegion.Chest), Is.True);
                Assert.That(inventory.TryUnequip(wearer, "jumpsuit", silent: true, force: true), Is.True);
                ents.DeleteEntity(item);
            }
            ents.DeleteEntity(wearer);
        });

        await pair.CleanReturnAsync();
    }
}
