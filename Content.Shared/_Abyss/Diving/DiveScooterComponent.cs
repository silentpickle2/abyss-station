using Robust.Shared.GameStates;

namespace Content.Shared._Abyss.Diving;

/// <summary>
/// A held propulsion device. While toggled on (ItemToggle) and held by a swimming mob, it multiplies
/// swim speed. Battery drain comes from the PowerCellDraw and ToggleCellDraw components on the same entity.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class DiveScooterComponent : Component
{
    /// <summary>Swim speed multiplier while active.</summary>
    [DataField]
    public float SpeedMultiplier = 1.8f;
}
