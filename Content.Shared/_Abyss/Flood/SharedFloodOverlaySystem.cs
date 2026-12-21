using Robust.Shared.GameStates;
using Robust.Shared.Timing;

namespace Content.Shared._Abyss.Flood;

/// <summary>
/// Builds networked states for <see cref="FloodTileOverlayComponent"/> and provides
/// water level lookups usable by predicted systems.
/// </summary>
public abstract partial class SharedFloodOverlaySystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<FloodTileOverlayComponent, ComponentGetState>(OnGetState);
    }

    private void OnGetState(EntityUid uid, FloodTileOverlayComponent component, ref ComponentGetState args)
    {
        // Full state for new clients, delta (changed chunks only) otherwise.
        if (args.FromTick <= component.CreationTick)
        {
            args.State = new FloodTileOverlayState(component.Chunks);
            return;
        }

        var data = new Dictionary<Vector2i, FloodChunk>();
        foreach (var (index, chunk) in component.Chunks)
        {
            if (chunk.LastUpdate >= args.FromTick)
                data[index] = chunk;
        }

        args.State = new FloodTileOverlayDeltaState(data, new HashSet<Vector2i>(component.Chunks.Keys));
    }

    public static Vector2i GetChunkIndex(Vector2i tile)
    {
        return new Vector2i(
            (int) MathF.Floor(tile.X / (float) FloodChunk.Size),
            (int) MathF.Floor(tile.Y / (float) FloodChunk.Size));
    }

    /// <summary>
    /// Returns the quantized (0..<see cref="FloodConstants.NetworkLevels"/>) level of a tile.
    /// </summary>
    public byte GetQuantizedLevel(FloodTileOverlayComponent comp, Vector2i tile)
    {
        if (!comp.Chunks.TryGetValue(GetChunkIndex(tile), out var chunk))
            return 0;

        var local = tile - chunk.Origin;
        return chunk.Data[FloodChunk.DataIndex(local.X, local.Y)];
    }

    /// <summary>
    /// Returns the networked water level (0..1) of a grid tile, or 0 if there is no data.
    /// </summary>
    public float GetNetworkedLevel(EntityUid grid, Vector2i tile)
    {
        if (!TryComp(grid, out FloodTileOverlayComponent? comp))
            return 0f;

        return GetQuantizedLevel(comp, tile) / (float) FloodConstants.NetworkLevels;
    }
}
