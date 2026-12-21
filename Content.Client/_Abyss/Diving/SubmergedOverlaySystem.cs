using Robust.Client.Graphics;
using Robust.Client.Player;

namespace Content.Client._Abyss.Diving;

public sealed class SubmergedOverlaySystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlayMan = default!;
    [Dependency] private IPlayerManager _player = default!;

    public override void Initialize()
    {
        base.Initialize();
        _overlayMan.AddOverlay(new SubmergedOverlay(EntityManager, _player));
    }

    public override void Shutdown()
    {
        base.Shutdown();
        _overlayMan.RemoveOverlay<SubmergedOverlay>();
    }
}
