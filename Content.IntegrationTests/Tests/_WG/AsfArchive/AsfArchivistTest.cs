#nullable enable
using System.Collections.Generic;
using System.Linq;
using Content.Client._WG.LoreBook;
using Content.Server._WG.AsfArchive;
using Content.Shared._WG.Traders;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._WG.AsfArchive;

/// <summary>The Archivist's conversation: every line exists, and every page it opens is in the lore book.</summary>
[TestFixture]
[TestOf(typeof(WGAsfArchivistSystem))]
public sealed class AsfArchivistTest
{
    [Test]
    public async Task EveryLineAndPageExists()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var client = pair.Client;
        await client.WaitIdleAsync();
        var pages = new List<string>();

        await server.WaitAssertion(() =>
        {
            var loc = server.ResolveDependency<ILocalizationManager>();
            var dialogue = server.ProtoMan.Index<TraderDialoguePrototype>("WGAsfArchivistDialogue");
            var options = All(dialogue.Options).ToList();
            var ids = options.Select(o => o.Id).ToHashSet();

            Assert.Multiple(() =>
            {
                foreach (var line in options.SelectMany(o => new[] { o.Prompt, o.Response })
                             .Append(dialogue.Greeting).Append(dialogue.ReturnGreeting!.Value).Append(dialogue.Farewell))
                    Assert.That(loc.HasString(line), $"{line} has no text.");

                foreach (var option in options)
                    Assert.That(option.AfterHeard, Is.SubsetOf(ids), $"{option.Prompt} waits for something nobody can hear.");
            });

            pages.AddRange(options.Where(o => o.Action == TraderAction.OpenLore).Select(o => o.Argument!));
        });

        await client.WaitAssertion(() =>
        {
            Assert.That(pages, Is.Not.Empty);
            var lore = client.System<WGLoreBookSystem>();
            foreach (var page in pages)
                Assert.That(lore.IsLore(page), $"{page} isn't in the lore book.");
        });

        await pair.CleanReturnAsync();
    }

    private static IEnumerable<TraderDialogueOption> All(List<TraderDialogueOption> options)
    {
        return options.SelectMany(o => All(o.Options).Prepend(o));
    }
}
