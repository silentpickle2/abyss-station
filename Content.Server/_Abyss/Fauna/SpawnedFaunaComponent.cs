namespace Content.Server._Abyss.Fauna;

/// <summary>
/// Marks a mob created by <see cref="FaunaSpawnSystem"/>. Only marked mobs count against the caps and are
/// despawned when no player is nearby.
/// </summary>
[RegisterComponent]
public sealed partial class SpawnedFaunaComponent : Component;
