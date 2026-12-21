using Robust.Shared.GameStates;

namespace Content.Shared._Abyss.Depth;

/// <summary>
/// Maximum safe depth in meters. On clothing, tanks and suits it protects the wearer; on a grid it is the
/// hull rating. Grids without this component use the <c>abyss.crush.default_grid_rating</c> cvar.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CrushRatingComponent : Component
{
    /// <summary>Deepest safe depth in meters.</summary>
    [DataField]
    public float MaxDepth = 100f;

    /// <summary>On grids, if true the hull is never crushed.</summary>
    [DataField]
    public bool Immune;
}
