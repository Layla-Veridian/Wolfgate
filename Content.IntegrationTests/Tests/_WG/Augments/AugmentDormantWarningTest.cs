using System.Collections.Generic;
using System.Linq;
using Content.Client._WG.Augments.UI;
using Content.Client._WG.Traits.UI;
using Content.Shared._WG.Augments;
using Content.Shared.Preferences;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WG.Augments;

/// <summary>
/// The character creator warns whoever picks augments and a trait that leaves them dormant, whichever came second. It refuses
/// neither.
/// </summary>
[TestFixture]
[TestOf(typeof(WGAugmentRules))]
public sealed class AugmentDormantWarningTest
{
    private const string Cause = "WGStillMind";
    private const string Arms = "PrybarProsthetics";
    private const string Jack = "WGNeuralJack";

    [Test]
    public async Task WhoeverPicksBothIsWarned()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var client = pair.Client;
        var proto = client.ResolveDependency<IPrototypeManager>();

        await client.WaitAssertion(() =>
        {
            var nobody = HumanoidCharacterProfile.DefaultWithSpecies("Human");
            var plain = nobody.WithAugments(new Dictionary<WGAugmentPlace, WGAugmentChoice> { [WGAugmentSlot.LeftArm] = new("WGAugmentCyberLeftArm", null) });
            var leg = nobody.WithAugments(new Dictionary<WGAugmentPlace, WGAugmentChoice> { [WGAugmentSlot.LeftLeg] = new("WGAugmentSpeedLeftLeg", null) });
            var implant = nobody.WithAugmentImplants(new HashSet<WGAugmentPick> { "WGAugmentDermalArmor" });
            var arms = nobody.WithTraitPreference(Arms, proto);
            var jack = nobody.WithTraitPreference(Jack, proto);
            Assert.Multiple(() =>
            {
                foreach (var (what, profile, warned) in new[]
                         {
                             ("nothing", nobody, false), ("a plain prosthetic arm", plain, false), ("a leg that was paid for", leg, true),
                             ("an implant", implant, true), ("a trait's arms", arms, true), ("a neural jack", jack, true),
                         })
                {
                    Assert.That(Bill(profile), Is.False, $"{what}: the bill warns somebody without the trait.");
                    var both = profile.WithTraitPreference(Cause, proto);
                    Assert.That(both.TraitPreferences, Does.Contain(new ProtoId<Content.Shared.Traits.TraitPrototype>(Cause)), $"{what}: the trait is refused.");
                    Assert.That(Bill(both), Is.EqualTo(warned), $"{what}: the bill.");
                    Assert.That(Notes(both, Cause).Contains(Loc.GetString("wg-augments-dormant-picked")), Is.EqualTo(warned), $"{what}: under the trait.");
                }

                var line = Loc.GetString("wg-augments-dormant-trait", ("trait", Loc.GetString(proto.Index<Content.Shared.Traits.TraitPrototype>(Cause).Name)));
                foreach (var (id, profile) in new[] { (Arms, arms), (Jack, jack) })
                {
                    Assert.That(Notes(profile, id), Does.Not.Contain(line));
                    Assert.That(Notes(profile.WithTraitPreference(Cause, proto), id), Does.Contain(line), $"{id} doesn't say it goes dormant.");
                }
            });
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>An augment picked after the trait shows under it as soon as the player looks at their traits again.</summary>
    [Test]
    public async Task TheTraitsTabCatchesUp()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var client = pair.Client;
        var proto = client.ResolveDependency<IPrototypeManager>();
        var ui = client.ResolveDependency<IUserInterfaceManager>();

        await client.WaitAssertion(() =>
        {
            var profile = HumanoidCharacterProfile.DefaultWithSpecies("Human").WithTraitPreference(Cause, proto);
            // ReSharper disable once AccessToModifiedClosure
            var tab = new TraitsTab { ProfileSource = () => profile };
            ui.StateRoot.AddChild(tab);
            tab.SetProfile(profile);
            var line = Loc.GetString("wg-augments-dormant-picked");
            Assert.That(Entry(tab, Cause).NotesText, Does.Not.Contain(line));

            tab.Visible = false;
            profile = profile.WithAugments(new Dictionary<WGAugmentPlace, WGAugmentChoice> { [WGAugmentSlot.LeftLeg] = new("WGAugmentSpeedLeftLeg", null) });
            tab.Visible = true;
            Assert.That(Entry(tab, Cause).NotesText, Does.Contain(line));
            tab.Orphan();
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>What the Traits tab writes under a trait, which can always be ticked and unticked.</summary>
    private static string Notes(HumanoidCharacterProfile profile, string trait)
    {
        var tab = new TraitsTab { ProfileSource = () => profile };
        tab.SetProfile(profile);
        var entry = Entry(tab, trait);
        Assert.That(entry.FindControl<CheckBox>("TraitCheckbox").Disabled, Is.False, $"{trait} is refused.");
        return entry.NotesText;
    }

    private static TraitEntry Entry(TraitsTab tab, string trait)
    {
        return Descend(tab).OfType<TraitEntry>().Single(entry => entry.Trait.ID == trait);
    }

    /// <summary>Whether the Augments tab warns beside what confirming costs.</summary>
    private static bool Bill(HumanoidCharacterProfile profile)
    {
        var editor = new WGAugmentEditor();
        editor.SetProfile(profile);
        var line = Loc.GetString("wg-augments-dormant-bill", ("trait", Loc.GetString("wg-trait-still-mind-name")));
        return Descend(editor).OfType<RichTextLabel>().Any(label => label.Visible && label.GetMessage()?.Contains(line) == true);
    }

    private static IEnumerable<Control> Descend(Control control)
    {
        return control.Children.SelectMany(child => new[] { child }.Concat(Descend(child)));
    }
}
