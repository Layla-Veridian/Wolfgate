using System.Linq;
using System.Numerics;
using Content.Server._Mono.Cleanup;
using Content.Server._WG.Lattice;
using Content.Server._WG.Psionics.Hooks;
using Content.Server._WG.Psionics.Undertow;
using Content.Server.Administration.Logs;
using Content.Server.EUI;
using Content.Server.GameTicking;
using Content.Server.Shuttles.Systems;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Null;
using Content.Shared._WG.Psionics.Progression;
using Content.Shared.Database;
using Content.Shared.Examine;
using Content.Shared.GameTicking;
using Content.Shared.Gravity;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Content.Shared.Shuttles.Components;
using Robust.Server.GameObjects;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._WG.Psionics.Progression;

/// <summary>
/// The shrines: small platforms adrift in every sector with a Lattice. A psion with a trial waiting feels one pulling
/// while they are still, stands its trial there, and comes away a rank deeper. Ranks 1 and 3 bring the choice of a
/// discipline, made at a shrine too.
/// </summary>
public sealed partial class WGPsionicShrineSystem : EntitySystem
{
    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private EuiManager _eui = default!;
    [Dependency] private GameTicker _ticker = default!;
    [Dependency] private MetaDataSystem _meta = default!;
    [Dependency] private SharedMapSystem _maps = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private ShuttleSystem _shuttle = default!;
    [Dependency] private TransformSystem _transform = default!;
    [Dependency] private WGLatticeSystem _lattice = default!;
    [Dependency] private WGPsionicChatHooks _chat = default!;
    [Dependency] private WGPsionicDeepSystem _deep = default!;
    [Dependency] private WGPsionicsSystem _psionics = default!;

    public static readonly EntProtoId RelicShrine = "WGPsionicShrineRelic";
    public static readonly EntProtoId PhantomShrine = "WGPsionicShrinePhantom";

    /// <summary>How far from a shrine its trial can be stood.</summary>
    public const float Reach = 2.5f;

    /// <summary>The rank from which the relic is a wider honeycomb.</summary>
    public const int WideRelicRank = 3;

    private const int PlatformRadius = 3;

    /// <summary>How much empty space a shrine wants round it.</summary>
    private const float Clearance = 96f;

    private const int PlaceAttempts = 12;
    private const float SeedInterval = 15f;
    private const float PullInterval = 4f;
    private const float RankTellRadius = 12f;
    private const float RankTellSeconds = 1.2f;
    private const float RankLineSeconds = 5f;

    private readonly HashSet<MapId> _seeded = new();
    private readonly Dictionary<EntityUid, BaseEui> _open = new();
    private readonly List<MapCoordinates> _centres = new();
    private readonly List<MapCoordinates> _shrines = new();
    private List<Entity<MapGridComponent>> _grids = new();
    private float _seedTimer;
    private float _pullTimer;

