using Content.Server.Power.EntitySystems;
using Content.Server._Abyss.Flood;
using Content.Shared._Abyss.Bends;
using Content.Shared._Abyss.CVars;
using Content.Shared._Abyss.Depth;
using Content.Shared._Abyss.Flood;
using Content.Shared.Alert;
using Content.Shared.Buckle.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Humanoid;
using Content.Shared.Inventory;
using Content.Shared.Jittering;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Systems;
using Content.Shared.Popups;
using Content.Shared.Stunnable;
using Content.Shared.StatusEffectNew;
using Content.Shared._Abyss.Diving;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Abyss.Bends;

/// <summary>
/// Nitrogen load and decompression sickness. Divers under pressure absorb nitrogen; surfacing or entering a dry
/// habitat too fast with a high load causes the bends. See docs/abyss/BENDS.md.
/// </summary>
public sealed class BendsSystem : EntitySystem
{
    private const float TickInterval = 1f;

    private static readonly ProtoId<AlertPrototype> LoadAlert = "AbyssNitrogen";
    private static readonly ProtoId<AlertPrototype> BendsAlert = "AbyssBends";
    private static readonly EntProtoId Slowdown = "AbyssBendsSlowdownStatusEffect";
    private static readonly EntProtoId Woozy = "StatusEffectWoozy";

    [Dependency] private FloodSystem _flood = default!;
    [Dependency] private OceanDepthSystem _depth = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private AlertsSystem _alerts = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedJitteringSystem _jitter = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private MovementModStatusSystem _movementMod = default!;
    [Dependency] private PowerReceiverSystem _power = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IRobustRandom _random = default!;

