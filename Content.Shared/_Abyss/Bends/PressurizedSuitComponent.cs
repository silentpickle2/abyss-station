using Robust.Shared.GameStates;

namespace Content.Shared._Abyss.Bends;

/// <summary>
/// On a worn suit that holds the wearer at one atmosphere. The wearer gains no nitrogen load.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class PressurizedSuitComponent : Component;
