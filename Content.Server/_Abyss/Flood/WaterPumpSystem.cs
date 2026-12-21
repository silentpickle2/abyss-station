using Content.Server.Power.Components;
using Content.Shared._Abyss.Flood;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Robust.Server.GameObjects;
using Robust.Shared.Map.Components;
using Robust.Shared.Timing;

namespace Content.Server._Abyss.Flood;

/// <summary>
/// Drives <see cref="WaterPumpComponent"/>: toggling by activation and periodic draining through
/// <see cref="FloodSystem.RemoveWater"/>.
/// </summary>
public sealed class WaterPumpSystem : EntitySystem
{
    [Dependency] private FloodSystem _flood = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedTransformSystem _xform = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private PointLightSystem _light = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WaterPumpComponent, ActivateInWorldEvent>(OnActivate);
    }

    private void OnActivate(Entity<WaterPumpComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        args.Handled = true;
        SetEnabled(ent, !ent.Comp.Enabled);

        var msg = ent.Comp.Enabled ? "abyss-pump-switched-on" : "abyss-pump-switched-off";
        _popup.PopupEntity(Loc.GetString(msg), ent, args.User);
    }

    public void SetEnabled(Entity<WaterPumpComponent> ent, bool enabled)
    {
        ent.Comp.Enabled = enabled;
        ent.Comp.NextUpdate = _timing.CurTime;
        UpdateLight(ent);
    }

    private void UpdateLight(Entity<WaterPumpComponent> ent)
    {
        var running = IsRunning(ent);
        ent.Comp.Running = running;
        if (TryComp(ent, out PointLightComponent? light))
            _light.SetEnabled(ent, running, light);
    }

    private bool IsRunning(Entity<WaterPumpComponent> ent)
    {
        if (!ent.Comp.Enabled)
            return false;

        if (!ent.Comp.RequiresPower)
            return true;

        // Fixed pumps with no power receiver are treated as unpowered.
        return TryComp(ent, out ApcPowerReceiverComponent? receiver) && receiver.Powered;
    }

    public override void Update(float frameTime)
    {
        var query = EntityQueryEnumerator<WaterPumpComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var pump, out var xform))
        {
            if (_timing.CurTime < pump.NextUpdate)
                continue;

            pump.NextUpdate = _timing.CurTime + TimeSpan.FromSeconds(pump.Interval);
            var ent = new Entity<WaterPumpComponent>(uid, pump);

            var running = IsRunning(ent);
            if (running != pump.Running)
                UpdateLight(ent);

            if (!running || xform.GridUid is not { } gridUid || !TryComp(gridUid, out MapGridComponent? grid))
                continue;

            var center = _map.WorldToTile(gridUid, grid, _xform.GetWorldPosition(xform));
            var amount = pump.RemovalRate * pump.Interval;
            for (var x = -pump.Radius; x <= pump.Radius; x++)
            {
                for (var y = -pump.Radius; y <= pump.Radius; y++)
                {
                    _flood.RemoveWater(gridUid, center + new Vector2i(x, y), amount);
                }
            }
        }
    }
}
