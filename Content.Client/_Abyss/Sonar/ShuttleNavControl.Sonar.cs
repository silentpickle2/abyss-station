using System.Numerics;
using Content.Shared._Abyss.Sonar;
using Robust.Client.Graphics;
using Robust.Shared.Timing;

namespace Content.Client.Shuttles.UI;

// Abyss: sonar styling for the shuttle radar on ocean maps. Hooks are called from ShuttleNavControl.Draw.
public sealed partial class ShuttleNavControl
{
    [Dependency] private IGameTiming _abyssTiming = default!;

    private static readonly Color SonarBackground = new(0.01f, 0.07f, 0.09f, 0.92f);
    private static readonly Color SonarPassiveVeil = new(0.0f, 0.05f, 0.06f, 0.35f);
    private static readonly Color SonarTint = new(0.1f, 0.9f, 0.7f, 0.07f);
    private static readonly Color SonarText = new(0.35f, 0.95f, 0.8f, 1f);

    private bool _abyssWasPinging;

    private SonarConsoleComponent? GetSonar()
    {
        if (_consoleEntity is not { } console)
            return null;

        return EntManager.TryGetComponent(console, out SonarConsoleComponent? sonar) ? sonar : null;
    }

    /// <summary>
    /// Whether the controlling console is sonar-equipped (on an ocean map).
    /// </summary>
    public bool IsSonar => GetSonar() != null;

    /// <summary>
    /// Draws the sonar background. Called right after the normal backing.
    /// </summary>
    private void AbyssSonarPreDraw(DrawingHandleScreen handle)
    {
        var sonar = GetSonar();
        if (sonar == null)
        {
            _abyssWasPinging = false;
            return;
        }

        var pinging = _abyssTiming.CurTime < sonar.ActiveUntil;

        // Zoom out to the new maximum when a ping starts so the extra range is visible.
        if (pinging && !_abyssWasPinging)
            ActualRadarRange = WorldMaxRange;

        _abyssWasPinging = pinging;

        handle.DrawRect(new UIBox2(Vector2.Zero, PixelSize), SonarBackground);
    }

    /// <summary>
    /// Dims returns in passive mode, tints everything green and draws the header.
    /// </summary>
    private void AbyssSonarPostDraw(DrawingHandleScreen handle)
    {
        var sonar = GetSonar();
        if (sonar == null)
            return;

        var area = new UIBox2(Vector2.Zero, PixelSize);
        var pinging = _abyssTiming.CurTime < sonar.ActiveUntil;

        if (!pinging)
            handle.DrawRect(area, SonarPassiveVeil);

        handle.DrawRect(area, SonarTint);

        var mode = Loc.GetString(pinging ? "sonar-mode-active" : "sonar-mode-passive");
        var text = $"{Loc.GetString("sonar-header")} - {mode}";
        handle.DrawString(Font, new Vector2(8f, 6f) * UIScale, text, UIScale, SonarText);
    }
}
