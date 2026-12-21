using Robust.Shared.Serialization;
using Content.Shared.DoAfter;

namespace Content.Shared._Abyss.Flood;

/// <summary>
/// A watertight door that resists being opened against a large water level difference between its two sides.
/// Opening it then needs a long DoAfter ("forcing" it) and cannot be done by remote signal.
/// </summary>
[RegisterComponent]
public sealed partial class WatertightBulkheadComponent : Component
{
    /// <summary>Water level difference (0..1) across the door above which opening is hard.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float MaxLevelDifference = 0.5f;

    /// <summary>Seconds it takes to force the door open against the pressure.</summary>
    [DataField, ViewVariables(VVAccess.ReadWrite)]
    public float ForceOpenDelay = 8f;

    /// <summary>Set while a finished DoAfter lets the next open attempt through.</summary>
    [ViewVariables]
    public bool ForcingOpen;
}

[Serializable, NetSerializable]
public sealed partial class BulkheadForceOpenDoAfterEvent : SimpleDoAfterEvent;
