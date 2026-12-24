using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.IntegrationTests.Tests._WG.Wolfmed;
using Content.Server._WG.Psionics;
using Content.Server._WG.Psionics.Lab;
using Content.Server.Atmos.EntitySystems;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Lab;
using Content.Shared._WG.Psionics.Null;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.ContentPack;
using Robust.Shared.Prototypes;
using Robust.UnitTesting;
using Robust.UnitTesting.Pool;

namespace Content.IntegrationTests.Tests._WG.Psionics;

/// <summary>Whom the lab's sensor floor feels, the cells that burn out in it, and who crosses it after hours.</summary>
[TestFixture]
[TestOf(typeof(WGLivingFloorSystem))]
public sealed class WGLivingFloorTest
{
    [Test]
    public async Task ItFeelsEspersAndNobodyElse()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var psionics = server.System<WGPsionicsSystem>();
        EntityUid strong = default, weak = default, latent = default, plain = default, away = default, desk = default;
        await server.WaitAssertion(() =>
        {
            Lay(server, map);
            strong = Put(server, map, "MobHuman", -3, 0);
            weak = Put(server, map, "MobHuman", 3, 0);
            latent = Put(server, map, "MobHuman", 0, 2);
            plain = Put(server, map, "MobHuman", 0, -2);
            away = Put(server, map, "MobHuman", 9, 0);
            desk = Put(server, map, "WGEsperLabControl", 5, 3);
            psionics.MakePsion(strong, 6, "WGPsionicKinesis", "WGPsionicEcho").Comp.Colour = Color.Red;
            psionics.MakePsion(weak, 1, "WGPsionicKinesis");
            psionics.MakePsion(latent, 0, "WGPsionicKinesis");
            psionics.MakePsion(away, 6, "WGPsionicKinesis", "WGPsionicEcho");
        });
        await pair.RunTicksSync(server.Timing.TickRate);
        await server.WaitAssertion(() =>
        {
            Assert.That(server.EntMan.HasComponent<WGFloorPresenceComponent>(plain), Is.False, "It lit under an ordinary person.");
            Assert.That(server.EntMan.HasComponent<WGFloorPresenceComponent>(latent), Is.False, "It gave a latent away.");
            Assert.That(server.EntMan.HasComponent<WGFloorPresenceComponent>(away), Is.False, "It reached past its own tiles.");
            Assert.That(server.EntMan.TryGetComponent<WGFloorPresenceComponent>(strong, out var one));
            Assert.That(server.EntMan.TryGetComponent<WGFloorPresenceComponent>(weak, out var two));
            Assert.That(one!.Strength, Is.EqualTo(two!.Strength), "The pool gave a rank away.");
            Assert.That(one.Colour.R, Is.GreaterThan(one.Colour.G), "It isn't their own colour.");

            server.System<WGEsperLabControlSystem>().SetFloor((desk, server.EntMan.GetComponent<WGEsperLabControlComponent>(desk)), false);
        });
        await pair.RunTicksSync(server.Timing.TickRate);
        await server.WaitAssertion(() =>
        {
            Assert.That(server.EntMan.HasComponent<WGFloorPresenceComponent>(strong), Is.False, "The console couldn't turn it off.");
            server.System<WGEsperLabControlSystem>().SetFloor((desk, server.EntMan.GetComponent<WGEsperLabControlComponent>(desk)), true);
            server.System<SharedTransformSystem>().SetCoordinates(strong, Tile(map, 9, 1));
        });
        await pair.RunTicksSync(server.Timing.TickRate);
        await server.WaitAssertion(() =>
        {
            Assert.That(server.EntMan.HasComponent<WGFloorPresenceComponent>(strong), Is.False, "They carried it off the floor.");
            Assert.That(server.EntMan.HasComponent<WGFloorPresenceComponent>(weak), "It didn't come back on.");
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task EveryLabTileLightsUnderfoot()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var tiles = server.ResolveDependency<ITileDefinitionManager>();
        var kinds = prototypes.EnumeratePrototypes<WGLivingTilePrototype>().OrderBy(k => k.ID).ToList();
        var people = new List<EntityUid>();
        EntityUid plain = default, beside = default;
        await server.WaitAssertion(() =>
        {
            server.System<AtmosphereSystem>().SetMapAtmosphere(map.MapUid, false, WolfmedIvDripTest.StationAir());
            Assert.That(kinds.Select(k => k.ID), Is.SupersetOf(new[]
                { "WGEsperLabCeramic", "WGEsperLabSensitive", "WGEsperLabService", "WGEsperLabThreshold" }));
            var maps = server.System<SharedMapSystem>();
            for (var x = -2; x < kinds.Count * 6; x++)
                maps.SetTile(map.Grid, map.Grid.Comp, new Vector2i(x, 0), map.Tile.Tile);

            for (var i = 0; i < kinds.Count; i++)
            {
                foreach (var state in kinds[i].States)
                {
                    Assert.That(server.ResolveDependency<IResourceManager>()
                        .ContentFileExists($"/Textures/_WG/Psionics/Lab/Floor/response.rsi/{state}.png"), $"{kinds[i].ID} has no {state}.");
                }

                maps.SetTile(map.Grid, map.Grid.Comp, new Vector2i(i * 6, 0), new Tile(tiles[kinds[i].ID].TileId));
                people.Add(Put(server, map, "MobHuman", i * 6, 0));
                server.System<WGPsionicsSystem>().MakePsion(people[i], 1, "WGPsionicKinesis");
            }

            plain = Put(server, map, "MobHuman", 0, 0);
            beside = Put(server, map, "MobHuman", -1, 0);
            server.System<WGPsionicsSystem>().MakePsion(beside, 1, "WGPsionicKinesis");
        });
        await pair.RunTicksSync(server.Timing.TickRate);
        await server.WaitAssertion(() =>
        {
            for (var i = 0; i < kinds.Count; i++)
                Assert.That(server.EntMan.HasComponent<WGFloorPresenceComponent>(people[i]), $"{kinds[i].ID} stayed dark.");
            Assert.That(server.EntMan.HasComponent<WGFloorPresenceComponent>(plain), Is.False, "It lit under an ordinary person.");
            Assert.That(server.EntMan.HasComponent<WGFloorPresenceComponent>(beside), Is.False, "Ceramic only answers underfoot.");
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task TheClientLightsEachLabSurfaceAndLeavesOrdinaryDeckDark()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var client = pair.Client;
        var map = await pair.CreateTestMap();
        var types = new[] { "WGEsperLabCeramic", "WGEsperLabService", "WGEsperLabThreshold", WGLivingFloor.Tile };
        EntityUid walker = default;
        await server.WaitAssertion(() =>
        {
            Lay(server, map);
            var tiles = server.ResolveDependency<ITileDefinitionManager>();
            for (var i = 0; i < types.Length; i++)
            {
                server.System<SharedMapSystem>().SetTile(map.Grid, map.Grid.Comp, new Vector2i(i - 8, 0),
                    new Tile(tiles[types[i]].TileId));
            }
            walker = Put(server, map, "MobHuman", -8, 0);
            server.PlayerMan.SetAttachedEntity(pair.Player!, walker);
            server.System<WGPsionicsSystem>().MakePsion(walker, 1, "WGPsionicHush");
        });

        var grid = server.EntMan.GetNetEntity(map.Grid.Owner);
        var light = client.System<Content.Client._WG.Psionics.Lab.WGLivingFloorSystem>();
        for (var i = 0; i < types.Length; i++)
        {
            var x = i - 8;
            await server.WaitPost(() => server.System<SharedTransformSystem>().SetCoordinates(walker, Tile(map, x, 0)));
            await pair.RunTicksSync(server.Timing.TickRate);
            await client.WaitAssertion(() =>
            {
                light.FrameUpdate(0.2f);
                var key = (client.EntMan.GetEntity(grid), new Vector2i(x, 0));
                Assert.That(light.Cells.TryGetValue(key, out var cell) && cell.Level > 0f, types[i]);
                Assert.That(light.Cells.ContainsKey((key.Item1, new Vector2i(-8, 1))), Is.False, "Light leaked onto ordinary deck.");
            });
        }
        await server.WaitPost(() => server.System<SharedTransformSystem>().SetCoordinates(walker, Tile(map, -10, 0)));
        await pair.RunTicksSync(server.Timing.TickRate);
        await client.WaitAssertion(() =>
        {
            light.FrameUpdate(WGLivingFloor.Afterglow + 1f);
            Assert.That(light.Cells, Is.Empty, "The light followed the Esper off the lab deck.");
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ABlackoutBurnsTheCellAndGoldMendsIt()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var floor = server.System<WGLivingFloorSystem>();
        EntityUid esper = default, mender = default;
        await server.WaitAssertion(() =>
        {
            Lay(server, map);
            esper = Put(server, map, "MobHuman", 0, 0);
            mender = Put(server, map, "MobHuman", 1, 0);
            var psionics = server.System<WGPsionicsSystem>();
            var psion = psionics.MakePsion(esper, 6, "WGPsionicHush");
            psionics.SetHolds(psion, 0);
            psion.Comp.OverdrawArmed = true;
            Assert.That(psionics.TryCast(psion, "WGPsionicStillwater", null, Tile(map, 1, 0)), "The borrowed cast failed.");
            var cell = floor.CellAt(Grid(server, map), Vector2i.Zero);
            Assert.That(cell, Is.Not.Null, "Nothing burnt.");
            Assert.That(cell!.Value.Comp.Mended, Is.False);
            Assert.That(floor.Burn(esper), Is.Null, "The same cell burnt out twice.");

            var gold = Put(server, map, "IngotGold1", 1, 0);
            Assert.That(server.System<SharedHandsSystem>().TryPickupAnyHand(mender, gold));
            server.System<SharedInteractionSystem>().InteractUsing(mender, gold, cell.Value, Tile(map, 0, 0));
        });
        await pair.RunTicksSync(server.Timing.TickRate * 6);
        await server.WaitAssertion(() =>
        {
            var cell = floor.CellAt(Grid(server, map), Vector2i.Zero);
            Assert.That(cell?.Comp.Mended, Is.True, "Gold didn't mend it.");
            Assert.That(floor.Burn(esper), Is.Not.Null, "A mended cell should be able to burn again.");
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task TheVisitorStandsByTheBurntCellAndGoes()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var floor = server.System<WGLivingFloorSystem>();
        EntityUid visitor = default;
        await server.WaitAssertion(() =>
        {
            Lay(server, map);
            var desk = Put(server, map, "WGEsperLabControl", 5, 3);
            server.System<WGEsperLabControlSystem>().SetFloor((desk, server.EntMan.GetComponent<WGEsperLabControlComponent>(desk)), false);
            Put(server, map, "WGEsperLabCellBurnt", 0, 0);
            visitor = floor.Visit(Grid(server, map), new Vector2i(2, 2), false) ?? default;
            Assert.That(visitor.Valid);
        });
        await pair.RunTicksSync(server.Timing.TickRate * 9);
        await server.WaitAssertion(() =>
        {
            var at = server.EntMan.GetComponent<TransformComponent>(visitor).LocalPosition;
            Assert.That((at - new Vector2(0.5f, 0.5f)).Length(), Is.EqualTo(1f).Within(0.01f), "They didn't stop beside it.");
            Assert.That(server.EntMan.HasComponent<WGFloorPresenceComponent>(visitor), "A switch should make no difference to them.");
        });
        await pair.RunTicksSync(server.Timing.TickRate * 8);
        await server.WaitAssertion(() => Assert.That(server.EntMan.Deleted(visitor), "They never left."));
        await pair.CleanReturnAsync();
    }

    [Test]
    public void TheWholeMessageFitsInTheEastBay()
    {
        var cells = (from x in Enumerable.Range(3, 7) from y in Enumerable.Range(-4, 9) select new Vector2i(x, y)).ToHashSet();
        cells.Remove(new Vector2i(9, -4));
        var phrase = "THAT WAS ENOUGH";
        var letters = WGLivingFloorSystem.LayWords(cells, phrase);
        Assert.That(new string(letters.Select(letter => letter.Letter).ToArray()), Is.EqualTo("thatwasenough"));
        Assert.That(letters.Select(letter => letter.At.Y).Distinct().Count(), Is.EqualTo(3));
        Assert.That(letters.All(letter => cells.Contains(letter.At)));
        cells.RemoveWhere(cell => cell.X == 6);
        Assert.That(WGLivingFloorSystem.LayWords(cells, phrase), Is.Empty);
    }

    [Test]
    public async Task ItOnlyWritesWhatFits()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var floor = server.System<WGLivingFloorSystem>();
        await server.WaitAssertion(() =>
        {
            Lay(server, map);
            var grid = Grid(server, map);
            Assert.That(floor.Cells(grid, Vector2i.Zero), Has.Count.EqualTo(9 * 7));
            Assert.That(floor.Project(grid, Vector2i.Zero, WGNullFloorAct.See));
            Assert.That(floor.Project(grid, Vector2i.Zero, WGNullFloorAct.Enough));
            Assert.That(floor.Project(grid, Vector2i.Zero, (WGNullFloorAct) 255), Is.False);
            Assert.That(floor.Write(grid, Vector2i.Zero, "Still", Color.White), "Five letters should fit in nine cells.");
            Assert.That(floor.Write(grid, Vector2i.Zero, "one of you is missing", Color.White), Is.False);
            Assert.That(floor.Write(grid, Vector2i.Zero, "?!", Color.White), Is.False);
            foreach (var y in Enumerable.Range(-3, 7))
                Put(server, map, "WGEsperLabCellBurnt", 0, y);
            Assert.That(floor.Write(grid, Vector2i.Zero, "still", Color.White), Is.False, "It wrote across dead cells.");
            Assert.That(floor.Write(grid, Vector2i.Zero, "one", Color.White));
        });
        await pair.CleanReturnAsync();
    }

    /// <summary>A floor of 23 by 11 with nine by seven sensor cells in the middle.</summary>
    private static void Lay(RobustIntegrationTest.ServerIntegrationInstance server, TestMapData map)
    {
        server.System<AtmosphereSystem>().SetMapAtmosphere(map.MapUid, false, WolfmedIvDripTest.StationAir());
        var maps = server.System<SharedMapSystem>();
        var sensor = new Tile(server.ResolveDependency<ITileDefinitionManager>()[WGLivingFloor.Tile].TileId);
        for (var x = -11; x <= 11; x++)
        for (var y = -5; y <= 5; y++)
            maps.SetTile(map.Grid, map.Grid.Comp, new Vector2i(x, y), Math.Abs(x) <= 4 && Math.Abs(y) <= 3 ? sensor : map.Tile.Tile);
    }

    private static Entity<MapGridComponent> Grid(RobustIntegrationTest.ServerIntegrationInstance server, TestMapData map)
    {
        return (map.Grid, server.EntMan.GetComponent<MapGridComponent>(map.Grid));
    }

    private static EntityCoordinates Tile(TestMapData map, int x, int y)
    {
        return new EntityCoordinates(map.Grid, x + 0.5f, y + 0.5f);
    }

    private static EntityUid Put(RobustIntegrationTest.ServerIntegrationInstance server, TestMapData map, string prototype, int x, int y)
    {
        return server.EntMan.SpawnAttachedTo(prototype, Tile(map, x, y));
    }
}
