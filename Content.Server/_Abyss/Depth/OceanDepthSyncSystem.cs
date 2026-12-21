using Content.Server._Abyss.Flood;
using Content.Shared._Abyss.Depth;

namespace Content.Server._Abyss.Depth;

/// <summary>
/// Mirrors the depth of server <see cref="OceanMapComponent"/>s into the networked
/// <see cref="OceanDepthComponent"/> so clients and shared code can look depth up.
/// </summary>
public sealed class OceanDepthSyncSystem : EntitySystem
{
    public override void Update(float frameTime)
    {
        var query = EntityQueryEnumerator<OceanMapComponent>();
        while (query.MoveNext(out var uid, out var ocean))
        {
            var depth = EnsureComp<OceanDepthComponent>(uid);
            if (MathHelper.CloseTo(depth.BaseDepth, ocean.Depth))
                continue;

            depth.BaseDepth = ocean.Depth;
            Dirty(uid, depth);
        }
    }
}