    /// <summary>What a psion has to find at a shrine.</summary>
    public enum Calling : byte
    {
        Nothing,
        Trial,
        Primary,
        Secondary,
    }

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<WGPsionicShrineComponent, ActivateInWorldEvent>(OnActivate);
        SubscribeLocalEvent<WGPsionicShrineComponent, ExaminedEvent>(OnExamined);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnCleanup);
        SubscribeLocalEvent<WGPsionRemovedEvent>(OnPsionRemoved);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _seedTimer += frameTime;
        if (_seedTimer >= SeedInterval)
        {
            _seedTimer = 0f;
            SeedSectors();
        }

        _pullTimer += frameTime;
        if (_pullTimer >= PullInterval)
        {
            _pullTimer = 0f;
            UpdatePulls();
        }
    }

    private void OnCleanup(RoundRestartCleanupEvent args)
    {
        _seeded.Clear();
        _open.Clear();
    }

    private void OnPsionRemoved(ref WGPsionRemovedEvent args)
    {
        CloseOpen(args.Psion);
    }

    /// <summary>What a psion would find at a shrine now. A choice that is owed comes before the next trial.</summary>
    public Calling CallingOf(WGPsionComponent psion)
    {
        if (psion.Rank >= WGPsionicRanks.PrimaryRank && psion.Primary == null)
            return Calling.Primary;

        if (psion.Rank >= WGPsionicRanks.SecondaryRank && psion.Secondary == null)
            return Calling.Secondary;

        return psion.TrialReady && psion.Rank < WGPsionicRanks.Max ? Calling.Trial : Calling.Nothing;
    }

    #region Shrines in the world

    /// <summary>Sets shrines adrift in each sector with a Lattice, once a round.</summary>
    private void SeedSectors()
    {
        var count = _cfg.GetCVar(WGPsionicsCVars.ShrineCount);
        if (count <= 0 || _ticker.RunLevel != GameRunLevel.InRound)
            return;

        _centres.Clear();
        _lattice.GetCentres(_centres);
        foreach (var centre in _centres)
        {
            if (_seeded.Add(centre.MapId))
                Seed(centre, count);
        }
    }

    /// <summary>Sets a number of shrines adrift round a point, each clear of everything else. Returns how many found room.</summary>
    public int Seed(MapCoordinates centre, int count)
    {
        var min = Math.Max(0f, _cfg.GetCVar(WGPsionicsCVars.ShrineMinDistance));
        var max = Math.Max(min, _cfg.GetCVar(WGPsionicsCVars.ShrineMaxDistance));
        var first = _random.Next(2);
        var placed = 0;
        for (var i = 0; i < count; i++)
        {
            for (var attempt = 0; attempt < PlaceAttempts; attempt++)
            {
                var position = centre.Position + _random.NextAngle().ToVec() * _random.NextFloat(min, max);
                _grids.Clear();
                _maps.FindGridsIntersecting(centre.MapId, Box2.CenteredAround(position, new Vector2(Clearance)), ref _grids, true, false);
                if (_grids.Count != 0)
                    continue;

                // One of each first, so both kinds of trial are out there whenever there are two shrines.
                SpawnShrine(new MapCoordinates(position, centre.MapId), (first + i) % 2 == 0 ? WGPsionicTrial.Relic : WGPsionicTrial.Phantom);
                placed++;
                break;
            }
        }

        return placed;
    }

    /// <summary>A shrine on a small platform of its own, which holds whoever stands on it down.</summary>
    public EntityUid SpawnShrine(MapCoordinates at, WGPsionicTrial trial)
    {
        var grid = _maps.CreateGridEntity(at.MapId);
        // A shrine stands on a piece of the Deep's own floor.
        var tiles = new List<(Vector2i, Tile)>();
        for (var x = -PlatformRadius; x <= PlatformRadius; x++)
        {
            for (var y = -PlatformRadius; y <= PlatformRadius; y++)
            {
                if (x * x + y * y <= PlatformRadius * PlatformRadius + 1)
                    tiles.Add((new Vector2i(x, y), _deep.DeepTile(new Vector2i(x, y))));
            }
        }

        _maps.SetTiles(grid.Owner, grid.Comp, tiles);
        _transform.SetWorldPosition(grid.Owner, at.Position);
        _meta.SetEntityName(grid.Owner, Loc.GetString("wg-psionics-shrine-grid"));
        EnsureComp<CleanupImmuneComponent>(grid.Owner);
        var gravity = EnsureComp<GravityComponent>(grid.Owner);
        gravity.Enabled = true;
        gravity.Inherent = true;
        Dirty(grid.Owner, gravity);
        // Found by feel and by eye, not read off a scanner.
        _shuttle.AddIFFFlag(grid.Owner, IFFFlags.HideLabel);

        return SpawnAttachedTo(trial == WGPsionicTrial.Relic ? RelicShrine : PhantomShrine, new EntityCoordinates(grid.Owner, new Vector2(0.5f, 0.5f)));
    }

    /// <summary>Tells every psion with something to find which way the nearest shrine lies.</summary>
    private void UpdatePulls()
    {
        _shrines.Clear();
        var shrines = EntityQueryEnumerator<WGPsionicShrineComponent, TransformComponent>();
        while (shrines.MoveNext(out _, out _, out var xform))
        {
            if (xform.MapID != MapId.Nullspace)
                _shrines.Add(_transform.GetMapCoordinates(xform));
        }

        var psions = EntityQueryEnumerator<WGPsionComponent, TransformComponent>();
        while (psions.MoveNext(out var uid, out var psion, out var xform))
        {
            var pulled = false;
            var at = Vector2.Zero;
            if (CallingOf(psion) != Calling.Nothing)
            {
                var here = _transform.GetMapCoordinates(xform);
                var nearest = float.MaxValue;
                foreach (var shrine in _shrines)
                {
                    if (shrine.MapId != here.MapId)
                        continue;

                    var distance = (shrine.Position - here.Position).LengthSquared();
                    if (distance >= nearest)
                        continue;

                    nearest = distance;
                    at = shrine.Position;
                    pulled = true;
                }
            }

            if (psion.Pulled == pulled && (!pulled || (psion.PullAt - at).LengthSquared() < 1f))
                continue;

            psion.Pulled = pulled;
            psion.PullAt = at;
            Dirty(uid, psion);
        }
    }

    #endregion

    #region At a shrine

    private void OnActivate(Entity<WGPsionicShrineComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        args.Handled = true;
        Approach(ent, args.User);
    }

    private void OnExamined(Entity<WGPsionicShrineComponent> ent, ref ExaminedEvent args)
    {
        if (!TryComp<WGPsionComponent>(args.Examiner, out var psion))
            return;

        args.PushMarkup(Loc.GetString(CallingOf(psion) switch
        {
            Calling.Trial => "wg-psionics-shrine-examine-trial",
            Calling.Primary or Calling.Secondary => "wg-psionics-shrine-examine-choice",
            _ => "wg-psionics-shrine-examine-nothing",
        }));
    }

    /// <summary>Someone lays a hand on a shrine. It answers only a psion with something to find there.</summary>
    public bool Approach(Entity<WGPsionicShrineComponent> shrine, EntityUid user)
    {
        if (!TryComp<WGPsionComponent>(user, out var psion))
        {
            _popup.PopupEntity(Loc.GetString("wg-psionics-shrine-cold"), shrine, user);
            return false;
        }

        if (!TryComp<ActorComponent>(user, out var actor) || _open.ContainsKey(user))
            return false;

        switch (CallingOf(psion))
        {
            case Calling.Nothing:
                _popup.PopupEntity(Loc.GetString("wg-psionics-shrine-nothing"), shrine, user);
                return false;
            case Calling.Primary:
            case Calling.Secondary:
                return OfferChoice((user, psion));
        }

        if (shrine.Comp.TurnedAway.TryGetValue(user, out var until) && until > _timing.CurTime)
        {
            _popup.PopupEntity(Loc.GetString("wg-psionics-shrine-turned-away"), shrine, user);
            return false;
        }

        BaseEui? trial = shrine.Comp.Trial switch
        {
            WGPsionicTrial.Phantom => Phantom(user, shrine),
            _ => Relic(user, shrine, psion),
        };
        if (trial == null)
            return false;

        _open[user] = trial;
        _eui.OpenEui(trial, actor.PlayerSession);
        return true;
    }

    private WGPsionicRelicEui Relic(EntityUid user, EntityUid shrine, WGPsionComponent psion)
    {
        var radius = psion.Rank >= WideRelicRank ? 2 : 1;
        // Enough touches that it can't be undone at a glance, few enough to leave some cells quiet.
        var touches = radius == 1 ? _random.Next(3, 6) : _random.Next(6, 11);
        var humming = WGPsionicRelicPuzzle.Scramble(radius, touches, new System.Random(_random.Next()));
        return new WGPsionicRelicEui(this, user, shrine, radius, humming);
    }

    private WGPsionicPhantomEui? Phantom(EntityUid user, EntityUid shrine)
    {
        var riddles = _proto.EnumeratePrototypes<WGPsionicRiddlePrototype>().Where(r => r.Answers.Count > 1).ToList();
        if (riddles.Count == 0)
            return null;

        _random.Shuffle(riddles);
        var asked = new List<WGPsionicAsked>();
        foreach (var riddle in riddles.Take(Math.Max(1, _cfg.GetCVar(WGPsionicsCVars.ShrineQuestions))))
        {
            var answers = riddle.Answers.Select(a => a.Id).ToList();
            var right = answers[0];
            _random.Shuffle(answers);
            asked.Add(new WGPsionicAsked(riddle.Question.Id, answers, answers.IndexOf(right)));
        }

        return new WGPsionicPhantomEui(this, user, shrine, asked);
    }

    /// <summary>Whether a psion is still close enough to a shrine to go on with its trial.</summary>
    public bool InReach(EntityUid psion, EntityUid shrine)
    {
        return Exists(psion) && Exists(shrine)
            && _transform.InRange(Transform(psion).Coordinates, Transform(shrine).Coordinates, Reach);
    }

    /// <summary>A trial or a choice was closed, by either side.</summary>
    public void TrialClosed(EntityUid psion, BaseEui eui)
    {
        if (_open.TryGetValue(psion, out var open) && open == eui)
            _open.Remove(psion);
    }

    private void CloseOpen(EntityUid psion)
    {
        if (_open.Remove(psion, out var eui) && !eui.IsShutDown)
            eui.Close();
    }

    /// <summary>A phantom was answered wrongly: it will not speak to that psion again for a while.</summary>
    public void Failed(EntityUid psion, EntityUid shrine)
    {
        if (!TryComp<WGPsionicShrineComponent>(shrine, out var comp))
            return;

        comp.TurnedAway[psion] = _timing.CurTime + TimeSpan.FromSeconds(_cfg.GetCVar(WGPsionicsCVars.ShrineCooldown));
        _adminLog.Add(LogType.WGPsionics, LogImpact.Low, $"{ToPrettyString(psion):player} failed a shrine's trial");
    }

    /// <summary>A trial was passed: the psion goes a rank deeper, and is asked to choose if that rank has room.</summary>
    public void Passed(EntityUid uid, EntityUid shrine)
    {
        CloseOpen(uid);
        if (!TryComp<WGPsionComponent>(uid, out var psion) || !psion.TrialReady || psion.Rank >= WGPsionicRanks.Max)
            return;

        RankUp((uid, psion));
        if (CallingOf(psion) is Calling.Primary or Calling.Secondary)
            OfferChoice((uid, psion));
    }

    /// <summary>Takes a psion one rank deeper, with everything that marks it.</summary>
    public void RankUp(Entity<WGPsionComponent> ent)
    {
        var rank = Math.Min(ent.Comp.Rank + 1, WGPsionicRanks.Max);
        _psionics.MakePsion(ent.Owner, rank, ent.Comp.Primary, ent.Comp.Secondary);
        ent.Comp.Experience = 0f;
        Dirty(ent);

        var colour = ent.Comp.Colour;
        _psionics.Tell(_transform.GetMapCoordinates(ent.Owner), RankTellRadius, RankTellSeconds, colour, WGPsionicTellKind.Capstone);
        _psionics.Shimmer(Transform(ent.Owner).Coordinates, colour, 2f, RankTellSeconds);
        _chat.Private(ent, Loc.GetString("wg-psionics-rank-up", ("rank", rank)));
        if (TryComp<ActorComponent>(ent, out var actor))
        {
            RaiseNetworkEvent(
                new WGNullPresenceEvent(WGNullPresence.Hush, Loc.GetString($"wg-psionics-rank-line-{rank}"), RankLineSeconds),
                actor.PlayerSession);
        }

        _adminLog.Add(LogType.WGPsionics, LogImpact.Medium, $"{ToPrettyString(ent):player} passed a shrine's trial and reached rank {rank}");
    }

    /// <summary>Opens the choice of a discipline for a psion whose rank has room for one.</summary>
    public bool OfferChoice(Entity<WGPsionComponent> ent)
    {
        var calling = CallingOf(ent.Comp);
        if (calling is not (Calling.Primary or Calling.Secondary) || !TryComp<ActorComponent>(ent, out var actor))
            return false;

        var disciplines = _proto.EnumeratePrototypes<WGPsionicDisciplinePrototype>()
            .Where(d => d.ID != ent.Comp.Primary?.Id)
            .OrderBy(d => d.Order)
            .Select(d => d.ID)
            .ToList();
        if (disciplines.Count == 0)
            return false;

        CloseOpen(ent);
        var eui = new WGPsionicChoiceEui(this, ent, disciplines, calling == Calling.Secondary);
        _open[ent] = eui;
        _eui.OpenEui(eui, actor.PlayerSession);
        return true;
    }

    /// <summary>A psion has chosen. Refused if that choice is no longer theirs to make.</summary>
    public bool Chosen(EntityUid uid, string discipline, bool secondary)
    {
        if (!TryComp<WGPsionComponent>(uid, out var psion)
            || !_proto.TryIndex<WGPsionicDisciplinePrototype>(discipline, out var chosen)
            || CallingOf(psion) != (secondary ? Calling.Secondary : Calling.Primary)
            || psion.Primary?.Id == discipline)
        {
            return false;
        }

        var id = new ProtoId<WGPsionicDisciplinePrototype>(discipline);
        if (secondary)
            _psionics.SetDisciplines((uid, psion), psion.Primary, id);
        else
            _psionics.SetDisciplines((uid, psion), id, psion.Secondary);

        _psionics.Shimmer(Transform(uid).Coordinates, psion.Colour, 1.4f, 1f);
        _chat.Private(uid, Loc.GetString(secondary ? "wg-psionics-chosen-secondary" : "wg-psionics-chosen-primary",
            ("discipline", Loc.GetString(chosen.Name))));
        _adminLog.Add(LogType.WGPsionics, LogImpact.Medium, $"{ToPrettyString(uid):player} chose the discipline {discipline}");
        return true;
    }

    #endregion
}
