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

    /// <summary>
    /// Floodwater in a compartment, in kelvin: on the seabed, the sea at the depth of the open water above it; on the
    /// surface, the surface water.
    /// </summary>
    public float FloodWater(EntityUid grid, Vector2i cell)
    {
        var xf = Transform(grid);
        if (xf.MapUid is not { } map)
            return WGWaterTemperature.Default;
        if (!TryComp<WGOceanLayerComponent>(map, out var ocean) || !ocean.Submerged)
            return SurfaceWater(map);

        var depth = WGWaterTemperature.DeepDepth;
        if (TryComp<MapGridComponent>(grid, out var mapGrid) && TryComp<MapGridComponent>(ocean.Other, out var above))
        {
            var world = _map.GridTileToWorld(grid, mapGrid, cell);
            var index = _map.WorldToTile(ocean.Other, above, world.Position);
            if (_map.TryGetTileRef(ocean.Other, above, index, out var tile) && !tile.Tile.IsEmpty)
                depth = _turf.GetContentTileDefinition(tile.Tile).WGLiquidDepth;
        }
        return SeaWater(map, depth);
    }

    /// <summary>Natural open water on a surface tile in kelvin: the sea on an ocean world, else a lake that follows the season.</summary>
    private float OpenWater(EntityUid? map, ContentTileDefinition def)
    {
        var water = SurfaceWater(map);
        return def.ID == "WGPolarLake" ? MathF.Min(water, 275.15f) : water;
    }
}
