using Content.Shared._Abyss.CVars;
using Content.Shared.Inventory;
using Robust.Shared.Configuration;

namespace Content.Shared._Abyss.Depth;

/// <summary>
/// Resolves the effective crush rating of a diver or grid. Shared so the client HUD can color depth readouts.
/// </summary>
public sealed class CrushRatingSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private InventorySystem _inventory = default!;

    /// <summary>Best rating of worn gear (and of the mob itself); the default diver rating if none.</summary>
    public float GetDiverRating(EntityUid mob)
    {
        var best = _cfg.GetCVar(AbyssCVars.CrushDefaultDiverRating);
        if (TryComp(mob, out CrushRatingComponent? own))
            best = MathF.Max(best, own.MaxDepth);

        var enumerator = _inventory.GetSlotEnumerator(mob);
        while (enumerator.MoveNext(out var slot))
        {
            if (slot.ContainedEntity is { } item && TryComp(item, out CrushRatingComponent? rating))
                best = MathF.Max(best, rating.MaxDepth);
        }

        return best;
    }

    /// <summary>Hull rating of a grid, or null if the grid is immune.</summary>
    public float? GetGridRating(EntityUid grid)
    {
        if (TryComp(grid, out CrushRatingComponent? rating))
            return rating.Immune ? null : rating.MaxDepth;

        return _cfg.GetCVar(AbyssCVars.CrushDefaultGridRating);
    }
}
