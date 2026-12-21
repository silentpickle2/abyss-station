namespace Content.Shared._Abyss.Noise;

/// <summary>
/// Periodically records the loudest noise this entity can hear. AI reads
/// <see cref="LastHeardSource"/> and <see cref="LastHeardLevel"/>, for example to steer towards a noise.
/// </summary>
[RegisterComponent]
public sealed partial class NoiseListenerComponent : Component
{
    /// <summary>
    /// Maximum distance in meters at which noises can be heard.
    /// </summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float HearingRange = 80f;

    /// <summary>
    /// Seconds between listening updates.
    /// </summary>
    [DataField]
    public float Interval = 1f;

    [ViewVariables]
    public EntityUid? LastHeardSource;

    [ViewVariables]
    public float LastHeardLevel;

    [ViewVariables]
    public TimeSpan NextUpdate;
}
