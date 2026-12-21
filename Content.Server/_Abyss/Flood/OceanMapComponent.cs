namespace Content.Server._Abyss.Flood;

/// <summary>
/// Marks a map as an ocean map. On ocean maps, anything atmos treats as "map atmosphere"
/// (off-grid tiles and open lattice tiles next to the grid) is an infinite water source.
/// The air outside is breathable at normal pressure, so a breach floods rather than depressurizes.
/// </summary>
[RegisterComponent]
public sealed partial class OceanMapComponent : Component
{
    /// <summary>
    /// Depth of the map in meters. Deeper water floods breaches faster.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float Depth = 100f;

    /// <summary>
    /// Ambient water pressure in kPa. Reserved for crush damage and other later systems.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float OceanPressure = 101.325f;

    /// <summary>
    /// Depth in meters at which the breach inflow rate has doubled relative to the surface.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float DepthScale = 200f;

    /// <summary>
    /// Upper bound for the depth multiplier applied to inflow from ocean sources.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float MaxDepthFactor = 4f;
}
