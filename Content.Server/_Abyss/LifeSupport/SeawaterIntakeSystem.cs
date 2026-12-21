using Content.Server._Abyss.Flood;
using Content.Shared._Abyss.LifeSupport;
using Robust.Server.GameObjects;
using Robust.Shared.Map.Components;

namespace Content.Server._Abyss.LifeSupport;

/// <summary>
/// Implements the seawater rule documented on <see cref="SeawaterIntakeComponent"/>.
/// </summary>
public sealed class SeawaterIntakeSystem : EntitySystem
{
    [Dependency] private FloodSystem _flood = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedTransformSystem _xform = default!;

    private static readonly Vector2i[] Offsets =
        { Vector2i.Zero, new(1, 0), new(-1, 0), new(0, 1), new(0, -1) };

    /// <summary>
    /// Tries to draw <paramref name="level"/> of water for a machine. Returns false if no water is available.
    /// </summary>
    public bool TryDraw(Entity<SeawaterIntakeComponent?> ent, float level)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return false;

        var xform = Transform(ent);
        var onOcean = HasComp<OceanMapComponent>(xform.MapUid);

        if (xform.GridUid is not { } gridUid || !TryComp(gridUid, out MapGridComponent? grid))
            return onOcean;

        var center = _map.WorldToTile(gridUid, grid, _xform.GetWorldPosition(xform));

        var bestTile = center;
        var best = 0f;
        var openSea = false;
        foreach (var offset in Offsets)
        {
            var tile = center + offset;
            var wet = _flood.GetWaterLevel(gridUid, tile);
            if (wet > best)
            {
                best = wet;
                bestTile = tile;
            }

            if (offset != Vector2i.Zero && _map.TryGetTileRef(gridUid, grid, tile, out var tileRef) && tileRef.Tile.IsEmpty)
                openSea = true;
            else if (offset != Vector2i.Zero && !_map.TryGetTileRef(gridUid, grid, tile, out _))
                openSea = true;
        }

        if (best >= ent.Comp.MinLevel)
        {
            _flood.RemoveWater(gridUid, bestTile, level);
            return true;
        }

        return onOcean && openSea;
    }
}
