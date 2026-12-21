using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._Abyss.Sonar;

/// <summary>
/// Added at runtime to radar consoles on ocean maps. Turns the radar into sonar with a passive
/// reduced range and a temporary active ping with a longer range.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true), AutoGenerateComponentPause]
public sealed partial class SonarConsoleComponent : Component
{
    /// <summary>
    /// Range of the console before sonar took over, restored when leaving an ocean map.
    /// </summary>
    [ViewVariables]
    public float BaseRange;

    [DataField]
    public float PassiveRangeFactor = 0.6f;

    [DataField]
    public float ActiveRangeFactor = 1.5f;

    [DataField]
    public TimeSpan PingDuration = TimeSpan.FromSeconds(5);

    [DataField]
    public TimeSpan PingCooldown = TimeSpan.FromSeconds(8);

    /// <summary>
    /// Noise spike peak produced by a ping.
    /// </summary>
    [DataField]
    public float PingNoise = 80f;

    [DataField]
    public float PingNoiseRadius = 120f;

    /// <summary>
    /// Time until which the ping is active.
    /// </summary>
    [DataField, AutoNetworkedField, AutoPausedField]
    public TimeSpan ActiveUntil;

    /// <summary>
    /// Earliest time the next ping can be sent.
    /// </summary>
    [DataField, AutoNetworkedField, AutoPausedField]
    public TimeSpan NextPing;

    /// <summary>
    /// Aggregate noise of the console's grid, shown on the helm.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float NoiseLevel;
}

/// <summary>
/// Sent by the console UI to request an active sonar ping.
/// </summary>
[Serializable, NetSerializable]
public sealed class SonarPingMessage : BoundUserInterfaceMessage;
