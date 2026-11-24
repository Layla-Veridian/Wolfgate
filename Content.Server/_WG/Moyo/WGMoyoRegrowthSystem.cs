using System.Linq;
using Content.Server.Body.Components;
using Content.Server.Body.Systems;
using Content.Shared._Onyx.Wounds;
using Content.Shared.Body.Components;
using Content.Shared.Body.Part;
using Content.Shared.Body.Prototypes;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.FixedPoint;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Robust.Shared.Containers;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._WG.Moyo;

/// <summary>
/// Grows a Moyo's lost limbs back. The missing slot nearest the trunk grows first, only while the body is full of
/// deep-blue, and the growth uses deep-blue up as it goes; the finished part closes its stump.
/// </summary>
public sealed partial class WGMoyoRegrowthSystem : EntitySystem
{
    [Dependency] private BloodstreamSystem _blood = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedBodySystem _body = default!;
    [Dependency] private SharedContainerSystem _containers = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedSolutionContainerSystem _solutions = default!;
    [Dependency] private WoundSystem _wounds = default!;

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    private TimeSpan _next;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        if (_timing.CurTime < _next)
            return;

        _next = _timing.CurTime + Interval;
        var seconds = (float) Interval.TotalSeconds;

        var query = EntityQueryEnumerator<WGMoyoRegrowthComponent, BodyComponent, BloodstreamComponent>();
        while (query.MoveNext(out var uid, out var regrowth, out var body, out var blood))
        {
            if (_mobState.IsAlive(uid))
                Grow((uid, regrowth), body, blood, seconds);
        }
    }

    /// <summary>Puts this many seconds of growth into the body's first missing limb, if it has the deep-blue for it.</summary>
    public void Grow(Entity<WGMoyoRegrowthComponent> ent, BodyComponent body, BloodstreamComponent blood, float seconds)
    {
        var regrowth = ent.Comp;
        if (FindMissing(ent, body) is not { } missing)
        {
            regrowth.Growing = null;
            regrowth.Progress = 0f;
            return;
        }

        if (regrowth.Growing != missing.Slot)
        {
            regrowth.Growing = missing.Slot;
            regrowth.Progress = 0f;
        }

        if (_blood.GetBloodLevelPercentage(ent, blood) < regrowth.MinBloodLevel ||
            !_solutions.ResolveSolution(ent.Owner, blood.BloodSolutionName, ref blood.BloodSolution))
            return;

        if (regrowth.Progress <= 0f)
            _popup.PopupEntity(Loc.GetString("wg-moyo-regrowth-start"), ent, ent);

        // Used up, not spilled: the deep-blue goes into the new tissue.
        _solutions.SplitSolution(blood.BloodSolution.Value, FixedPoint2.New(regrowth.BloodPerSecond * seconds));
        regrowth.Progress += seconds;
        if (regrowth.Progress < regrowth.Slots[missing.Slot])
            return;

        regrowth.Growing = null;
        regrowth.Progress = 0f;
        Finish(ent, missing.Parent, missing.Slot, missing.Part);
    }

    /// <summary>The first regrowable slot with nothing in it whose parent part is there, the trunk's own first.</summary>
    private (EntityUid Parent, string Slot, EntProtoId Part)? FindMissing(Entity<WGMoyoRegrowthComponent> ent, BodyComponent body)
    {
        if (body.Prototype is not { } id || !_prototypes.TryIndex(id, out BodyPrototype? prototype) ||
            body.RootContainer.ContainedEntity is not { } root)
            return null;

        var frontier = new Queue<(string Slot, EntityUid Part)>();
        var seen = new HashSet<string> { prototype.Root };
        frontier.Enqueue((prototype.Root, root));
        while (frontier.TryDequeue(out var current))
        {
            if (!prototype.Slots.TryGetValue(current.Slot, out var slot))
                continue;

            foreach (var connection in slot.Connections.Order())
            {
                if (!seen.Add(connection) || !prototype.Slots.TryGetValue(connection, out var child))
                    continue;

                if (_containers.TryGetContainer(current.Part, SharedBodySystem.GetPartSlotContainerId(connection), out var container) &&
                    container.ContainedEntities.Count > 0)
                {
                    frontier.Enqueue((connection, container.ContainedEntities[0]));
                    continue;
                }

                if (child.Part is { } part && ent.Comp.Slots.ContainsKey(connection))
                    return (current.Part, connection, part);
            }
        }

        return null;
    }

    private void Finish(EntityUid body, EntityUid parent, string slot, EntProtoId prototype)
    {
        var part = Spawn(prototype, Transform(body).Coordinates);
        if (!TryComp(part, out BodyPartComponent? component) ||
            !_body.TryCreatePartSlotAndAttach(parent, slot, part, component.PartType, child: component))
        {
            QueueDel(part);
            return;
        }

        // The limb is back: the damage its loss left on the stump goes with it, one loss at a time.
        if (TryComp(body, out WoundHostComponent? host))
        {
            var consequence = _wounds.GetWounds(parent).FirstOrDefault(wound => wound.Comp.Prototype == host.AmputationConsequenceWound);
            if (consequence.Owner.IsValid())
                _wounds.RemoveWound((consequence.Owner, consequence.Comp));
        }

        _popup.PopupEntity(Loc.GetString("wg-moyo-regrowth-done"), body, body, PopupType.Medium);
    }
}
