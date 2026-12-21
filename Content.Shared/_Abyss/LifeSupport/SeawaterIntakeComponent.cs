namespace Content.Shared._Abyss.LifeSupport;

/// <summary>
/// Lets a machine draw seawater. The rule is deliberately simple:
/// <list type="number">
/// <item>If the machine's own tile or one of its four cardinal neighbour tiles holds at least
/// <see cref="MinLevel"/> water, the draw removes water from the wettest of those tiles
/// (via the flood API, so running a machine in a flooded room also drains it; ocean source tiles are infinite).</item>
/// <item>Otherwise, on an ocean map, the machine has water if it is off a grid or one of its four cardinal
/// neighbours is open sea (an empty tile with no floor).</item>
/// </list>
/// </summary>
[RegisterComponent]
public sealed partial class SeawaterIntakeComponent : Component
{
    /// <summary>Minimum water level (0..1) a tile needs to count as a water source.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float MinLevel = 0.1f;
}
