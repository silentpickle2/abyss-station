namespace Content.Server._Abyss.Flood;

/// <summary>
/// Server-side flood simulation: per-tile water levels stored alongside atmos tile data,
/// spreading through non-airtight connections, ocean tiles as infinite sources, and air displacement.
/// </summary>
/// <remarks>
/// STUB: the simulation owner replaces these placeholder implementations.
/// </remarks>
public sealed partial class FloodSystem : EntitySystem
{
    private float GetWaterLevelInternal(EntityUid grid, Vector2i tile) => 0f;

    private float GetWaterLevelAtInternal(EntityUid entity) => 0f;

    private void SetWaterLevelInternal(EntityUid grid, Vector2i tile, float level)
    {
    }

    private IEnumerable<(Vector2i Tile, float Level)> GetFloodedTilesInternal(EntityUid grid)
    {
        yield break;
    }
}
