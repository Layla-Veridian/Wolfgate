using Content.Server._WG.Traders;
using Content.Shared._WG.Traders;

namespace Content.Server._WG.AsfArchive;

/// <summary>
/// Lets the Archivist answer with a report the ASF kept.
/// </summary>
public sealed partial class WGAsfArchivistSystem : EntitySystem
{
    [Dependency] private TraderSystem _trader = default!;
    [Dependency] private WGAsfArchiveSystem _archive = default!;

    /// <summary>
    /// Most of a report's text that is told. The rest is read at the records.
    /// </summary>
    public const int MaxExcerpt = 200;

    /// <inheritdoc/>
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WGAsfArchivistComponent, TraderActionEvent>(OnAction);
    }

    private void OnAction(Entity<WGAsfArchivistComponent> ent, ref TraderActionEvent args)
    {
        if (args.Action != TraderAction.RecallReport || !TryComp<TraderComponent>(ent, out var trader))
            return;

        args.Handled = true;

        // The conversation window shows its line as plain text, so nothing a player wrote is read as markup.
        _trader.SayAndShow((ent.Owner, trader), _archive.Pick() is { } report
            ? Loc.GetString("wg-asf-archivist-report",
                ("author", report.Author),
                ("round", report.Round),
                ("title", report.Title),
                ("text", WGAsfArchiveSystem.Excerpt(report.Text, MaxExcerpt)))
            : Loc.GetString("wg-asf-archivist-report-none"));
    }
}
