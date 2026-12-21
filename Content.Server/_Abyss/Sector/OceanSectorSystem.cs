using Content.Server._Abyss.Flood;
using Content.Shared._Abyss.Depth;
using Content.Server.GameTicking;
using Robust.Shared.Map;

namespace Content.Server._Abyss.Sector;

/// <summary>
/// Turns the main sector map of every round into an ocean map as soon as the game map is loaded.
/// Grid-only game maps (ships, shuttles) and POI/expedition maps are not touched.
/// </summary>
public sealed class OceanSectorSystem : EntitySystem
{
    /// <summary>Depth of the main sector at the map origin (the outpost shelf), in meters.</summary>
    public const float MainSectorDepth = 80f;

    /// <summary>Extra depth per tile of distance from the map origin, in meters.</summary>
    /// <remarks>
    /// With 80 m at the origin: about 200 m (Twilight) at 600 tiles, 500 m (Midnight) at 2100 tiles,
    /// 1000 m (Abyss) at 4600 tiles.
    /// </remarks>
    public const float MainSectorGradientPerTile = 0.2f;

    /// <summary>Maximum depth anywhere in the main sector, in meters.</summary>
    public const float MainSectorMaxDepth = 1400f;

    [Dependency] private FloodSystem _flood = default!;
    [Dependency] private SharedMapSystem _map = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<PostGameMapLoad>(OnPostGameMapLoad);
    }

    private void OnPostGameMapLoad(PostGameMapLoad ev)
    {
        // Only full maps (the sector), not single-grid game maps such as player ships.
        if (ev.GameMap.IsGrid)
            return;

        if (!_map.TryGetMap(ev.Map, out var mapUid))
            return;

        _flood.MakeOcean(mapUid.Value, MainSectorDepth);

        // Deeper water the farther from the outpost, so depth zones exist as places on the map.
        var depth = EnsureComp<OceanDepthComponent>(mapUid.Value);
        depth.BaseDepth = MainSectorDepth;
        depth.GradientPerTile = MainSectorGradientPerTile;
        depth.MaxDepth = MainSectorMaxDepth;
        Dirty(mapUid.Value, depth);
    }
}
