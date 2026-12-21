using Robust.Shared.GameStates;

namespace Content.Shared._Abyss.Flood;

/// <summary>
/// Networked marker for ocean maps. The server-only OceanMapComponent holds the simulation settings;
/// this marker exists so that clients can predict swimming and draw underwater visuals.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class OceanWaterComponent : Component;
