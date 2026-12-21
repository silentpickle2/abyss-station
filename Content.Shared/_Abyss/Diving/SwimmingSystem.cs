using Content.Shared._Abyss.Flood;
using Content.Shared.CCVar;
using Content.Shared.Gravity;
using Content.Shared.Hands;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Item.ItemToggle;
using Content.Shared.Item.ItemToggle.Components;
using Content.Shared.Inventory;
using Content.Shared.Inventory.Events;
using Content.Shared.Movement.Components;
using Content.Shared.Movement.Events;
using Content.Shared.Movement.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Physics.Components;
using Robust.Shared.Timing;

namespace Content.Shared._Abyss.Diving;

/// <summary>
/// Lets mobs swim off-grid on ocean maps. Swimmers are weightless (so they ignore map gravity), can always
/// propel themselves, move slower than walking and stop quickly when input stops.
/// Runs on both server and client so movement is predicted.
/// </summary>
public sealed class SwimmingSystem : EntitySystem
{
    /// <summary>Swim speed as a fraction of base walk/sprint speed.</summary>
    public const float SwimSpeedFraction = 0.6f;

    /// <summary>Acceleration while swimming and providing input.</summary>
    public const float SwimAcceleration = 10f;

    /// <summary>Drag applied while swimming. High values stop the swimmer quickly.</summary>
    public const float SwimFriction = 10f;

    [Dependency] private SharedGravitySystem _gravity = default!;
    [Dependency] private MovementSpeedModifierSystem _speed = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private ItemToggleSystem _toggle = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;

    private readonly List<EntityUid> _pendingRefresh = new();
    private EntityQuery<OceanWaterComponent> _oceanQuery;
    private EntityQuery<SwimmingComponent> _swimQuery;

    public override void Initialize()
    {
        base.Initialize();

        _oceanQuery = GetEntityQuery<OceanWaterComponent>();
        _swimQuery = GetEntityQuery<SwimmingComponent>();

        SubscribeLocalEvent<MovementSpeedModifierComponent, MoveEvent>(OnMove);
        SubscribeLocalEvent<MovementSpeedModifierComponent, ComponentStartup>(OnSpeedStartup);
        SubscribeLocalEvent<OceanWaterComponent, ComponentStartup>(OnOceanStartup);

        SubscribeLocalEvent<SwimmingComponent, IsWeightlessEvent>(OnIsWeightless);
        SubscribeLocalEvent<SwimmingComponent, CanWeightlessMoveEvent>(OnCanWeightlessMove);
        SubscribeLocalEvent<SwimmingComponent, RefreshWeightlessModifiersEvent>(OnRefreshModifiers);

        SubscribeLocalEvent<SwimSpeedModifierComponent, GotEquippedEvent>(OnEquipped);
        SubscribeLocalEvent<SwimSpeedModifierComponent, GotUnequippedEvent>(OnUnequipped);

        // Abyss: heavy gear and dive scooters.
        SubscribeLocalEvent<HeavyDiverComponent, GotEquippedEvent>(OnHeavyEquipped);
        SubscribeLocalEvent<HeavyDiverComponent, GotUnequippedEvent>(OnHeavyUnequipped);
        SubscribeLocalEvent<DiveScooterComponent, GotEquippedHandEvent>(OnScooterHandEquipped);
        SubscribeLocalEvent<DiveScooterComponent, GotUnequippedHandEvent>(OnScooterHandUnequipped);
        SubscribeLocalEvent<DiveScooterComponent, ItemToggledEvent>(OnScooterToggled);
    }

    /// <summary>
    /// True if the entity is directly on an ocean map without a grid underneath it.
    /// </summary>
    public bool IsInOpenWater(EntityUid uid, TransformComponent? xform = null)
    {
        if (!Resolve(uid, ref xform, false))
            return false;

        return xform.GridUid == null
            && xform.MapUid is { } map
            && xform.ParentUid == map
            && _oceanQuery.HasComp(map);
    }

    public bool IsSwimming(EntityUid uid)
    {
        return _swimQuery.HasComp(uid);
    }

    private void OnMove(Entity<MovementSpeedModifierComponent> ent, ref MoveEvent args)
    {
        UpdateSwimming(ent.Owner, args.Component);
    }

    private void OnSpeedStartup(Entity<MovementSpeedModifierComponent> ent, ref ComponentStartup args)
    {
        UpdateSwimming(ent.Owner);

        // The speed system resets weightless values on map init, which runs after startup.
        // Reapply swim values on the next update.
        if (_swimQuery.HasComp(ent.Owner))
            _pendingRefresh.Add(ent.Owner);
    }

    public override void Update(float frameTime)
    {
        if (_pendingRefresh.Count == 0)
            return;

        foreach (var uid in _pendingRefresh)
        {
            if (!TerminatingOrDeleted(uid) && _swimQuery.HasComp(uid))
                _speed.RefreshWeightlessModifiers(uid);
        }

        _pendingRefresh.Clear();
    }

