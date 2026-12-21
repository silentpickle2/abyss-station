using Content.Shared._Abyss.Flood;
using Robust.Client.Graphics;
using Robust.Shared.GameStates;

namespace Content.Client._Abyss.Flood;

public sealed partial class FloodOverlaySystem : SharedFloodOverlaySystem
{
    [Dependency] private IOverlayManager _overlayMan = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<FloodTileOverlayComponent, ComponentHandleState>(OnHandleState);
        _overlayMan.AddOverlay(new FloodOverlay(EntityManager));
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlayMan.RemoveOverlay<FloodOverlay>();
    }

    private static void OnHandleState(EntityUid uid, FloodTileOverlayComponent comp, ref ComponentHandleState args)
    {
        Dictionary<Vector2i, FloodChunk> modified;
        switch (args.Current)
        {
            case FloodTileOverlayDeltaState delta:
                modified = delta.ModifiedChunks;
                foreach (var key in new List<Vector2i>(comp.Chunks.Keys))
                {
                    if (!delta.AllChunks.Contains(key))
                        comp.Chunks.Remove(key);
                }

                break;
            case FloodTileOverlayState state:
                modified = state.Chunks;
                foreach (var key in new List<Vector2i>(comp.Chunks.Keys))
                {
                    if (!state.Chunks.ContainsKey(key))
                        comp.Chunks.Remove(key);
                }

                break;
            default:
                return;
        }

        foreach (var (index, data) in modified)
        {
            comp.Chunks[index] = new FloodChunk(data);
        }
    }
}