    private float _accumulator;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<SwimmingComponent, ComponentStartup>(OnSwimmingStartup);
    }

    private void OnSwimmingStartup(Entity<SwimmingComponent> ent, ref ComponentStartup args)
    {
        if (HasComp<HumanoidAppearanceComponent>(ent))
            EnsureComp<NitrogenLoadComponent>(ent);
    }

    public override void Update(float frameTime)
    {
        _accumulator += frameTime;
        if (_accumulator < TickInterval)
            return;

        var dt = _accumulator;
        _accumulator = 0;

        if (!_cfg.GetCVar(AbyssCVars.BendsEnabled))
            return;

        var query = EntityQueryEnumerator<NitrogenLoadComponent>();
        while (query.MoveNext(out var uid, out var nitrogen))
        {
            if (_mobState.IsDead(uid))
                continue;

            Tick((uid, nitrogen), dt);
        }

        var chambers = EntityQueryEnumerator<HyperbaricChamberComponent, StrapComponent>();
        while (chambers.MoveNext(out var chamber, out var comp, out var strap))
        {
            if (strap.BuckledEntities.Count == 0 || !_power.IsPowered(chamber))
                continue;

            foreach (var patient in strap.BuckledEntities)
            {
                if (TryComp(patient, out NitrogenLoadComponent? nitrogen))
                    Treat((patient, nitrogen), comp.TreatRate * dt);
            }
        }
    }

    /// <summary>
    /// The depth in meters whose pressure the entity currently feels: 0 when dry, suited, or off an ocean map.
    /// </summary>
    public float GetPressureDepth(EntityUid uid)
    {
        if (_depth.GetDepth(uid) is not { } depth)
            return 0f;

        if (_flood.GetWaterLevelAt(uid) < FloodConstants.SubmergedThreshold)
            return 0f;

        return IsSuited(uid) ? 0f : depth;
    }

    private bool IsSuited(EntityUid uid)
    {
        var enumerator = _inventory.GetSlotEnumerator(uid);
        while (enumerator.MoveNext(out var slot))
        {
            if (slot.ContainedEntity is { } item && HasComp<PressurizedSuitComponent>(item))
                return true;
        }

        return false;
    }

    private void Tick(Entity<NitrogenLoadComponent> ent, float dt)
    {
        var nitrogen = ent.Comp;
        var pressure = GetPressureDepth(ent);

        var minDepth = _cfg.GetCVar(AbyssCVars.BendsMinDepth);
        var fullDepth = MathF.Max(_cfg.GetCVar(AbyssCVars.BendsFullDepth), minDepth + 1f);
        var target = Math.Clamp((pressure - minDepth) / (fullDepth - minDepth), 0f, 1f);

        var before = nitrogen.Load;
        if (nitrogen.Load < target)
            nitrogen.Load = MathF.Min(target, nitrogen.Load + nitrogen.GainRate * (1f + pressure / 100f) * dt);
        else if (nitrogen.Load > target)
            nitrogen.Load = MathF.Max(target, nitrogen.Load - nitrogen.OffgasRate * dt);

        // Rapid pressure loss with enough dissolved nitrogen. Use the load from before this tick's off-gassing.
        var ascent = (nitrogen.LastPressureDepth - pressure) / dt;
        nitrogen.LastPressureDepth = pressure;
        if (ascent > _cfg.GetCVar(AbyssCVars.BendsSafeAscentRate) && before >= nitrogen.BendsThreshold)
        {
            var severity = (byte) (before < 0.5f ? 1 : before < 0.8f ? 2 : 3);
            if (severity > nitrogen.Severity)
            {
                nitrogen.Severity = severity;
                nitrogen.PopupCooldown = 0;
            }
        }

        if (nitrogen.Severity > 0 && nitrogen.Load < nitrogen.ClearLoad)
            nitrogen.Severity = 0;

        if (nitrogen.Severity > 0)
            ApplySymptoms(ent, dt);

        Dirty(ent);
        UpdateAlerts(ent);
    }

    private void Treat(Entity<NitrogenLoadComponent> ent, float amount)
    {
        ent.Comp.Load = MathF.Max(0f, ent.Comp.Load - amount);
        if (ent.Comp.Load < ent.Comp.ClearLoad)
            ent.Comp.Severity = 0;

        Dirty(ent);
        UpdateAlerts(ent);
    }

    private void ApplySymptoms(Entity<NitrogenLoadComponent> ent, float dt)
    {
        var uid = ent.Owner;
        var severity = ent.Comp.Severity;
        var duration = TimeSpan.FromSeconds(3);

        var speed = severity switch { 1 => 0.8f, 2 => 0.6f, _ => 0.4f };
        _movementMod.TryUpdateMovementSpeedModDuration(uid, Slowdown, duration, speed);

        ent.Comp.PopupCooldown -= dt;
        if (ent.Comp.PopupCooldown <= 0)
        {
            var key = severity switch { 1 => "abyss-bends-pain", 2 => "abyss-bends-dizzy", _ => "abyss-bends-serious" };
            var type = severity >= 3 ? PopupType.LargeCaution : PopupType.MediumCaution;
            _popup.PopupEntity(Loc.GetString(key), uid, uid, type);
            ent.Comp.PopupCooldown = 10f;
        }

        if (severity >= 2)
        {
            _status.TryUpdateStatusEffectDuration(uid, Woozy, duration);
            _jitter.DoJitter(uid, duration, true);
        }

        if (severity >= 3)
        {
            var spec = new DamageSpecifier();
            spec.DamageDict["Asphyxiation"] = 1f * dt;
            spec.DamageDict["Blunt"] = 0.5f * dt;
            _damageable.TryChangeDamage(uid, spec, ignoreResistances: true);

            if (_random.Prob(0.05f * dt))
                _stun.TryAddStunDuration(uid, TimeSpan.FromSeconds(3));
        }
    }

    private void UpdateAlerts(Entity<NitrogenLoadComponent> ent)
    {
        if (ent.Comp.Load > 0.02f)
            _alerts.ShowAlert(ent, LoadAlert, (short) Math.Clamp((int) MathF.Round(ent.Comp.Load * 4f), 0, 4));
        else
            _alerts.ClearAlert(ent, LoadAlert);

        if (ent.Comp.Severity > 0)
            _alerts.ShowAlert(ent, BendsAlert, (short) (ent.Comp.Severity - 1));
        else
            _alerts.ClearAlert(ent, BendsAlert);
    }
}
