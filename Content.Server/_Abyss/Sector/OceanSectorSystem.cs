using Content.Server._Abyss.Flood;
using Content.Server.GameTicking;
using Robust.Shared.Map;

namespace Content.Server._Abyss.Sector;

/// <summary>
/// Turns the main sector map of every round into an ocean map as soon as the game map is loaded.
/// Grid-only game maps (ships, shuttles) and POI/expedition maps are not touched.
/// </summary>
public sealed class OceanSectorSystem : EntitySystem
{
    /// <summary>Depth of the main sector, in meters.</summary>
    public const float MainSectorDepth = 300f;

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
    }
}
