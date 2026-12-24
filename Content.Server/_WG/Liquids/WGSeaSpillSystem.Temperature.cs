using Content.Server._WG.Planets;
using Content.Shared._WG.Liquids;
using Content.Shared.Maps;
using Robust.Shared.Map.Components;

namespace Content.Server._WG.Liquids;

/// <summary>
/// Where open water's temperature comes from: a world's sea or lakes follow its seasonal air unless the surface recipe
/// fixes the sea, the sea cools with depth to its deep temperature, and floodwater is the sea it came from.
/// </summary>
public sealed partial class WGSeaSpillSystem
{
    [Dependency] private WGPlanetClimateSystem _climate = default!;
    [Dependency] private WGFloodSystem _floods = default!;

    /// <summary>Surface water on a map in kelvin: the recipe's sea, else the world's seasonal air, else 25 C.</summary>
    public float SurfaceWater(EntityUid? map)
    {
        if (map is not { } uid)
            return WGWaterTemperature.Default;
        if (TryComp<WGOceanLayerComponent>(uid, out var ocean) && ocean.SeaTemperature is { } fixedSea)
            return fixedSea;
        return _climate.GetSeasonalTemperature(uid) is { } air ? WGWaterTemperature.FromAir(air) : WGWaterTemperature.Default;
    }

    /// <summary>Sea water on a map at a depth in metres, in kelvin. A map without a sea keeps its surface water all the way down.</summary>
    public float SeaWater(EntityUid? map, float depth)
    {
        var surface = SurfaceWater(map);
        return map is { } uid && TryComp<WGOceanLayerComponent>(uid, out var ocean)
            ? WGWaterTemperature.AtDepth(surface, ocean.DeepTemperature, depth)
            : surface;
    }

    /// <summary>Floodwater in a hull or compartment, in kelvin: the sea at its depth on the seabed, else the surface water.</summary>
    public float FloodWater(EntityUid uid, Vector2i cell)
    {
        var map = Transform(uid).MapUid;
        return CompOrNull<WGOceanLayerComponent>(map)?.Submerged == true && TryComp<MapGridComponent>(uid, out var grid)
            ? SeaWater(map, SeaDepth((uid, grid), cell))
            : SurfaceWater(map);
    }

    /// <summary>Metres of sea over a submerged cell: its natural bed's depth, else the open water above a built floor.</summary>
    private float SeaDepth(Entity<MapGridComponent> grid, Vector2i cell)
    {
        if (_map.TryGetTile(grid.Comp, cell, out var bed) && _turf.GetContentTileDefinition(bed).WGBedDepth is > 0f and var depth)
            return depth;
        return _floods.TryGetSource(grid, cell, out var above)
            ? _turf.GetContentTileDefinition(above).WGLiquidDepth
            : WGWaterTemperature.DeepDepth;
    }

    /// <summary>Natural open water on a surface tile in kelvin: the sea on an ocean world, else a lake that follows the season.</summary>
    private float OpenWater(EntityUid? map, ContentTileDefinition def)
    {
        var water = SurfaceWater(map);
        return def.ID == "WGPolarLake" ? MathF.Min(water, 275.15f) : water;
    }
}
