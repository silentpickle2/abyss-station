namespace Content.Server._Abyss.Depth;

/// <summary>
/// Tracks how long a diver has been below their crush rating. Added and removed by <see cref="DiverCrushSystem"/>.
/// </summary>
[RegisterComponent]
public sealed partial class DiverCrushComponent : Component
{
    /// <summary>Seconds spent below the rating.</summary>
    public float TimeOver;

    /// <summary>Seconds until the next warning popup may show.</summary>
    public float WarningCooldown;
}
