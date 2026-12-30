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
/// A trader's dialogue tree: topics and the way back, unlocks by what was heard, options shown only while something is
/// held, and a greeting for a customer who comes back.
/// </summary>
[TestFixture]
[TestOf(typeof(TraderSystem))]
public sealed class TraderTopicsTest
{
    [TestPrototypes]
    private const string Prototypes = @"
- type: Tag
  id: WGTraderTopicsTestKnown

- type: entity
  parent: BaseItem
  id: WGTraderTopicsTestToken
  components:
  - type: Sprite
    sprite: Objects/Misc/bureaucracy.rsi
    state: paper

- type: entity
  parent: WGTraderTopicsTestToken
  id: WGTraderTopicsTestKnownToken
  components:
  - type: Tag
    tags: [ WGTraderTopicsTestKnown ]

- type: traderDialogue
  id: WGTraderTopicsTestDialogue
  greeting: trader-clothes-greeting
  returnGreeting: trader-curios-greeting
  farewell: trader-clothes-farewell
  options:
  - id: outer
    prompt: trader-clothes-prompt-who
    response: trader-clothes-response-who
    options:
    - id: first
      prompt: trader-clothes-prompt-shop
      response: trader-clothes-response-shop
    - id: second
      prompt: trader-clothes-prompt-who
      response: trader-curios-response-shop
      afterHeard: [ first ]
  - id: later
    prompt: trader-clothes-prompt-shop
    response: trader-clothes-response-shop
    afterCount: 3
  - id: known
    prompt: trader-clothes-prompt-shop
    response: trader-clothes-response-shop
    showing:
      tags: [ WGTraderTopicsTestKnown ]
  - id: any
    prompt: trader-clothes-prompt-shop
    response: trader-clothes-response-shop
    showing:
      components: [ Item ]
    notShowing:
      tags: [ WGTraderTopicsTestKnown ]

- type: entity
  parent: WGBaseTrader
  id: WGTraderTopicsTestTrader
  components:
  - type: Trader
    dialogue: WGTraderTopicsTestDialogue
";

    [Test]
    public async Task TopicsUnlocksAndMemory()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var ent = server.EntMan;
        var traders = ent.System<TraderSystem>();
        var hands = ent.System<SharedHandsSystem>();

        EntityUid customer = default, other = default, token = default;
        Entity<TraderComponent>? spawned = null;
        await server.WaitPost(() =>
        {
            var uid = ent.SpawnAtPosition("WGTraderTopicsTestTrader", new EntityCoordinates(map.Grid.Owner, 0.5f, 0.5f));
            spawned = (uid, ent.GetComponent<TraderComponent>(uid));
            customer = ent.SpawnAtPosition("MobHuman", new EntityCoordinates(map.Grid.Owner, 0.5f, -0.5f));
            other = ent.SpawnAtPosition("MobHuman", new EntityCoordinates(map.Grid.Owner, 1.5f, 0.5f));
        });
        var trader = spawned!.Value;

        string[] Shown() => trader.Comp.ShownOptions.Select(o => o?.Id ?? "back").ToArray();
        Task ShownAre(params string[] ids) => PoolManager.WaitUntil(server, () => Shown().SequenceEqual(ids) && trader.Comp.ReplyAt == null);
        Task Pick(EntityUid who, int index) => server.WaitPost(() =>
            ent.EventBus.RaiseLocalEvent(trader, new TraderDialogueSelectMessage(index) { Actor = who, UiKey = TraderUiKey.Dialogue }));

        await server.WaitAssertion(() =>
        {
            Assert.That(traders.TryStartConversation(trader, customer), Is.True);
            Assert.That(trader.Comp.CurrentLine, Is.EqualTo(Loc.GetString("trader-clothes-greeting")), "a first meeting gets the usual greeting.");
            Assert.That(Shown(), Is.EqualTo(new[] { "outer" }), "locked options and those for shown things are hidden.");
        });

        // Into the topic, where one answer unlocks the next.
        await Pick(customer, 0);
        await ShownAre("first", "back");
        await Pick(customer, 0);
        await ShownAre("first", "second", "back");
        await server.WaitAssertion(() => Assert.That(traders.HasHeard(trader, customer, trader.Comp.ShownOptions[0]!), Is.True));
        var answer = string.Empty;
        await server.WaitPost(() => answer = Loc.GetString("trader-curios-response-shop"));
        await Pick(customer, 1);
        await PoolManager.WaitUntil(server, () => trader.Comp.CurrentLine == answer);

        // Back out. Three answers heard unlock the last option of the first menu.
        await Pick(customer, 2);
        await ShownAre("outer", "later");

        // Something held up brings its own option, and only the one it is meant for.
        await server.WaitAssertion(() =>
        {
            token = ent.SpawnAtPosition("WGTraderTopicsTestToken", ent.GetComponent<TransformComponent>(customer).Coordinates);
            Assert.That(hands.TryPickupAnyHand(customer, token), Is.True);
        });
        await ShownAre("outer", "later", "any");
        await server.WaitAssertion(() =>
        {
            ent.DeleteEntity(token);
            token = ent.SpawnAtPosition("WGTraderTopicsTestKnownToken", ent.GetComponent<TransformComponent>(customer).Coordinates);
            Assert.That(hands.TryPickupAnyHand(customer, token), Is.True);
        });
        await ShownAre("outer", "later", "known");
        await Pick(customer, 2);
        await PoolManager.WaitUntil(server, () => trader.Comp.ReplyAt == null);

        await server.WaitAssertion(() =>
        {
            Assert.That(hands.IsHolding(customer, token), Is.True, "what is shown isn't taken.");

            traders.EndConversation(trader, farewell: false);
            Assert.That(traders.TryStartConversation(trader, customer), Is.True);
            Assert.That(trader.Comp.CurrentLine, Is.EqualTo(Loc.GetString("trader-curios-greeting")), "somebody who comes back is greeted as such.");
            Assert.That(traders.HasHeard(trader, customer, trader.Comp.ShownOptions[0]!), Is.True, "what was heard is kept for the round.");
            traders.EndConversation(trader, farewell: false);

            // Memory belongs to one customer.
            Assert.That(traders.TryStartConversation(trader, other), Is.True);
            Assert.That(trader.Comp.CurrentLine, Is.EqualTo(Loc.GetString("trader-clothes-greeting")));
            Assert.That(Shown(), Is.EqualTo(new[] { "outer" }));
            traders.EndConversation(trader, farewell: false);
        });

        await pair.CleanReturnAsync();
    }
}
