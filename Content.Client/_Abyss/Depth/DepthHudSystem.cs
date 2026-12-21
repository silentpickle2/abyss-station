using Content.Shared._Abyss.Depth;
using Robust.Client.Player;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Map.Components;

namespace Content.Client._Abyss.Depth;

/// <summary>
/// Small HUD label showing the depth in meters and the zone name while on an ocean map. The text turns yellow
/// near the crush rating of the player's gear (or the hull when inside a grid) and red below it.
/// </summary>
public sealed class DepthHudSystem : EntitySystem
{
    [Dependency] private IUserInterfaceManager _ui = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private OceanDepthSystem _depth = default!;
    [Dependency] private CrushRatingSystem _rating = default!;

    private Label? _label;

    public override void Initialize()
    {
        base.Initialize();
        _label = new Label
        {
            HorizontalAlignment = Control.HAlignment.Center,
            VerticalAlignment = Control.VAlignment.Top,
            Margin = new Thickness(0, 36, 0, 0),
            Visible = false,
        };
        _ui.WindowRoot.AddChild(_label);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _label?.Orphan();
        _label = null;
    }

    public override void FrameUpdate(float frameTime)
    {
        if (_label == null)
            return;

        if (_player.LocalEntity is not { } uid
            || _depth.GetDepth(uid) is not { } depth)
        {
            _label.Visible = false;
            return;
        }

        var zone = _depth.GetZone(depth);
        var zoneName = zone == null ? string.Empty : Loc.GetString(zone.Name);
        _label.Text = Loc.GetString("abyss-depth-hud", ("depth", (int) depth), ("zone", zoneName));

        var gridUid = Transform(uid).GridUid;
        float? rating = gridUid != null && HasComp<MapGridComponent>(gridUid)
            ? _rating.GetGridRating(gridUid.Value)
            : _rating.GetDiverRating(uid);

        var color = Color.White;
        if (rating is { } r)
        {
            if (depth > r)
                color = Color.Red;
            else if (depth > r * 0.85f)
                color = Color.Yellow;
        }

        _label.FontColorOverride = color;
        _label.Visible = true;
    }
}
