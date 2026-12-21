using Robust.Shared.GameStates;

namespace Content.Shared._Abyss.Bends;

/// <summary>
/// A powered chamber with a strap. Anyone buckled into it loses nitrogen load quickly and the bends clear.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class HyperbaricChamberComponent : Component
{
    /// <summary>Load removed per second from a buckled patient (a full load clears in about 30 s).</summary>
    [DataField]
    public float TreatRate = 0.035f;
}
