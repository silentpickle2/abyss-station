namespace Content.Shared._Abyss.LifeSupport;

/// <summary>
/// Turns seawater into fresh Water in an internal solution that containers can draw from.
/// A small amount of salt is accumulated in a second solution as a byproduct; once that is full the
/// excess is discarded. Toggled by activation, needs APC power and a <see cref="SeawaterIntakeComponent"/>.
/// </summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class DesalinatorComponent : Component
{
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public bool Enabled;

    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public bool RequiresPower = true;

    /// <summary>Solution that receives fresh water.</summary>
    [DataField]
    public string WaterSolution = "tank";

    /// <summary>Solution that receives salt.</summary>
    [DataField]
    public string BrineSolution = "brine";

    /// <summary>Fresh water produced per second, in units.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float WaterRate = 5f;

    /// <summary>Salt produced per second, in units.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float SaltRate = 0.5f;

    /// <summary>Water level removed per second while running.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float WaterPerSecond = 0.05f;

    [DataField]
    public float Interval = 1f;

    [ViewVariables]
    public bool Running;

    [DataField, AutoPausedField]
    public TimeSpan NextUpdate;
}
