using Robust.Shared.Prototypes;

namespace Content.Shared._Abyss.Depth;

/// <summary>
/// A named band of ocean depth, such as Shelf or Abyss. A depth belongs to the zone with the
/// highest <see cref="MinDepth"/> that is not above it.
/// </summary>
[Prototype]
public sealed partial class DepthZonePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>Localized display name.</summary>
    [DataField(required: true)]
    public LocId Name;

    /// <summary>Depth in meters at which the zone starts.</summary>
    [DataField(required: true)]
    public float MinDepth;

    /// <summary>Depth in meters at which the zone ends. Informational; zones are looked up by MinDepth.</summary>
    [DataField]
    public float MaxDepth = float.PositiveInfinity;

    /// <summary>Ambient light multiplier, 1 is full daylight and 0 is pitch black.</summary>
    [DataField]
    public float AmbientLight = 1f;
}
