using Content.Shared._Abyss.Diving;
using Content.Shared._Abyss.Flood;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Shared.Enums;

namespace Content.Client._Abyss.Diving;

/// <summary>
/// Tints the whole view blue-green while the local player is underwater: swimming in open water,
/// or standing on a grid tile whose networked water level is at or above the submerged threshold.
/// </summary>
public sealed class SubmergedOverlay : Overlay
{
    private static readonly Color Tint = new(0.04f, 0.32f, 0.38f, 0.38f);

    private readonly IEntityManager _entManager;
    private readonly IPlayerManager _player;
    private readonly SharedFloodOverlaySystem _flood;
    private readonly SharedTransformSystem _xform;

    public override OverlaySpace Space => OverlaySpace.ScreenSpace;

    public SubmergedOverlay(IEntityManager entManager, IPlayerManager player)
    {
        _entManager = entManager;
        _player = player;
        _flood = entManager.System<SharedFloodOverlaySystem>();
        _xform = entManager.System<SharedTransformSystem>();
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        return _player.LocalEntity is { } uid && IsSubmerged(uid);
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        args.ScreenHandle.DrawRect(args.ViewportBounds, Tint);
    }

    private bool IsSubmerged(EntityUid uid)
    {
        if (_entManager.HasComponent<SwimmingComponent>(uid))
            return true;

        var xform = _entManager.GetComponent<TransformComponent>(uid);
        if (xform.GridUid is not { } grid
            || !_entManager.TryGetComponent(grid, out Robust.Shared.Map.Components.MapGridComponent? gridComp))
        {
            return false;
        }

        var tile = _xform.GetGridTilePositionOrDefault((uid, xform), gridComp);
        return _flood.GetNetworkedLevel(grid, tile) >= FloodConstants.SubmergedThreshold;
    }
}
