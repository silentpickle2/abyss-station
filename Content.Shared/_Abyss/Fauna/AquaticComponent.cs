using Content.Shared.Damage;
using Robust.Shared.GameStates;

namespace Content.Shared._Abyss.Fauna;

/// <summary>
/// The mob breathes water, not air. While the water level at its position is below
/// <see cref="WaterThreshold"/> it slowly suffocates and moves slower. Mobs with this component should not
/// have a <c>Respirator</c>.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class AquaticComponent : Component
{
    /// <summary>Minimum water level (0..1) the mob needs to be comfortable.</summary>
    [DataField, AutoNetworkedField]
    public float WaterThreshold = 0.5f;

    /// <summary>Damage dealt per second while out of water.</summary>
    [DataField(required: true)]
    public DamageSpecifier DryDamage = default!;

    /// <summary>Movement speed multiplier while out of water.</summary>
    [DataField, AutoNetworkedField]
    public float DrySpeedMultiplier = 0.4f;

    /// <summary>True while the mob is out of water. Maintained by the server.</summary>
    [DataField, AutoNetworkedField]
    public bool Dry;
}
