using Content.Server.Atmos.EntitySystems;
using Content.Server.NodeContainer.EntitySystems;
using Content.Server.NodeContainer.Nodes;
using Content.Server.Power.Components;
using Content.Shared._Abyss.LifeSupport;
using Content.Shared.Atmos;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Robust.Server.GameObjects;
using Robust.Shared.Timing;

namespace Content.Server._Abyss.LifeSupport;

/// <summary>
/// Drives <see cref="ElectrolyzerComponent"/>: toggling by activation and oxygen output into the pipe net.
/// </summary>
public sealed class ElectrolyzerSystem : EntitySystem
{
    [Dependency] private AtmosphereSystem _atmos = default!;
    [Dependency] private NodeContainerSystem _nodes = default!;
    [Dependency] private SeawaterIntakeSystem _intake = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private PointLightSystem _light = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ElectrolyzerComponent, ActivateInWorldEvent>(OnActivate);
    }

    private void OnActivate(Entity<ElectrolyzerComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        args.Handled = true;
        SetEnabled(ent, !ent.Comp.Enabled);
        var msg = ent.Comp.Enabled ? "abyss-lifesupport-switched-on" : "abyss-lifesupport-switched-off";
        _popup.PopupEntity(Loc.GetString(msg), ent, args.User);
    }

    public void SetEnabled(Entity<ElectrolyzerComponent> ent, bool enabled)
    {
        ent.Comp.Enabled = enabled;
        ent.Comp.NextUpdate = _timing.CurTime;
        UpdateLight(ent, IsPowered(ent) && enabled);
    }

    private bool IsPowered(Entity<ElectrolyzerComponent> ent)
    {
        return !ent.Comp.RequiresPower || TryComp(ent, out ApcPowerReceiverComponent? receiver) && receiver.Powered;
    }

    private void UpdateLight(Entity<ElectrolyzerComponent> ent, bool running)
    {
        ent.Comp.Running = running;
        if (TryComp(ent, out PointLightComponent? light))
            _light.SetEnabled(ent, running, light);
    }

    public override void Update(float frameTime)
    {
        var query = EntityQueryEnumerator<ElectrolyzerComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (_timing.CurTime < comp.NextUpdate)
                continue;

            comp.NextUpdate = _timing.CurTime + TimeSpan.FromSeconds(comp.Interval);
            var ent = new Entity<ElectrolyzerComponent>(uid, comp);

            var active = comp.Enabled && IsPowered(ent);
            if (active != comp.Running)
                UpdateLight(ent, active);

            if (!active)
                continue;

            if (!_nodes.TryGetNode(uid, comp.OutputNode, out PipeNode? node))
                continue;

            if (node.Air.Pressure >= comp.MaxPressure)
                continue;

            if (!_intake.TryDraw(uid, comp.WaterPerSecond * comp.Interval))
                continue;

            var gas = new GasMixture(1) { Temperature = comp.OutputTemperature };
            gas.SetMoles(Gas.Oxygen, comp.OxygenRate * comp.Interval);
            _atmos.Merge(node.Air, gas);
        }
    }
}
