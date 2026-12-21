namespace Content.Shared._Abyss.Diving;

/// <summary>
/// Present on a mob that is currently swimming (off-grid on an ocean map).
/// Added and removed by <see cref="SwimmingSystem"/> on both server and client; not networked.
/// </summary>
[RegisterComponent]
public sealed partial class SwimmingComponent : Component
{
    /// <summary>True if the mob wears <see cref="HeavyDiverComponent"/> gear and sinks instead of floating.</summary>
    public bool Heavy;
}
