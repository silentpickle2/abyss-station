using System.Linq;
using System.Numerics;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.Shared._Abyss.Depth;

/// <summary>
/// Depth and zone lookups for ocean maps. Runs on server and client.
/// </summary>
public sealed class OceanDepthSystem : EntitySystem
{
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private SharedTransformSystem _xform = default!;
    [Dependency] private SharedMapSystem _map = default!;

    private DepthZonePrototype[] _zones = [];

    public override void Initialize()
    {
        base.Initialize();
        _proto.PrototypesReloaded += _ => CacheZones();
        CacheZones();
    }

    private void CacheZones()
    {
        _zones = _proto.EnumeratePrototypes<DepthZonePrototype>().OrderBy(z => z.MinDepth).ToArray();
    }

    /// <summary>Depth in meters of an ocean map at a map-space position, or null if the map is not an ocean.</summary>
    public float? GetDepth(EntityUid map, Vector2 position)
    {
        if (!TryComp(map, out OceanDepthComponent? depth))
            return null;

        var value = depth.BaseDepth + position.Length() * depth.GradientPerTile;
        return Math.Clamp(value, depth.BaseDepth, MathF.Max(depth.BaseDepth, depth.MaxDepth));
    }

    /// <summary>Depth in meters at the given coordinates, or null if the map is not an ocean map.</summary>
    public float? GetDepth(MapCoordinates coordinates)
    {
        var map = GetMapUid(coordinates.MapId);
        return map == null ? null : GetDepth(map.Value, coordinates.Position);
    }

    /// <summary>Depth in meters at an entity, or null if it is not on an ocean map.</summary>
    public float? GetDepth(EntityUid uid)
    {
        return GetDepth(_xform.GetMapCoordinates(uid));
    }

    /// <summary>The zone containing a depth, or null if no zones are defined.</summary>
    public DepthZonePrototype? GetZone(float depth)
    {
        DepthZonePrototype? result = null;
        foreach (var zone in _zones)
        {
            if (zone.MinDepth > depth)
                break;
            result = zone;
        }

        return result ?? (_zones.Length > 0 ? _zones[0] : null);
    }

    /// <summary>The zone at the given coordinates, or null if not on an ocean map.</summary>
    public DepthZonePrototype? GetZone(MapCoordinates coordinates)
    {
        return GetDepth(coordinates) is { } depth ? GetZone(depth) : null;
    }

    private EntityUid? GetMapUid(MapId id)
    {
        return _map.TryGetMap(id, out var map) ? map : null;
    }
}
