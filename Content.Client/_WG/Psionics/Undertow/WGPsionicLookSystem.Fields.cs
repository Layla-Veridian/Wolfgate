using System.Numerics;
using Content.Shared._WG.Psionics;
using Content.Shared._WG.Psionics.Perception;
using Robust.Client.Graphics;
using Robust.Shared.Map;

namespace Content.Client._WG.Psionics.Undertow;

public sealed partial class WGPsionicLookSystem
{
    [Dependency] private SharedTransformSystem _xform = default!;

    private WGFieldSample? _sample;
    private TimeSpan _sampleUntil;

    internal WGFieldBand Band = WGFieldBand.All;

    /// <summary>Reject a sample from another body, map or expired Look session.</summary>
    internal WGFieldSample? Sample
    {
        get
        {
            if (!Looking || !_cfg.GetCVar(WGPsionicsCVars.Enabled) || _sample == null
                || _timing.RealTime >= _sampleUntil || _player.LocalEntity is not { } owner
                || GetEntity(_sample.Owner) != owner || !TryComp<TransformComponent>(owner, out var xform)
                || xform.MapUid != GetEntity(_sample.Map))
                return null;

            return _sample;
        }
    }

    /// <summary>Use live transforms so a ship can turn under the marks.</summary>
    internal bool Locate(WGFieldContact contact, out Vector2 world, out Vector2 relative)
    {
        world = relative = default;
        if ((contact.Bands & Band) == 0 || _player.LocalEntity is not { } user
            || GetEntity(contact.Target) is not { Valid: true } uid
            || !TryComp<TransformComponent>(uid, out var xform)
            || !xform.Anchored || xform.MapID != Transform(user).MapID)
            return false;

        world = _xform.GetWorldPosition(xform);
        relative = world - _xform.GetWorldPosition(Transform(user));
        return relative.LengthSquared() <= WGPerception.Radius * WGPerception.Radius;
    }

    internal static Color Tint(WGFieldBand band)
    {
        if ((band & WGFieldBand.Critical) != 0)
            return Color.FromHex("#FF687C");
        if ((band & WGFieldBand.Damage) != 0)
            return Color.FromHex("#FFCC65");
        if ((band & WGFieldBand.Heat) != 0)
            return Color.FromHex("#FF9868");
        if ((band & WGFieldBand.Magnetic) != 0)
            return Color.FromHex("#8FE5A1");
        return (band & WGFieldBand.Vibration) != 0 ? Color.FromHex("#C299FF") : WGPsionics.FleetBlue;
    }

    private void DrawFields(DrawingHandleWorld handle, Box2Rotated bounds, MapId map)
    {
        if (Sample is not { } sample || _player.LocalEntity is not { } user || Transform(user).MapID != map)
            return;

        foreach (var mark in sample.Contacts)
        {
            if (!Locate(mark, out var point, out _))
                continue;
            var band = mark.Bands & Band;
            var colour = Tint(band);
            handle.DrawCircle(point, 0.36f, colour.WithAlpha(0.92f), false);
            if ((band & WGFieldBand.Critical) != 0)
                handle.DrawCircle(point, 0.29f, colour, false);
            if ((band & WGFieldBand.Power) != 0)
                handle.DrawCircle(point, 0.07f, WGPsionics.FleetBlue);
        }
    }
}
