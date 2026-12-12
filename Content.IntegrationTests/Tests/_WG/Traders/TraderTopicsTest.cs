#nullable enable
using System.Linq;
using Content.Server._WG.Traders;
using Content.Shared._WG.Traders;
using Content.Shared.Hands.EntitySystems;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._WG.Traders;

/// <summary>
/// A trader's dialogue tree: topics and the way back, unlocks by what was heard, species-only options, options shown
/// only while something is held, and greetings for returning customers and by species.
/// </summary>
[TestFixture]
[TestOf(typeof(TraderSystem))]
public sealed class TraderTopicsTest
{
    [TestPrototypes]
    private const string Prototypes = @"
- type: traderDialogue
  id: WGTraderTopicsTestDialogue
  greeting: trader-clothes-greeting
  returnGreeting: wg-moyo-lore-talia-greeting-return
  speciesGreetings:
    WGMoyo: wg-moyo-lore-talia-greeting-moyo
  farewell: trader-clothes-farewell
  options:
  - id: outer
    prompt: wg-moyo-lore-talia-prompt-moyo
    response: wg-moyo-lore-talia-response-moyo
    options:
    - id: first
      prompt: wg-moyo-lore-talia-prompt-pharus
      response: wg-moyo-lore-talia-response-pharus
    - id: second
      prompt: wg-moyo-lore-talia-prompt-few
      response: wg-moyo-lore-talia-response-few
      afterHeard: [ first ]
  - id: kin
    prompt: wg-moyo-lore-talia-prompt-home
    response: wg-moyo-lore-talia-response-home
    species: [ WGMoyo ]
  - id: stranger
    prompt: wg-moyo-lore-talia-prompt-who
    response: wg-moyo-lore-talia-response-who
    notSpecies: [ WGMoyo ]
  - id: shown
    prompt: wg-moyo-lore-talia-prompt-show-pack
    response: wg-moyo-lore-talia-response-show-pack
    showing:
      components: [ WGMoyoDeepBluePack ]

- type: entity
  parent: WGBaseTrader
  id: WGTraderTopicsTestTrader
  components:
  - type: Trader
    dialogue: WGTraderTopicsTestDialogue
";

    private const string Human = "MobHuman";
    private const string Moyo = "WGMobMoyo";
    private const string Pack = "WGDeepBluePack";

    [Test]
    public async Task TopicsUnlocksAndConditions()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();

        var entMan = server.EntMan;
        var traderSys = entMan.System<TraderSystem>();
        var hands = entMan.System<SharedHandsSystem>();
        var gridUid = map.Grid.Owner;

        var trader = EntityUid.Invalid;
        var human = EntityUid.Invalid;
        var moyo = EntityUid.Invalid;

        await server.WaitPost(() =>
        {
            trader = entMan.SpawnEntity("WGTraderTopicsTestTrader", new EntityCoordinates(gridUid, 0.5f, 0.5f));
            human = entMan.SpawnEntity(Human, new EntityCoordinates(gridUid, 0.5f, -0.5f));
            moyo = entMan.SpawnEntity(Moyo, new EntityCoordinates(gridUid, 1.5f, 0.5f));
        });

        await pair.RunTicksSync(5);

        string[] Shown(TraderComponent comp) => comp.ShownOptions.Select(o => o?.Id ?? "back").ToArray();

        await server.WaitAssertion(() =>
        {
            var comp = entMan.GetComponent<TraderComponent>(trader);
            Assert.That(traderSys.TryStartConversation((trader, comp), human), Is.True);
            Assert.That(comp.CurrentLine, Is.EqualTo(Loc.GetString("trader-clothes-greeting")),
                "A first meeting gets the usual greeting.");
            Assert.That(Shown(comp), Is.EqualTo(new[] { "outer", "stranger" }),
                "A human sees neither the kin option nor the shown-item one.");

            Select(entMan, trader, human, 0);
        });

        await pair.RunTicksSync(30);

        await server.WaitAssertion(() =>
        {
            var comp = entMan.GetComponent<TraderComponent>(trader);
            Assert.That(comp.CurrentLine, Is.EqualTo(Loc.GetString("wg-moyo-lore-talia-response-moyo")));
            Assert.That(Shown(comp), Is.EqualTo(new[] { "first", "back" }),
                "Inside the topic: the locked option is hidden and the way back is last.");

            Select(entMan, trader, human, 0);
        });

        await pair.RunTicksSync(30);

        await server.WaitAssertion(() =>
        {
            var comp = entMan.GetComponent<TraderComponent>(trader);
            Assert.That(Shown(comp), Is.EqualTo(new[] { "first", "second", "back" }),
                "Hearing the first option unlocks the second.");

            Select(entMan, trader, human, 2);
            Assert.That(comp.MenuPath, Is.Empty, "Back leads out of the topic.");
            Assert.That(Shown(comp), Is.EqualTo(new[] { "outer", "stranger" }));

            // Something held that the trader reacts to shows its option within a refresh.
            var pack = entMan.SpawnEntity(Pack, entMan.GetComponent<TransformComponent>(human).Coordinates);
            Assert.That(hands.TryPickupAnyHand(human, pack), Is.True);
        });

        await pair.RunTicksSync(90);

        await server.WaitAssertion(() =>
        {
            var comp = entMan.GetComponent<TraderComponent>(trader);
            Assert.That(Shown(comp), Is.EqualTo(new[] { "outer", "stranger", "shown" }),
                "Holding a deep-blue pack shows its option.");

            traderSys.EndConversation((trader, comp), farewell: false);
            Assert.That(traderSys.TryStartConversation((trader, comp), human), Is.True);
            Assert.That(comp.CurrentLine, Is.EqualTo(Loc.GetString("wg-moyo-lore-talia-greeting-return")),
                "A returning customer is welcomed back.");
            Assert.That(traderSys.HasHeard((trader, comp), human, comp.ShownOptions[0]!), Is.True,
                "What was heard is remembered across conversations.");
            traderSys.EndConversation((trader, comp), farewell: false);

            Assert.That(traderSys.TryStartConversation((trader, comp), moyo), Is.True);
            Assert.That(comp.CurrentLine, Is.EqualTo(Loc.GetString("wg-moyo-lore-talia-greeting-moyo")),
                "A Moyo is greeted as kin.");
            Assert.That(Shown(comp), Is.EqualTo(new[] { "outer", "kin" }),
                "A Moyo sees the kin option and not the stranger one; hearing is per customer.");
            Assert.That(traderSys.HasHeard((trader, comp), moyo, comp.ShownOptions[0]!), Is.False);
            traderSys.EndConversation((trader, comp), farewell: false);
        });

        await pair.CleanReturnAsync();
    }

    private static void Select(IEntityManager entMan, EntityUid trader, EntityUid customer, int index)
    {
        entMan.EventBus.RaiseLocalEvent(trader, new TraderDialogueSelectMessage(index)
        {
            Actor = customer,
            UiKey = TraderUiKey.Dialogue,
        });
    }
}
