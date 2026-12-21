using System.Numerics;
using Content.Shared._Abyss.Flood;
using Robust.Client.Graphics;
using Robust.Shared.Enums;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;

namespace Content.Client._Abyss.Flood;

/// <summary>
/// Draws translucent water over flooded tiles, above floors and below entities.
/// </summary>
public sealed class FloodOverlay : Overlay
{
    private const float MinAlpha = 0.15f;
    private const float MaxAlpha = 0.55f;
    private static readonly Color WaterColor = new(0.1f, 0.5f, 0.6f);
    private static readonly Color EdgeColor = new(0.55f, 0.9f, 0.95f);

    private readonly IEntityManager _entManager;
    private readonly SharedMapSystem _map;
    private readonly SharedTransformSystem _xform;

    public override OverlaySpace Space => OverlaySpace.WorldSpaceBelowEntities;

    public FloodOverlay(IEntityManager entManager)
    {
        _entManager = entManager;
        _map = entManager.System<SharedMapSystem>();
        _xform = entManager.System<SharedTransformSystem>();
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        return args.MapId != MapId.Nullspace;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        var handle = args.WorldHandle;
        var worldBounds = args.WorldBounds;

        var grids = new List<Entity<MapGridComponent>>();
        _map.FindGridsIntersecting(args.MapId, args.WorldAABB, ref grids,
            static (EntityUid uid, MapGridComponent grid, ref List<Entity<MapGridComponent>> list) =>
            {
                list.Add((uid, grid));
                return true;
            });

        foreach (var (uid, grid) in grids)
        {
            if (!_entManager.TryGetComponent(uid, out FloodTileOverlayComponent? comp) || comp.Chunks.Count == 0)
                continue;

            var (_, _, worldMatrix, invMatrix) = _xform.GetWorldPositionRotationMatrixWithInv(uid);
            handle.SetTransform(worldMatrix);
            var local = invMatrix.TransformBox(worldBounds).Enlarged(grid.TileSize);

            foreach (var chunk in comp.Chunks.Values)
            {
                var origin = chunk.Origin;
                for (var y = 0; y < FloodChunk.Size; y++)
                {
                    for (var x = 0; x < FloodChunk.Size; x++)
                    {
                        var q = chunk.Data[FloodChunk.DataIndex(x, y)];
                        if (q == 0)
                            continue;

                        var tx = origin.X + x;
                        var ty = origin.Y + y;
                        if (tx + 1 < local.Left || tx > local.Right || ty + 1 < local.Bottom || ty > local.Top)
                            continue;

                        var frac = q / (float) FloodConstants.NetworkLevels;
                        var alpha = float.Lerp(MinAlpha, MaxAlpha, frac);
                        var box = Box2.FromDimensions(new Vector2(tx, ty), Vector2.One);
                        handle.DrawRect(box, WaterColor.WithAlpha(alpha));

                        // Waterline edge for partially flooded tiles.
                        if (q < FloodConstants.NetworkLevels)
                        {
                            var edge = Box2.FromDimensions(new Vector2(tx, ty + 1f - 0.08f), new Vector2(1f, 0.08f));
                            handle.DrawRect(edge, EdgeColor.WithAlpha(0.35f));
                        }
                    }
                }
            }
        }

        handle.SetTransform(Matrix3x2.Identity);
    }
}
