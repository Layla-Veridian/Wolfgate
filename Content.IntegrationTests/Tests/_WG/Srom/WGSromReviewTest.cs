#nullable enable
using System.Linq;
using System.Reflection;
using Content.Client.UserInterface.Controls;
using Content.IntegrationTests.Tests._WG.MentorHelp;
using Content.IntegrationTests.Tests._WG.MentorObserve;
using Content.Server._WG.Srom;
using Content.Server.Preferences.Managers;
using Content.Shared._WG.Srom;
using Content.Shared.GameTicking;
using Content.Shared.Mind;
using Content.Shared.Preferences;
using Content.Shared.Verbs;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._WG.Srom;

/// <summary>The parts of a visit a player meets before the dream: whose garden it is, and the prompt for a thought.</summary>
[TestFixture, TestOf(typeof(WGSromSystem))]
public sealed class WGSromReviewTest
{
    /// <summary>Paying for a loadout replaces the stored profile during the spawn. The garden must still be found.</summary>
    [TestCase(false)]
    [TestCase(true)]
    public async Task SanctuaryIsFoundAfterPaidLoadout(bool paid)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var map = await MentorObserveTest.BreathableMap(pair);
        var session = pair.Player!;
        EntityUid body = default;
        await server.WaitAssertion(() =>
        {
            server.CfgMan.SetCVar(WGSromCVars.Enabled, true);
            body = server.EntMan.Spawn("RMCMobSkrell", new MapCoordinates(0, 0, map));
            var store = server.ResolveDependency<IServerPreferencesManager>();
            var prefs = store.GetPreferences(session.UserId);
            var spawned = (HumanoidCharacterProfile) prefs.SelectedCharacter;
            if (paid)
                store.SetProfile(session.UserId, prefs.SelectedCharacterIndex, spawned.WithBankBalance(spawned.BankBalance - 50));
            var ev = new PlayerSpawnCompleteEvent(body, session, null, false, true, 0, EntityUid.Invalid, spawned);
            typeof(WGSromSystem).GetMethod("Identify", BindingFlags.Instance | BindingFlags.NonPublic)!
                .Invoke(server.System<WGSromSystem>(), [ev]);
        });
        await pair.RunTicksSync(60);
        await server.WaitAssertion(() =>
        {
            Assert.That(server.EntMan.TryGetComponent<WGSromOwnerComponent>(body, out var owner), "No sanctuary was looked up.");
            Assert.That(owner!.ProfileId, Is.GreaterThan(0));
            server.CfgMan.SetCVar(WGSromCVars.Enabled, false);
        });
        await pair.CleanReturnAsync();
    }

    /// <summary>The prompt offers 200 characters, so the box in the real client has to take them.</summary>
    [TestCase(100)]
    [TestCase(200)]
    public async Task ThoughtPromptTakesWhatItOffers(int length)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var client = pair.Client;
        var map = await MentorObserveTest.BreathableMap(pair);
        var (_, listener) = await MentorObserveTest.Embodied(pair, "Listener", map, "RMCMobSkrell");
        await server.WaitAssertion(() =>
        {
            server.CfgMan.SetCVar(WGSromCVars.Enabled, true);
            var body = server.EntMan.Spawn("RMCMobSkrell", new MapCoordinates(1, 0, map));
            var minds = server.System<SharedMindSystem>();
            var mind = minds.CreateMind(pair.Player!.UserId, "Thinker");
            minds.TransferTo(mind.Owner, body, mind: mind.Comp);
            server.System<SharedVerbSystem>().GetLocalVerbs(listener, body, typeof(Verb))
                .Single(v => v.Text == Loc.GetString("wg-srom-think")).Act!();
        });
        await pair.RunTicksSync(15);
        var held = 0;
        await client.WaitAssertion(() =>
        {
            var root = client.ResolveDependency<IUserInterfaceManager>().WindowRoot;
            var window = root.Children.OfType<DialogWindow>().Single();
            var line = Find(window)!;
            line.Text = new string('a', length);
            held = line.Text.Length;
            window.Close();
        });
        await server.WaitPost(() => server.CfgMan.SetCVar(WGSromCVars.Enabled, false));
        Assert.That(held, Is.EqualTo(length));
        await MentorHelpTicketTest.RestoreLoginLocal(pair);
        await pair.CleanReturnAsync();
    }

    private static LineEdit? Find(Control control) =>
        control as LineEdit ?? control.Children.Select(Find).FirstOrDefault(found => found != null);
}
