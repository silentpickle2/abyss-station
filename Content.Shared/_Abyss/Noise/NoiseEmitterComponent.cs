namespace Content.Shared._Abyss.Noise;

/// <summary>
/// Makes an entity give off noise that fauna and other listeners can hear. The current noise is the
/// continuous <see cref="BaseNoise"/> (while <see cref="Active"/>) plus any decaying spike.
/// </summary>
[RegisterComponent]
public sealed partial class NoiseEmitterComponent : Component
{
    /// <summary>
    /// Continuous noise while <see cref="Active"/> is set. Roughly 0 to 100.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float BaseNoise;

    /// <summary>
    /// Distance in meters at which the noise has faded to nothing.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float Radius = 30f;

    /// <summary>
    /// Whether the continuous noise is currently being produced.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public bool Active = true;

    /// <summary>
    /// Current short-lived noise spike on top of the base noise. Decays linearly to zero.
    /// </summary>
    [ViewVariables]
    public float Spike;

    /// <summary>
    /// How much of <see cref="Spike"/> is lost per second.
    /// </summary>
    [ViewVariables]
    public float SpikeDecayRate;
}
