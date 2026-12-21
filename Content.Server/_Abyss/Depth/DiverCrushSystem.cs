using Content.Shared._Abyss.CVars;
using Content.Shared._Abyss.Depth;
using Content.Shared._Abyss.Diving;
using Content.Shared.Damage;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;

namespace Content.Server._Abyss.Depth;

/// <summary>
/// Crushes swimmers who are deeper than their gear allows. Ocean maps have normal air pressure, so the
/// upstream barotrauma system never fires; this replaces it. Divers first get warnings, then escalating blunt damage.
/// </summary>
public sealed class DiverCrushSystem : EntitySystem
{
    /// <summary>Warnings start at this fraction of the rating.</summary>
    public const float WarnFraction = 0.85f;

    private const float TickInterval = 1f;

    [Dependency] private OceanDepthSystem _depth = default!;
    [Dependency] private CrushRatingSystem _rating = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    private float _accumulator;
    private readonly List<EntityUid> _recovered = new();

    public override void Update(float frameTime)
    {
        _accumulator += frameTime;
        if (_accumulator < TickInterval)
            return;

        var dt = _accumulator;
        _accumulator = 0;

        if (!_cfg.GetCVar(AbyssCVars.CrushEnabled))
            return;

        var grace = _cfg.GetCVar(AbyssCVars.CrushDiverGrace);
        var query = EntityQueryEnumerator<SwimmingComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            if (_mobState.IsDead(uid) || _depth.GetDepth(uid) is not { } depth)
                continue;

            var rating = _rating.GetDiverRating(uid);
            if (depth < rating * WarnFraction)
            {
                RemCompDeferred<DiverCrushComponent>(uid);
                continue;
            }

            var state = EnsureComp<DiverCrushComponent>(uid);
            state.WarningCooldown -= dt;

            if (depth <= rating)
            {
                // Close to the limit: warn only.
                state.TimeOver = 0;
                if (state.WarningCooldown <= 0)
                {
                    _popup.PopupEntity(Loc.GetString("abyss-crush-diver-warning"), uid, uid, PopupType.SmallCaution);
                    state.WarningCooldown = 8f;
                }

                continue;
            }

            state.TimeOver += dt;
            if (state.WarningCooldown <= 0)
            {
                _popup.PopupEntity(Loc.GetString("abyss-crush-diver-crushing"), uid, uid, PopupType.MediumCaution);
                state.WarningCooldown = 3f;
            }

            if (state.TimeOver <= grace)
                continue;

            var amount = GetDamage(depth - rating, state.TimeOver - grace) * dt;
            var spec = new DamageSpecifier(_proto.Index<DamageTypePrototype>("Blunt"), amount);
            _damageable.TryChangeDamage(uid, spec, ignoreResistances: true);
        }
    }

    /// <summary>Damage per second for a diver <paramref name="metersOver"/> past the rating for <paramref name="seconds"/>.</summary>
    public static float GetDamage(float metersOver, float seconds)
    {
        return Math.Min(0.5f + metersOver * 0.02f + seconds * 0.1f, 15f);
    }
}
