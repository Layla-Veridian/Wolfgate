#nullable enable
using System.Collections.Generic;
using Content.Client.Guidebook.Components;
using Content.Shared._WG.Traders;
using Content.Shared.Guidebook;
using Content.Shared.Humanoid;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WG.MoyoLore;

/// <summary>
/// The Keeper is a Moyo trader whose lore buttons open lore book pages, and the archive pieces open the Moyo chapter.
/// </summary>
[TestFixture]
public sealed class MoyoKeeperTest
{
    private static readonly EntProtoId Keeper = "WGMoyoLoreKeeper";
    private static readonly ProtoId<TraderDialoguePrototype> Dialogue = "WGMoyoLoreTaliaDialogue";
    private static readonly string[] Archive = { "WGMoyoArchiveShelf", "WGMoyoArchiveLectern", "WGMoyoArchiveTerminal" };

    [Test]
    public async Task KeeperAndArchiveWiring()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var protoMan = server.ResolveDependency<IPrototypeManager>();

        var keeper = EntityUid.Invalid;
        await server.WaitPost(() =>
        {
            keeper = entMan.SpawnEntity(Keeper, new EntityCoordinates(map.Grid.Owner, 0.5f, 0.5f));
        });

        await pair.RunTicksSync(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.GetComponent<HumanoidAppearanceComponent>(keeper).Species.Id, Is.EqualTo("WGMoyo"));
            Assert.That(entMan.GetComponent<TraderComponent>(keeper).Dialogue, Is.EqualTo(Dialogue));
            Assert.That(entMan.HasComponent<TraderShopComponent>(keeper), Is.True);

            // Every lore button opens a page that belongs to the lore book.
            var pending = new Stack<TraderDialogueOption>(protoMan.Index(Dialogue).Options);
            var loreButtons = 0;
            while (pending.TryPop(out var option))
            {
                foreach (var child in option.Options)
                    pending.Push(child);

                if (option.Action != TraderAction.OpenLore)
                    continue;

                loreButtons++;
                Assert.That(protoMan.TryIndex<GuideEntryPrototype>(option.Argument!, out var entry), Is.True,
                    $"{option.Argument} is not a guide entry.");
                Assert.That(IsLore(protoMan, entry!.ID), Is.True, $"{option.Argument} is not a lore book page.");
            }

            Assert.That(loreButtons, Is.GreaterThan(0));
        });

        // GuideHelp is client-only: the archive pieces open the Moyo chapter when used.
        var client = pair.Client;
        var clientProto = client.ResolveDependency<IPrototypeManager>();
        var factory = client.ResolveDependency<IComponentFactory>();
        await client.WaitAssertion(() =>
        {
            foreach (var id in Archive)
            {
                Assert.That(clientProto.Index<EntityPrototype>(id).TryGetComponent<GuideHelpComponent>(out var help, factory),
                    Is.True, $"{id} has no GuideHelp.");
                Assert.That(help!.OpenOnActivation, Is.True, $"{id} should open its page when used.");
                Assert.That(help.Guides, Does.Contain(new ProtoId<GuideEntryPrototype>("WGLoreMoyo")));
            }
        });

        await pair.CleanReturnAsync();
    }

    /// <summary>A guide entry is lore when it or any chapter above it is marked lore.</summary>
    private static bool IsLore(IPrototypeManager protoMan, string id)
    {
        foreach (var entry in protoMan.EnumeratePrototypes<GuideEntryPrototype>())
        {
            if (entry.ID == id && entry.Lore)
                return true;

            if (entry.Children.Contains(id) && IsLore(protoMan, entry.ID))
                return true;
        }

        return false;
    }
}
