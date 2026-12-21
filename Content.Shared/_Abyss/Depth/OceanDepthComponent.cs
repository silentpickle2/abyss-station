using Robust.Shared.GameStates;

namespace Content.Shared._Abyss.Depth;

/// <summary>
/// Depth model of an ocean map. Depth at a point is a radial gradient around the map origin:
/// <c>clamp(BaseDepth + distance * GradientPerTile, BaseDepth, MaxDepth)</c>. With the default gradient of
/// zero the whole map has a constant depth. The server copies <see cref="BaseDepth"/> from the server-only
/// ocean map component; clients receive this component so they can show depth.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class OceanDepthComponent : Component
{
    /// <summary>Depth in meters at the map origin.</summary>
    [DataField, AutoNetworkedField]
    public float BaseDepth = 100f;

    /// <summary>Meters of extra depth per tile of distance from the map origin.</summary>
    [DataField, AutoNetworkedField]
    public float GradientPerTile;

    /// <summary>Upper bound for depth in meters.</summary>
    [DataField, AutoNetworkedField]
    public float MaxDepth = 2000f;
}
