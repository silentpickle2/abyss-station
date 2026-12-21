using Robust.Shared.Configuration;

namespace Content.Shared._Abyss.CVars;

[CVarDefs]
public sealed class AbyssCVars
{
    /// <summary>Hull crush rating in meters for grids without a <c>CrushRating</c> component.</summary>
    public static readonly CVarDef<float> CrushDefaultGridRating =
        CVarDef.Create("abyss.crush.default_grid_rating", 1500f, CVar.SERVER | CVar.REPLICATED);

    /// <summary>Crush rating in meters of a diver with no rated gear.</summary>
    public static readonly CVarDef<float> CrushDefaultDiverRating =
        CVarDef.Create("abyss.crush.default_diver_rating", 50f, CVar.SERVER | CVar.REPLICATED);

    /// <summary>Seconds between hull crush passes.</summary>
    public static readonly CVarDef<float> CrushHullInterval =
        CVarDef.Create("abyss.crush.hull_interval", 5f, CVar.SERVER);

    /// <summary>Seconds a diver can spend below their rating before taking damage (warnings only).</summary>
    public static readonly CVarDef<float> CrushDiverGrace =
        CVarDef.Create("abyss.crush.diver_grace", 6f, CVar.SERVER);

    /// <summary>Master switch for all crush damage.</summary>
    public static readonly CVarDef<bool> CrushEnabled =
        CVarDef.Create("abyss.crush.enabled", true, CVar.SERVER);
}
