namespace Content.Shared._Abyss.Flood;

/// <summary>
/// A bilge pump that drains water from its own tile and the tiles around it.
/// Toggled by activating it in the world; fixed pumps additionally need APC power.
/// </summary>
/// <remarks>
/// MVP limitation: pumped water is simply removed (no discharge piping or tank), regardless of where it goes.
/// </remarks>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class WaterPumpComponent : Component
{
    /// <summary>Whether the pump has been switched on.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public bool Enabled;

    /// <summary>Water level removed per second from each tile in range.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float RemovalRate = 0.15f;

    /// <summary>Range in tiles around the pump (1 is the 3x3 area).</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public int Radius = 1;

    /// <summary>If true the pump only works while it receives APC power.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public bool RequiresPower = true;

    /// <summary>Seconds between pump steps.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float Interval = 0.5f;

    /// <summary>Whether the pump was actually running last step (drives the light).</summary>
    [ViewVariables]
    public bool Running;

    [DataField, AutoPausedField]
    public TimeSpan NextUpdate;
}
