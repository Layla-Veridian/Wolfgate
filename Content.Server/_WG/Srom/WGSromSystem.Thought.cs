using System.Linq;
using System.Numerics;
using Content.Server.Administration;
using Content.Server.Administration.Logs;
using Content.Server.Chat.Managers;
using Content.Shared.Chat;
using Content.Shared.Database;
using Content.Shared.IdentityManagement;
using Content.Shared.Players.RateLimiting;
using Content.Shared.Verbs;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server._WG.Srom;

public sealed partial class WGSromSystem
{
    [Dependency] private QuickDialogSystem _dialog = default!;
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private IAdminLogManager _log = default!;

    private const int ThoughtLength = 200;

    /// <summary>Waking Skrell can address one another within five unobstructed tiles.</summary>
    public bool CanReachMind(EntityUid from, EntityUid to)
    {
        if (from == to || !Ready(from) || !Ready(to) || !IsSpecies(from, "Skrell") || !IsSpecies(to, "Skrell"))
            return false;

        // InRange excludes the boundary, while physical interaction can gain reach from hitboxes.
        const float range = 5f;
        var a = _xform.GetMapCoordinates(from);
        var b = _xform.GetMapCoordinates(to);
        return a.MapId == b.MapId && Vector2.DistanceSquared(a.Position, b.Position) <= range * range &&
            _interaction.InRangeUnobstructed(from, to, range);
    }

    private void ThoughtVerb(GetVerbsEvent<Verb> args)
    {
        var from = args.User;
        var to = args.Target;
        if (!CanReachMind(from, to))
            return;
        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString("wg-srom-think"),
            Act = () => Compose(from, to),
        });
    }

    /// <summary>A prompt can outlive a player, a mind transfer, or the short reach of a thought.</summary>
    private void Compose(EntityUid from, EntityUid to)
    {
        if (!CanReachMind(from, to) || !_minds.TryGetMind(from, out var sender, out _) ||
            !_minds.TryGetMind(to, out var listener, out _))
            return;
        var session = Comp<ActorComponent>(from).PlayerSession;
        var other = Comp<ActorComponent>(to).PlayerSession;
        _dialog.OpenDialog(session, Loc.GetString("wg-srom-think"),
            Loc.GetString("wg-srom-thought-prompt", ("name", Identity.Name(to, EntityManager, from)), ("limit", ThoughtLength)),
            (LongString text) => // A plain string prompt stops at 100 characters.
            {
                if (session.AttachedEntity != from)
                    return;
                if (other.AttachedEntity != to || !SendThought(from, to, sender, listener, text.String))
                    _popup.PopupEntity(Loc.GetString("wg-srom-thought-faded"), from, from);
            });
    }

    /// <summary>Check both identities and range again at delivery. Only the two participants receive the line.</summary>
    public bool SendThought(EntityUid from, EntityUid to, EntityUid sender, EntityUid listener, string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > ThoughtLength || text.Any(char.IsControl) ||
            !CanReachMind(from, to) || !_minds.TryGetMind(from, out var a, out _) || a != sender ||
            !_minds.TryGetMind(to, out var b, out _) || b != listener)
            return false;

        var source = Comp<ActorComponent>(from).PlayerSession;
        var target = Comp<ActorComponent>(to).PlayerSession;
        if (_chat.HandleRateLimit(source) != RateLimitStatus.Allowed)
            return false;

        var words = text.Trim();
        void Deliver(ICommonSession session, string key, string name)
        {
            var line = Loc.GetString(key, ("name", name), ("text", words));
            _chat.ChatMessageToOne(ChatChannel.Emotes, line, FormattedMessage.EscapeText(line),
                EntityUid.Invalid, false, session.Channel, Color.FromHex("#94E5E0"),
                recordReplay: false, author: source.UserId);
        }
        Deliver(source, "wg-srom-thought-sent", Identity.Name(to, EntityManager, from));
        Deliver(target, "wg-srom-thought-received", Identity.Name(from, EntityManager, to));
        _log.Add(LogType.Chat, LogImpact.Low, $"{ToPrettyString(from):player} sent a thought to {ToPrettyString(to):player}: {words}");
        return true;
    }
}
