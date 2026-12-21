using Content.Shared._Abyss.Depth;
using Robust.Shared.Prototypes;

namespace Content.Shared._Abyss.Fauna;

/// <summary>
/// Weighted fauna spawn table per depth zone, used by the ambient fauna spawner.
/// </summary>
[Prototype("faunaTable")]
public sealed partial class FaunaTablePrototype : IPrototype
{
    /// <summary>Id of the table used by the ambient spawner.</summary>
    public const string DefaultId = "AbyssFaunaTable";

    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>Spawn entries by depth zone.</summary>
    [DataField(required: true)]
    public Dictionary<ProtoId<DepthZonePrototype>, List<FaunaSpawnEntry>> Zones = new();
}

/// <summary>One weighted entry of a <see cref="FaunaTablePrototype"/> zone.</summary>
[DataDefinition]
public sealed partial class FaunaSpawnEntry
{
    [DataField(required: true)]
    public EntProtoId Proto;

    [DataField]
    public float Weight = 1f;
}
