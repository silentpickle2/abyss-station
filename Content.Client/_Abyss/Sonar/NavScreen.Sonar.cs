using Content.Shared._Abyss.Sonar;
using Content.Shared.Shuttles.BUIStates;
using Content.Shared.Shuttles.Components;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Timing;

namespace Content.Client.Shuttles.UI;

// Abyss: sonar ping button and helm noise meter, built in code and shown only on ocean maps.
public sealed partial class NavScreen
{
    [Dependency] private IGameTiming _abyssTiming = default!;

    private BoxContainer? _sonarBox;
    private Button? _pingButton;
    private ProgressBar? _noiseBar;
    private Label? _noiseLabel;
    private string? _originalDisplayLabel;

    private void AbyssSonarInitialize()
    {
        _pingButton = new Button
        {
            Text = Loc.GetString("sonar-ping-button"),
            ToolTip = Loc.GetString("sonar-ping-tooltip"),
            HorizontalExpand = true,
            Margin = new Thickness(0, 0, 0, 3),
        };
        _pingButton.OnPressed += _ =>
        {
            if (_consoleEntity is { } console)
                _entManager.System<SharedUserInterfaceSystem>().ClientSendUiMessage(console, ShuttleConsoleUiKey.Key, new SonarPingMessage());
        };

        _noiseLabel = new Label { HorizontalExpand = true };
        _noiseBar = new ProgressBar
        {
            MinValue = 0f,
            MaxValue = 100f,
            MinHeight = 14,
            HorizontalExpand = true,
            Margin = new Thickness(0, 0, 0, 3),
        };

        _sonarBox = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical,
            HorizontalExpand = true,
            Margin = new Thickness(3),
            Visible = false,
        };
        _sonarBox.AddChild(_pingButton);
        _sonarBox.AddChild(new Label { Text = Loc.GetString("sonar-noise-label") });
        _sonarBox.AddChild(_noiseBar);
        _sonarBox.AddChild(_noiseLabel);

        // Place the sonar controls right below the header.
        RightDisplayNav.AddChild(_sonarBox);
        _sonarBox.SetPositionInParent(1);
    }

    private void AbyssSonarUpdate()
    {
        SonarConsoleComponent? sonar = null;
        if (_consoleEntity is { } console)
            _entManager.TryGetComponent(console, out sonar);

        var isSonar = sonar != null;
        if (_sonarBox == null || _pingButton == null || _noiseBar == null || _noiseLabel == null)
            return;

        if (_sonarBox.Visible != isSonar)
        {
            _sonarBox.Visible = isSonar;
            _originalDisplayLabel ??= NavDisplayLabel.Text;
            NavDisplayLabel.Text = isSonar ? Loc.GetString("sonar-header") : _originalDisplayLabel;
        }

        if (sonar == null)
            return;

        var remaining = sonar.NextPing - _abyssTiming.CurTime;
        var ready = remaining <= TimeSpan.Zero;
        _pingButton.Disabled = !ready;
        _pingButton.Text = ready
            ? Loc.GetString("sonar-ping-button")
            : Loc.GetString("sonar-ping-button-cooldown", ("seconds", (int) Math.Ceiling(remaining.TotalSeconds)));

        var level = sonar.NoiseLevel;
        var label = level < 25f ? "sonar-noise-quiet" : level < 60f ? "sonar-noise-moderate" : "sonar-noise-loud";
        _noiseBar.Value = level;
        _noiseLabel.Text = Loc.GetString("sonar-noise-value", ("level", (int) level), ("label", Loc.GetString(label)));
    }
}
