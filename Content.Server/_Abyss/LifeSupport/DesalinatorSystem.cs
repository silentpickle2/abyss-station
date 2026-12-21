using Content.Server.Power.Components;
using Content.Shared._Abyss.LifeSupport;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.FixedPoint;
using Content.Shared.Interaction;
using Content.Shared.Popups;
using Robust.Server.GameObjects;
using Robust.Shared.Timing;

namespace Content.Server._Abyss.LifeSupport;

/// <summary>
/// Drives <see cref="DesalinatorComponent"/>: toggling by activation and fresh water production.
/// </summary>
public sealed class DesalinatorSystem : EntitySystem
{
    [Dependency] private SharedSolutionContainerSystem _solutions = default!;
    [Dependency] private SeawaterIntakeSystem _intake = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private PointLightSystem _light = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<DesalinatorComponent, ActivateInWorldEvent>(OnActivate);
    }

    private void OnActivate(Entity<DesalinatorComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled || !args.Complex)
            return;

        args.Handled = true;
        SetEnabled(ent, !ent.Comp.Enabled);
        var msg = ent.Comp.Enabled ? "abyss-lifesupport-switched-on" : "abyss-lifesupport-switched-off";
        _popup.PopupEntity(Loc.GetString(msg), ent, args.User);
    }

    public void SetEnabled(Entity<DesalinatorComponent> ent, bool enabled)
    {
        ent.Comp.Enabled = enabled;
        ent.Comp.NextUpdate = _timing.CurTime;
        UpdateLight(ent, IsPowered(ent) && enabled);
    }

    private bool IsPowered(Entity<DesalinatorComponent> ent)
    {
        return !ent.Comp.RequiresPower || TryComp(ent, out ApcPowerReceiverComponent? receiver) && receiver.Powered;
    }

    private void UpdateLight(Entity<DesalinatorComponent> ent, bool running)
    {
        ent.Comp.Running = running;
        if (TryComp(ent, out PointLightComponent? light))
            _light.SetEnabled(ent, running, light);
    }

    public override void Update(float frameTime)
    {
        var query = EntityQueryEnumerator<DesalinatorComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (_timing.CurTime < comp.NextUpdate)
                continue;

            comp.NextUpdate = _timing.CurTime + TimeSpan.FromSeconds(comp.Interval);
            var ent = new Entity<DesalinatorComponent>(uid, comp);

            var active = comp.Enabled && IsPowered(ent);
            if (active != comp.Running)
                UpdateLight(ent, active);

            if (!active)
                continue;

            if (!_solutions.TryGetSolution(uid, comp.WaterSolution, out var tank, out var tankSol))
                continue;

            // Do not draw seawater while the tank is full.
            if (tankSol.AvailableVolume <= FixedPoint2.Zero)
                continue;

            if (!_intake.TryDraw(uid, comp.WaterPerSecond * comp.Interval))
                continue;

            _solutions.TryAddReagent(tank.Value, "Water", FixedPoint2.New(comp.WaterRate * comp.Interval));

            // The salt byproduct is discarded once its container is full.
            if (_solutions.TryGetSolution(uid, comp.BrineSolution, out var brine))
                _solutions.TryAddReagent(brine.Value, "TableSalt", FixedPoint2.New(comp.SaltRate * comp.Interval));
        }
    }
}
