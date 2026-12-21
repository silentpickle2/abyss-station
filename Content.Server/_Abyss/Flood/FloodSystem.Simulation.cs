using Content.Server.Atmos;
using Content.Server.Atmos.Components;
using Content.Shared._Abyss.Flood;
using Content.Shared.Atmos;

namespace Content.Server._Abyss.Flood;

public sealed partial class FloodSystem
{
    /// <summary>
    /// Finds ocean source tiles (map atmosphere tiles) and wakes the non-source tiles next to them.
    /// Real grid tiles that are open to the map (e.g. lattice) are pinned at full water.
    /// </summary>
    private void ScanSources(EntityUid grid, GridAtmosphereComponent atmos, GridState state)
    {
        foreach (var source in atmos.MapTiles)
        {
            if (!source.NoGridTile && source.WaterLevel < 1f)
            {
                ApplyLevel(grid, atmos, source, 1f);
            }

            for (var i = 0; i < Atmospherics.Directions; i++)
            {
                var adj = source.AdjacentTiles[i];
                if (adj == null || adj.MapAtmosphere)
                    continue;

                if (adj.WaterLevel < 1f - SnapDistance / 2f)
                    state.Active.Add(adj);
            }
        }
    }

    /// <summary>
    /// Runs one flow step over the active tiles of a grid.
    /// </summary>
    private void Step(EntityUid grid, GridAtmosphereComponent atmos, GridState state, OceanMapComponent? ocean)
    {
        var sourceRate = 0f;
        if (ocean != null)
        {
            var depthFactor = Math.Clamp(1f + ocean.Depth / Math.Max(ocean.DepthScale, 1f), 1f, ocean.MaxDepthFactor);
            sourceRate = Math.Min(SourceFlowRate * depthFactor, MaxSourceFlowRate);
        }

        _deltas.Clear();

        foreach (var tile in state.Active)
        {
            if (tile.MapAtmosphere && ocean != null)
                continue; // sources never change

            for (var i = 0; i < Atmospherics.Directions; i++)
            {
                var adj = tile.AdjacentTiles[i];
                if (adj == null)
                    continue;

                if (ocean != null && adj.MapAtmosphere)
                {
                    var diff = 1f - tile.WaterLevel;
                    if (diff <= 0f)
                        continue;

                    var flow = diff < SnapDistance ? diff : diff * sourceRate;
                    AddDelta(tile, flow);
                    continue;
                }

                // Process each pair once: from the "lower" tile if both are active.
                if (state.Active.Contains(adj) && CompareTiles(tile, adj) > 0)
                    continue;

                var d = tile.WaterLevel - adj.WaterLevel;
                if (Math.Abs(d) < MinFlow)
                    continue;

                var f = d * FlowRate;
                AddDelta(tile, -f);
                AddDelta(adj, f);
            }
        }

        _deltaList.Clear();
        foreach (var (tile, delta) in _deltas)
        {
            _deltaList.Add((tile, delta));
        }

        state.Next.Clear();
        foreach (var (tile, delta) in _deltaList)
        {
            var old = tile.WaterLevel;
            var level = Math.Clamp(old + delta, 0f, 1f);
            if (Math.Abs(level - old) < 1e-4f)
                continue;

            ApplyLevel(grid, atmos, tile, level);

            state.Next.Add(tile);
            for (var i = 0; i < Atmospherics.Directions; i++)
            {
                var adj = tile.AdjacentTiles[i];
                if (adj != null && !adj.MapAtmosphere)
                    state.Next.Add(adj);
            }
        }

        (state.Active, state.Next) = (state.Next, state.Active);
    }

    private void AddDelta(TileAtmosphere tile, float delta)
    {
        _deltas[tile] = _deltas.GetValueOrDefault(tile) + delta;
    }

    private static int CompareTiles(TileAtmosphere a, TileAtmosphere b)
    {
        var c = a.GridIndices.X.CompareTo(b.GridIndices.X);
        return c != 0 ? c : a.GridIndices.Y.CompareTo(b.GridIndices.Y);
    }

    /// <summary>
    /// Writes a new water level to a tile, notifies listeners, and displaces air if the level rose.
    /// </summary>
    private void ApplyLevel(EntityUid grid, GridAtmosphereComponent atmos, TileAtmosphere tile, float level)
    {
        var old = tile.WaterLevel;
        if (old.Equals(level))
            return;

        tile.WaterLevel = level;

        if (!tile.NoGridTile)
            NotifyLevelChanged(grid, tile.GridIndices, old, level);

        if (level > old)
            DisplaceAir(grid, atmos, tile, old, level);
    }

    /// <summary>
    /// Air displacement: when the water level rises from <paramref name="oldLevel"/> to
    /// <paramref name="newLevel"/>, the free air volume shrinks from (1 - old) to (1 - new), so the same
    /// fraction of the tile's gas moles is removed. The removed gas is merged into the least-flooded
    /// neighbouring tile that is still drier than this one; if there is none it is discarded.
    /// When water recedes the remaining gas simply expands (pressure drops until atmos re-equalizes).
    /// </summary>
    private void DisplaceAir(EntityUid grid, GridAtmosphereComponent atmos, TileAtmosphere tile, float oldLevel, float newLevel)
    {
        var air = tile.Air;
        if (air == null || air.Immutable || tile.MapAtmosphere)
            return;

        var ratio = oldLevel >= 1f ? 1f : Math.Clamp((newLevel - oldLevel) / (1f - oldLevel), 0f, 1f);
        if (ratio <= 0f)
            return;

        var removed = air.RemoveRatio(ratio);

        TileAtmosphere? target = null;
        var best = newLevel;
        for (var i = 0; i < Atmospherics.Directions; i++)
        {
            var adj = tile.AdjacentTiles[i];
            if (adj?.Air == null || adj.Air.Immutable || adj.MapAtmosphere)
                continue;

            if (adj.WaterLevel < best)
            {
                best = adj.WaterLevel;
                target = adj;
            }
        }

        if (target?.Air == null)
            return;

        _atmos.Merge(target.Air, removed);
        // Wake atmos on the receiving tile so the extra gas spreads.
        _atmos.GetTileMixture(
            new Entity<GridAtmosphereComponent?, Content.Shared.Atmos.Components.GasTileOverlayComponent?>(grid, atmos, null),
            null,
            target.GridIndices,
            excite: true);
    }
}
