using Robust.Shared.GameStates;
using Robust.Shared.Serialization;
using Robust.Shared.Timing;

namespace Content.Shared._Abyss.Flood;

/// <summary>
/// Networked per-grid storage of quantized water levels, split into chunks.
/// Chunks that are completely dry do not exist.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class FloodTileOverlayComponent : Component
{
    public readonly Dictionary<Vector2i, FloodChunk> Chunks = new();
}

/// <summary>
/// An 8x8 block of quantized water levels (see <see cref="FloodConstants.Quantize"/>).
/// </summary>
[Serializable, NetSerializable]
public sealed class FloodChunk
{
    public const int Size = 8;

    public Vector2i Index;
    public byte[] Data;
    public GameTick LastUpdate;

    public FloodChunk(Vector2i index)
    {
        Index = index;
        Data = new byte[Size * Size];
    }

    public FloodChunk(FloodChunk other)
    {
        Index = other.Index;
        Data = (byte[]) other.Data.Clone();
        LastUpdate = other.LastUpdate;
    }

    public Vector2i Origin => Index * Size;

    public static int DataIndex(int x, int y) => y * Size + x;

    public bool IsEmpty()
    {
        foreach (var b in Data)
        {
            if (b != 0)
                return false;
        }

        return true;
    }
}

[Serializable, NetSerializable]
public sealed class FloodTileOverlayState(Dictionary<Vector2i, FloodChunk> chunks) : ComponentState
{
    public readonly Dictionary<Vector2i, FloodChunk> Chunks = chunks;
}

[Serializable, NetSerializable]
public sealed class FloodTileOverlayDeltaState(
    Dictionary<Vector2i, FloodChunk> modifiedChunks,
    HashSet<Vector2i> allChunks)
    : ComponentState, IComponentDeltaState<FloodTileOverlayState>
{
    public readonly Dictionary<Vector2i, FloodChunk> ModifiedChunks = modifiedChunks;
    public readonly HashSet<Vector2i> AllChunks = allChunks;

    public void ApplyToFullState(FloodTileOverlayState state)
    {
        foreach (var key in new List<Vector2i>(state.Chunks.Keys))
        {
            if (!AllChunks.Contains(key))
                state.Chunks.Remove(key);
        }

        foreach (var (index, data) in ModifiedChunks)
        {
            state.Chunks[index] = new FloodChunk(data);
        }
    }

    public FloodTileOverlayState CreateNewFullState(FloodTileOverlayState state)
    {
        var chunks = new Dictionary<Vector2i, FloodChunk>(AllChunks.Count);

        foreach (var (index, data) in ModifiedChunks)
        {
            chunks[index] = new FloodChunk(data);
        }

        foreach (var (index, data) in state.Chunks)
        {
            if (AllChunks.Contains(index))
                chunks.TryAdd(index, new FloodChunk(data));
        }

        return new FloodTileOverlayState(chunks);
    }
}
