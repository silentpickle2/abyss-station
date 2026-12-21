using Content.Shared._Abyss.Flood;
using Robust.Shared.Map.Components;
using Robust.Shared.Timing;

namespace Content.Server._Abyss.Flood;

/// <summary>
/// Mirrors <see cref="FloodSystem.WaterLevelChanged"/> into the networked
/// <see cref="FloodTileOverlayComponent"/> of each grid.
/// </summary>
/// <remarks>
/// Limitation: the whole component is sent to every client that sees the grid; chunk-level
/// PVS is not implemented. Delta states keep the cost to changed chunks.
/// </remarks>
public sealed partial class FloodOverlaySystem : SharedFloodOverlaySystem
{
    [Dependency] private FloodSystem _flood = default!;
    [Dependency] private IGameTiming _timing = default!;

    private readonly HashSet<EntityUid> _dirtyGrids = new();

    public override void Initialize()
    {
        base.Initialize();
        _flood.WaterLevelChanged += OnWaterLevelChanged;
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _flood.WaterLevelChanged -= OnWaterLevelChanged;
    }

    /// <summary>
    /// Applies a quantized level change to the grid's overlay data. Public so tests can drive it.
    /// </summary>
    public void OnWaterLevelChanged(EntityUid grid, Vector2i tile, byte level)
    {
        if (!TryComp(grid, out FloodTileOverlayComponent? comp))
        {
            if (level == 0 || !HasComp<MapGridComponent>(grid))
                return;

            comp = AddComp<FloodTileOverlayComponent>(grid);
        }

        var index = GetChunkIndex(tile);
        if (!comp.Chunks.TryGetValue(index, out var chunk))
        {
            if (level == 0)
                return;

            chunk = new FloodChunk(index);
            comp.Chunks[index] = chunk;
        }

        var local = tile - chunk.Origin;
        var i = FloodChunk.DataIndex(local.X, local.Y);
        if (chunk.Data[i] == level && chunk.LastUpdate != GameTick.Zero)
            return;

        chunk.Data[i] = level;
        chunk.LastUpdate = _timing.CurTick;

        if (level == 0 && chunk.IsEmpty())
            comp.Chunks.Remove(index);

        _dirtyGrids.Add(grid);
    }

    public override void Update(float frameTime)
    {
        if (_dirtyGrids.Count == 0)
            return;

        foreach (var grid in _dirtyGrids)
        {
            if (TryComp(grid, out FloodTileOverlayComponent? comp))
                Dirty(grid, comp);
        }

        _dirtyGrids.Clear();
    }
}
