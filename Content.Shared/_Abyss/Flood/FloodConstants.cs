namespace Content.Shared._Abyss.Flood;

/// <summary>
/// Shared constants for the Abyss flood system.
/// Water level is a per-tile fraction from 0 (dry) to 1 (completely flooded).
/// </summary>
public static class FloodConstants
{
    /// <summary>
    /// Number of discrete steps water level is quantized to when networked to clients.
    /// A networked level of <see cref="NetworkLevels"/> means fully flooded.
    /// </summary>
    public const byte NetworkLevels = 16;

    /// <summary>
    /// Water level at or above which a standing mob's head is underwater and it cannot breathe tile air.
    /// </summary>
    public const float SubmergedThreshold = 0.9f;

    /// <summary>
    /// Water level below which a tile is considered dry for gameplay and visuals.
    /// </summary>
    public const float DryThreshold = 0.01f;

    /// <summary>
    /// Converts a 0..1 water level into its quantized network value.
    /// </summary>
    public static byte Quantize(float level)
    {
        if (level < DryThreshold)
            return 0;

        var q = (int) MathF.Ceiling(Math.Clamp(level, 0f, 1f) * NetworkLevels);
        return (byte) Math.Clamp(q, 1, NetworkLevels);
    }
}
