using Content.Shared._Abyss.Flood;

namespace Content.Server._Abyss.Flood;

/// <summary>
/// Public API of the flood simulation. Other systems (overlay sync, movement, commands)
/// must only touch flooding through these methods and the <see cref="WaterLevelChanged"/> event.
/// </summary>
/// <remarks>
/// CONTRACT STUB: the signatures in this file are fixed. The simulation owner fills in the bodies.
/// </remarks>
public sealed partial class FloodSystem
{
    /// <summary>
    /// Raised whenever a tile's quantized water level (<see cref="FloodConstants.Quantize"/>) changes.
    /// Arguments: grid uid, tile indices, new quantized level.
    /// </summary>
    public event Action<EntityUid, Vector2i, byte>? WaterLevelChanged;

    /// <summary>
    /// Returns the water level (0..1) of a tile on a grid. Returns 0 for unknown grids/tiles.
    /// </summary>
    public float GetWaterLevel(EntityUid grid, Vector2i tile)
    {
        return GetWaterLevelInternal(grid, tile);
    }

    /// <summary>
    /// Returns the water level (0..1) at an entity's current tile, or 0 if it is not on a grid.
    /// </summary>
    public float GetWaterLevelAt(EntityUid entity)
    {
        return GetWaterLevelAtInternal(entity);
    }

    /// <summary>
    /// Directly sets a tile's water level (0..1). Intended for admin/debug commands and tests.
    /// The tile is woken up so the simulation spreads the change.
    /// </summary>
    public void SetWaterLevel(EntityUid grid, Vector2i tile, float level)
    {
        SetWaterLevelInternal(grid, tile, Math.Clamp(level, 0f, 1f));
    }

    /// <summary>
    /// Enumerates all tiles on a grid with a water level above <see cref="FloodConstants.DryThreshold"/>.
    /// Used for full-state network syncs.
    /// </summary>
    public IEnumerable<(Vector2i Tile, float Level)> GetFloodedTiles(EntityUid grid)
    {
        return GetFloodedTilesInternal(grid);
    }

    /// <summary>
    /// Must be called by the simulation whenever a tile's water level changes.
    /// Raises <see cref="WaterLevelChanged"/> only if the quantized value changed.
    /// </summary>
    private void NotifyLevelChanged(EntityUid grid, Vector2i tile, float oldLevel, float newLevel)
    {
        var oldQ = FloodConstants.Quantize(oldLevel);
        var newQ = FloodConstants.Quantize(newLevel);
        if (oldQ != newQ)
            WaterLevelChanged?.Invoke(grid, tile, newQ);
    }
}
