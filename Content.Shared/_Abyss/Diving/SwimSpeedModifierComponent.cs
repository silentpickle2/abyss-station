using Robust.Shared.GameStates;

namespace Content.Shared._Abyss.Diving;

/// <summary>
/// Placed on footwear (swim fins). Multiplies swim speed while worn in the shoes slot.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class SwimSpeedModifierComponent : Component
{
    [DataField]
    public float Modifier = 1.5f;
}
