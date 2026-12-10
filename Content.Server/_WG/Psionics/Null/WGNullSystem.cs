using Content.Server._WG.Psionics.Progression;
using Content.Shared._WG.Psionics;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._WG.Psionics.Null;

/// <summary>
/// Null, the director. She watches every psion: how loud they have been, how often they pay in blood. This part keeps
/// her account of each of them; her answers are in the other parts.
/// </summary>
public sealed partial class WGNullSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private WGPsionicProgressionSystem _progression = default!;
    [Dependency] private WGPsionicsSystem _psionics = default!;

    /// <summary>Attention for a hostile power, on top of what its Holds cost.</summary>
    private const float HostileAttention = 4f;

    /// <summary>Attention for a capstone, on top of what its Holds cost.</summary>
    private const float CapstoneAttention = 12f;

    /// <summary>Borrowed Holds stop counting against a psion this long after the last one.</summary>
    private static readonly TimeSpan BloodMemory = TimeSpan.FromMinutes(10);

    /// <summary>Keystones a storyteller has switched off for now.</summary>
    private readonly HashSet<ProtoId<WGPsionicPowerPrototype>> _heldBack = new();

    public override void Initialize()
    {
        base.Initialize();
        InitializeLadder();
        InitializeGifts();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);
        var now = _timing.CurTime;
        UpdateGifts(now);
        UpdatePanels(now);
    }

    /// <summary>Whether Null lets a Keystone be used at the moment.</summary>
    public bool KeystoneAllowed(ProtoId<WGPsionicPowerPrototype> keystone)
    {
        return !_heldBack.Contains(keystone);
    }

    public IReadOnlyCollection<ProtoId<WGPsionicPowerPrototype>> HeldBack => _heldBack;

    /// <summary>Holds a Keystone back, or lets it go. Every psion's powers follow at once.</summary>
    public void SetKeystoneAllowed(ProtoId<WGPsionicPowerPrototype> keystone, bool allowed)
    {
        if (allowed ? !_heldBack.Remove(keystone) : !_heldBack.Add(keystone))
            return;

        _psionics.RefreshAll();
    }

    /// <summary>A power was used. Null notices by what it cost, more if it was done to someone, far more if it was paid in blood.</summary>
    public void Notice(Entity<WGPsionComponent> ent, WGPsionicPowerPrototype power, int cost, int borrowed)
    {
        var psion = ent.Comp;
        var attention = cost * _cfg.GetCVar(WGPsionicsCVars.AttentionPerHold) + power.Attention;
        if (power.Hostile)
            attention += HostileAttention;

        if (power.Tell == WGPsionicTell.Capstone)
            attention += CapstoneAttention;

        if (borrowed > 0)
        {
            attention += borrowed * _cfg.GetCVar(WGPsionicsCVars.AttentionPerDebt);
            psion.BloodPaid += borrowed;
            psion.BloodPaidReset = _timing.CurTime + BloodMemory;
        }
        else if (cost > 0)
        {
            _progression.Careful(ent, cost);
        }

        psion.Attention = Math.Max(0f, psion.Attention + attention);
    }

    /// <summary>Called as a psion's Holds are worked out: her attention fades while they stay quiet, and she answers what has built up.</summary>
    public void Watch(Entity<WGPsionComponent> ent, float seconds, TimeSpan now)
    {
        var psion = ent.Comp;
        if (psion.Attention > 0f)
            psion.Attention = Math.Max(0f, psion.Attention - _cfg.GetCVar(WGPsionicsCVars.AttentionDecay) * seconds / 60f);

        if (psion.BloodPaid > 0 && now >= psion.BloodPaidReset)
            psion.BloodPaid = 0;

        Climb(ent, now);
    }
}
