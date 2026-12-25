using System.Numerics;
using Content.Server._WG.AdsIncursion.Components;
using Content.Server._WG.Encounters.Components;
using Content.Server._WG.Lattice;
using Content.Server._WG.Psionics.Hooks;
using Content.Server._WG.Psionics.Undertow;
using Content.Server.GameTicking;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Scout;
using Content.Shared._WG.Psionics.Undertow;
using Content.Shared.GameTicking;
using Robust.Server.GameStates;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._WG.Psionics.Scout;

/// <summary>
/// The fleet's scout: at most one on each sector map, on the Undertow's layer. It wanders round the Lattice's centre,
/// keeps clear of the ADS, strengthens the field near it and presses on psions who come close. It goes by underneath a
/// shrine now and then. A storyteller can hold it.
/// </summary>
public sealed partial class WGPsionicScoutSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private GameTicker _ticker = default!;
    [Dependency] private SharedMapSystem _maps = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private WGLatticeSystem _lattice = default!;
    [Dependency] private WGPsionicBodyHooks _body = default!;
    [Dependency] private WGPsionicChatHooks _chat = default!;
    [Dependency] private WGPsionicUndertowSystem _undertow = default!;

    public static readonly EntProtoId Proto = "WGPsionicScout";

    private const float DecideSeconds = 1f;
    private const float ArriveDistance = 24f;
    private const int PickAttempts = 40;

    private float _speed;
    private float _turn;
    private float _fieldRange;
    private float _fieldBonus;
    private float _accumulator;

    private readonly HashSet<MapId> _autoDone = new();
    private readonly List<MapCoordinates> _centres = new();
    private readonly List<Vector2> _threats = new();
    private readonly HashSet<Entity<WGPsionComponent>> _psions = new();
    private readonly HashSet<EntityUid> _within = new();

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WGPsionicScoutComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<WGPsionicFieldEvent>(OnField);
        SubscribeLocalEvent<WGPsionicLookingComponent, ExpandPvsEvent>(OnExpandPvs);
        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnCleanup);

        Subs.CVar(_cfg, WGPsionicScoutCVars.Speed, value => _speed = value, true);
        Subs.CVar(_cfg, WGPsionicScoutCVars.Turn, value => _turn = value, true);
        Subs.CVar(_cfg, WGPsionicsCVars.FieldScoutRange, value => _fieldRange = value, true);
        Subs.CVar(_cfg, WGPsionicsCVars.FieldScoutBonus, value => _fieldBonus = value, true);
    }

    private void OnMapInit(Entity<WGPsionicScoutComponent> ent, ref MapInitEvent args)
    {
        ent.Comp.Heading = _random.NextAngle();
        _undertow.SetInUndertow(ent, true);
    }

    private void OnCleanup(RoundRestartCleanupEvent args)
    {
        _autoDone.Clear();
    }

    private void OnField(ref WGPsionicFieldEvent args)
    {
        if (Near(args.Sector, out var nearness))
            args.Strength += _fieldBonus * nearness;
    }

    #region Storytellers

    /// <summary>The scout on a map, if there is one.</summary>
    public EntityUid? Scout(MapId map)
    {
        if (map == MapId.Nullspace)
            return null;

        var query = EntityQueryEnumerator<WGPsionicScoutComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.MapID == map && !TerminatingOrDeleted(uid))
                return uid;
        }

        return null;
    }

    /// <summary>Makes the scout at a place, or moves the one already on that map there.</summary>
    public EntityUid Summon(MapCoordinates at)
    {
        var uid = Scout(at.MapId) ?? Spawn(Proto, at);
        var scout = Comp<WGPsionicScoutComponent>(uid);
        Place((uid, scout), at);
        scout.Passing = false;
        if (!scout.Held)
            scout.Target = null;

        return uid;
    }

    /// <summary>Removes the scout from a map.</summary>
    public void Dismiss(MapId map)
    {
        if (Scout(map) is { } uid)
            Del(uid);
    }

    /// <summary>Sends the scout to a point, where it stays until released.</summary>
    public void SendTo(MapId map, Vector2 position)
    {
        if (Scout(map) is not { } uid || !TryComp<WGPsionicScoutComponent>(uid, out var scout))
            return;

        scout.Held = true;
        scout.Passing = false;
        scout.Target = position;
    }

    /// <summary>Lets the scout wander again.</summary>
    public void Release(MapId map)
    {
        if (Scout(map) is not { } uid || !TryComp<WGPsionicScoutComponent>(uid, out var scout))
            return;

        scout.Held = false;
        scout.Passing = false;
        scout.Target = null;
    }

    /// <summary>Whether a place is within the scout's reach: nearness is 1 beside it and 0 at the field's scout range.</summary>
    public bool Near(MapCoordinates at, out float nearness)
    {
        nearness = 0f;
        if (_fieldRange <= 0f || Scout(at.MapId) is not { } uid)
            return false;

        var distance = (_transform.GetWorldPosition(uid) - at.Position).Length();
        nearness = Math.Clamp(1f - distance / _fieldRange, 0f, 1f);
        return nearness > 0f;
    }

    #endregion

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var any = false;
        var query = EntityQueryEnumerator<WGPsionicScoutComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var scout, out var xform))
        {
            any = true;
            Drift(uid, scout, xform, frameTime);
        }

        _accumulator += frameTime;
        if (_accumulator < DecideSeconds)
            return;

        _accumulator = 0f;
        AutoSummon();
        if (!any)
            return;

        query = EntityQueryEnumerator<WGPsionicScoutComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var scout, out var xform))
        {
            if (xform.MapID == MapId.Nullspace)
                continue;

            Decide(scout, xform);
            Press(uid, scout, xform);
        }
    }

    /// <summary>Turns slowly towards its target and drifts on, slower the further it has to turn.</summary>
    private void Drift(EntityUid uid, WGPsionicScoutComponent scout, TransformComponent xform, float frameTime)
    {
        if (scout.Target is not { } target || xform.MapUid is not { } mapUid)
            return;

        var position = _transform.GetWorldPosition(xform);
        var to = target - position;
        var distance = to.Length();
        if (distance < ArriveDistance)
        {
            scout.Passing = false;
            if (!scout.Held)
                scout.Target = null;

            return;
        }

        var want = new Angle(to);
        var turn = MathHelper.DegreesToRadians(_turn) * frameTime;
        var left = Angle.ShortestDistance(scout.Heading, want).Theta;
        scout.Heading = new Angle(scout.Heading.Theta + Math.Clamp(left, -turn, turn));
        var remaining = Angle.ShortestDistance(scout.Heading, want).Theta;
        var step = Math.Min(distance, _speed * frameTime * (float) Math.Max(0, Math.Cos(remaining)));

        _transform.SetCoordinates((uid, xform, MetaData(uid)),
            new EntityCoordinates(mapUid, position + scout.Heading.ToVec() * step),
            Facing(scout.Heading));
    }

    /// <summary>The rotation for a heading. The sprite faces south at none.</summary>
    private static Angle Facing(Angle heading) => heading + Angle.FromDegrees(90);

    /// <summary>Picks where to go next, and turns away from any ADS that comes too close.</summary>
    private void Decide(WGPsionicScoutComponent scout, TransformComponent xform)
    {
        if (scout.Held || scout.Passing)
            return;

        var position = _transform.GetWorldPosition(xform);
        _threats.Clear();
        GatherThreats(xform.MapID, _threats);
        var clear = _cfg.GetCVar(WGPsionicScoutCVars.KeepClear);

        if (Nearest(position, _threats, out var threat) < clear)
        {
            if (TryPick(position, _threats, threat, out var away))
            {
                scout.Target = away;
                return;
            }

            var outward = position - threat;
            var direction = outward.LengthSquared() > 0.01f ? Vector2.Normalize(outward) : _random.NextAngle().ToVec();
            scout.Target = threat + direction * (clear + ArriveDistance * 2f);
            return;
        }

        if (scout.Target is { } target && Nearest(target, _threats, out _) >= clear)
            return;

        scout.Target = TryPick(position, _threats, null, out var next) ? next : null;
    }

    /// <summary>A psion who comes close feels it, once each time they come.</summary>
    private void Press(EntityUid uid, WGPsionicScoutComponent scout, TransformComponent xform)
    {
        var range = _cfg.GetCVar(WGPsionicScoutCVars.PressureRange);
        var coords = _transform.GetMapCoordinates(uid, xform);
        _psions.Clear();
        _within.Clear();
        _lookup.GetEntitiesInRange(coords, range * 1.5f, _psions);
        foreach (var psion in _psions)
        {
            _within.Add(psion.Owner);
            if ((_transform.GetWorldPosition(psion.Owner) - coords.Position).Length() > range
                || _body.IsDead(psion.Owner)
                || !scout.Pressed.Add(psion.Owner))
                continue;

            _chat.Private(psion.Owner, Loc.GetString("wg-psionics-scout-pressure"));
        }

        scout.Pressed.IntersectWith(_within);
    }

    /// <summary>Makes a scout in each sector with a Lattice, once a round, a while after it starts.</summary>
    private void AutoSummon()
    {
        if (!_cfg.GetCVar(WGPsionicScoutCVars.Auto)
            || _ticker.RunLevel != GameRunLevel.InRound
            || _ticker.RoundDuration() < TimeSpan.FromSeconds(_cfg.GetCVar(WGPsionicScoutCVars.AutoDelay)))
            return;

        _centres.Clear();
        _lattice.GetCentres(_centres);
        foreach (var centre in _centres)
        {
            if (!_autoDone.Add(centre.MapId) || Scout(centre.MapId) != null)
                continue;

            if (!TryPickPoint(centre.MapId, centre.Position, out var at))
                at = centre.Position + _random.NextAngle().ToVec() * _cfg.GetCVar(WGPsionicScoutCVars.MaxDistance);

            Summon(new MapCoordinates(at, centre.MapId));
        }
    }

    /// <summary>A point to wander to on a map, between the cvar distances from its centre and clear of every ADS ship and structure.</summary>
    public bool TryPickPoint(MapId map, Vector2 from, out Vector2 point)
    {
        _threats.Clear();
        GatherThreats(map, _threats);
        return TryPick(from, _threats, null, out point);
    }

    private bool TryPick(Vector2 from, List<Vector2> threats, Vector2? awayFrom, out Vector2 point)
    {
        var min = Math.Max(0f, _cfg.GetCVar(WGPsionicScoutCVars.MinDistance));
        var max = Math.Max(min, _cfg.GetCVar(WGPsionicScoutCVars.MaxDistance));
        var clear = _cfg.GetCVar(WGPsionicScoutCVars.KeepClear);
        for (var attempt = 0; attempt < PickAttempts; attempt++)
        {
            // The Lattice's centre is the sector map's origin.
            var candidate = _random.NextAngle().ToVec() * _random.NextFloat(min, max);
            if (awayFrom is { } away && Vector2.Dot(candidate - from, from - away) <= 0f)
                continue;

            if (Nearest(candidate, threats, out _) >= clear)
            {
                point = candidate;
                return true;
            }
        }

        point = from;
        return false;
    }

    private static float Nearest(Vector2 position, List<Vector2> threats, out Vector2 nearest)
    {
        nearest = position;
        var best = float.MaxValue;
        foreach (var threat in threats)
        {
            var distance = (threat - position).Length();
            if (distance >= best)
                continue;

            best = distance;
            nearest = threat;
        }

        return best;
    }

    /// <summary>Where every ADS ship and structure on a map is.</summary>
    public void GatherThreats(MapId map, List<Vector2> into)
    {
        Gather<WGAdsNodeComponent>(map, into);
        Gather<WGAdsSentinelComponent>(map, into);
        Gather<WGAdsSweepComponent>(map, into);
        Gather<WGAdsPicketComponent>(map, into);
        Gather<WGAdsInterdictorComponent>(map, into);
        Gather<WGAdsDeploymentComponent>(map, into);
        Gather<WGAdsDreadnoughtComponent>(map, into);
    }

    private void Gather<T>(MapId map, List<Vector2> into) where T : IComponent
    {
        var query = EntityQueryEnumerator<T, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.MapID == map)
                into.Add(_transform.GetWorldPosition(xform));

            if (!TryComp<WGEncounterComponent>(uid, out var encounter))
                continue;

            foreach (var ship in encounter.Ships.Values)
            {
                if (TryComp(ship.Grid, out TransformComponent? shipXform) && shipXform.MapID == map && !TerminatingOrDeleted(ship.Grid))
                    into.Add(_transform.GetWorldPosition(shipXform));
            }
        }
    }

    /// <summary>Puts the scout at a point on a map's own space, never on a grid, facing the way it is heading.</summary>
    private void Place(Entity<WGPsionicScoutComponent> ent, MapCoordinates at)
    {
        var mapUid = _maps.GetMapOrInvalid(at.MapId);
        if (!mapUid.IsValid())
            return;

        _transform.SetCoordinates((ent.Owner, Transform(ent), MetaData(ent)), new EntityCoordinates(mapUid, at.Position), Facing(ent.Comp.Heading));
    }
}
