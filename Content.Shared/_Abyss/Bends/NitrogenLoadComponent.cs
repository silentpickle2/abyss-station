using Robust.Shared.GameStates;

namespace Content.Shared._Abyss.Bends;

/// <summary>
/// Dissolved nitrogen of a diver (0..1) and the severity of any decompression sickness. Driven by
/// the server <c>BendsSystem</c>; the values are networked so the HUD alerts can show them.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class NitrogenLoadComponent : Component
{
    /// <summary>Current load, 0 (clean) to 1 (saturated).</summary>
    [DataField, AutoNetworkedField]
    public float Load;

    /// <summary>0 = healthy, 1 = joint pain, 2 = dizziness, 3 = serious.</summary>
    [DataField, AutoNetworkedField]
    public byte Severity;

    /// <summary>Load gained per second at the base rate. Scaled up with depth.</summary>
    [DataField]
    public float GainRate = 0.01f;

    /// <summary>Load lost per second when out of the water or below the target load.</summary>
    [DataField]
    public float OffgasRate = 0.005f;

    /// <summary>Load needed for a fast ascent to cause the bends.</summary>
    [DataField]
    public float BendsThreshold = 0.3f;

    /// <summary>Once load falls below this, the bends clear by themselves.</summary>
    [DataField]
    public float ClearLoad = 0.1f;

    /// <summary>Pressure depth (meters) seen on the previous tick. Server only.</summary>
    public float LastPressureDepth;

    /// <summary>Seconds until the next symptom popup. Server only.</summary>
    public float PopupCooldown;
}
