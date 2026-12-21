namespace Content.Shared._Abyss.LifeSupport;

/// <summary>
/// Splits seawater into oxygen, pushed into the pipe node named <see cref="OutputNode"/>.
/// Toggled by activation, needs APC power and a <see cref="SeawaterIntakeComponent"/>.
/// </summary>
/// <remarks>
/// Hydrogen does not exist as a gas in this codebase, so the hydrogen byproduct is skipped.
/// </remarks>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class ElectrolyzerComponent : Component
{
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public bool Enabled;

    /// <summary>If true the machine only works while it receives APC power.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public bool RequiresPower = true;

    /// <summary>Name of the pipe node oxygen is output to.</summary>
    [DataField]
    public string OutputNode = "pipe";

    /// <summary>Oxygen produced per second, in moles.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float OxygenRate = 1f;

    /// <summary>Output stops while the connected pipe net is above this pressure (kPa).</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float MaxPressure = 1000f;

    /// <summary>Temperature of the produced gas (K).</summary>
    [DataField]
    public float OutputTemperature = 293.15f;

    /// <summary>Water level removed per second while running.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float WaterPerSecond = 0.02f;

    /// <summary>Seconds between steps.</summary>
    [DataField]
    public float Interval = 1f;

    [ViewVariables]
    public bool Running;

    [DataField, AutoPausedField]
    public TimeSpan NextUpdate;
}