    private void OnOceanStartup(Entity<OceanWaterComponent> ent, ref ComponentStartup args)
    {
        // A map just became an ocean: re-evaluate everything already on it.
        var query = EntityQueryEnumerator<MovementSpeedModifierComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.MapUid == ent.Owner)
                UpdateSwimming(uid, xform);
        }
    }

    private void UpdateSwimming(EntityUid uid, TransformComponent? xform = null)
    {
        if (!Resolve(uid, ref xform, false) || TerminatingOrDeleted(uid))
            return;

        var shouldSwim = IsInOpenWater(uid, xform);
        var isSwimming = _swimQuery.HasComp(uid);
        if (shouldSwim == isSwimming)
            return;

        if (shouldSwim)
        {
            if (!HasComp<PhysicsComponent>(uid))
                return;

            EnsureComp<SwimmingComponent>(uid).Heavy = HasHeavyGear(uid);
        }
        else
        {
            RemComp<SwimmingComponent>(uid);
        }

        if (_timing.ApplyingState)
            return;

        _gravity.RefreshWeightless(uid);
        _speed.RefreshWeightlessModifiers(uid);
    }

    private void OnIsWeightless(Entity<SwimmingComponent> ent, ref IsWeightlessEvent args)
    {
        // Heavy divers sink: not weightless, so they walk with ground friction.
        args.IsWeightless = !ent.Comp.Heavy;
        args.Handled = true;
    }

    private void OnCanWeightlessMove(Entity<SwimmingComponent> ent, ref CanWeightlessMoveEvent args)
    {
        args.CanMove = true;
    }

    private void OnRefreshModifiers(Entity<SwimmingComponent> ent, ref RefreshWeightlessModifiersEvent args)
    {
        // Heavy divers do not use swim propulsion at all.
        if (ent.Comp.Heavy)
            return;

        var modifier = SwimSpeedFraction;
        modifier *= GetScooterMultiplier(ent.Owner);
        if (_inventory.TryGetSlotEntity(ent.Owner, "shoes", out var shoes)
            && TryComp(shoes, out SwimSpeedModifierComponent? fins))
        {
            modifier *= fins.Modifier;
        }

        // The final friction is air damping times this value; divide it out so SwimFriction is absolute.
        var airDamping = MathF.Max(_cfg.GetCVar(CCVars.AirFriction), 0.001f);
        var friction = SwimFriction / airDamping;

        args.WeightlessModifier = modifier;
        args.WeightlessAcceleration = SwimAcceleration;
        args.WeightlessFriction = friction;
        args.WeightlessFrictionNoInput = friction;
        args.WeightlessFrictionMod = 1f;
        args.WeightlessFrictionNoInputMod = 1f;
        args.WeightlessAccelerationMod = 1f;
    }

    private void OnEquipped(EntityUid uid, SwimSpeedModifierComponent comp, GotEquippedEvent args)
    {
        _speed.RefreshWeightlessModifiers(args.Equipee);
    }

    private void OnUnequipped(EntityUid uid, SwimSpeedModifierComponent comp, GotUnequippedEvent args)
    {
        _speed.RefreshWeightlessModifiers(args.Equipee);
    }

    /// <summary>True if any worn item is heavy diving gear. <paramref name="exclude"/> is ignored (for unequip events).</summary>
    private bool HasHeavyGear(EntityUid mob, EntityUid? exclude = null)
    {
        var enumerator = _inventory.GetSlotEnumerator(mob);
        while (enumerator.MoveNext(out var slot))
        {
            if (slot.ContainedEntity is { } item && item != exclude && HasComp<HeavyDiverComponent>(item))
                return true;
        }

        return false;
    }

    private float GetScooterMultiplier(EntityUid mob)
    {
        var best = 1f;
        foreach (var held in _hands.EnumerateHeld(mob))
        {
            if (TryComp(held, out DiveScooterComponent? scooter) && _toggle.IsActivated(held))
                best = MathF.Max(best, scooter.SpeedMultiplier);
        }

        return best;
    }

    private void RefreshHeavy(EntityUid mob, EntityUid? exclude = null)
    {
        if (!_swimQuery.TryComp(mob, out var swim))
            return;

        swim.Heavy = HasHeavyGear(mob, exclude);
        if (_timing.ApplyingState)
            return;

        _gravity.RefreshWeightless(mob);
        _speed.RefreshWeightlessModifiers(mob);
    }

    private void OnHeavyEquipped(Entity<HeavyDiverComponent> ent, ref GotEquippedEvent args)
    {
        RefreshHeavy(args.Equipee);
    }

    private void OnHeavyUnequipped(Entity<HeavyDiverComponent> ent, ref GotUnequippedEvent args)
    {
        RefreshHeavy(args.Equipee, ent.Owner);
    }

    private void OnScooterHandEquipped(EntityUid uid, DiveScooterComponent comp, GotEquippedHandEvent args)
    {
        _speed.RefreshWeightlessModifiers(args.User);
    }

    private void OnScooterHandUnequipped(EntityUid uid, DiveScooterComponent comp, GotUnequippedHandEvent args)
    {
        _speed.RefreshWeightlessModifiers(args.User);
    }

    private void OnScooterToggled(Entity<DiveScooterComponent> ent, ref ItemToggledEvent args)
    {
        var holder = Transform(ent).ParentUid;
        if (_swimQuery.HasComp(holder))
            _speed.RefreshWeightlessModifiers(holder);
    }
}
