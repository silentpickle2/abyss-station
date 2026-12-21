using Robust.Shared.GameStates;

namespace Content.Shared._Abyss.Diving;

/// <summary>
/// On weighted gear (heavy diving suit, weight belt). While any worn item has this component the wearer
/// sinks: they are not weightless in open water, so they walk with normal ground friction and get no swim
/// propulsion (including fins and dive scooters).
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class HeavyDiverComponent : Component;
