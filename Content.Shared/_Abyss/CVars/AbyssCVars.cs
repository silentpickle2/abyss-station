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

    // Bends (decompression sickness)

    /// <summary>Master switch for nitrogen load and the bends.</summary>
    public static readonly CVarDef<bool> BendsEnabled =
        CVarDef.Create("abyss.bends.enabled", true, CVar.SERVER);

    /// <summary>Pressure depth in meters below which no nitrogen is absorbed.</summary>
    public static readonly CVarDef<float> BendsMinDepth =
        CVarDef.Create("abyss.bends.min_depth", 30f, CVar.SERVER);

    /// <summary>Pressure depth in meters at which the target load reaches 1.</summary>
    public static readonly CVarDef<float> BendsFullDepth =
        CVarDef.Create("abyss.bends.full_depth", 150f, CVar.SERVER);

    /// <summary>Ascent rate in meters per second above which a loaded diver gets the bends.</summary>
    public static readonly CVarDef<float> BendsSafeAscentRate =
        CVarDef.Create("abyss.bends.safe_ascent_rate", 0.4f, CVar.SERVER);
}
