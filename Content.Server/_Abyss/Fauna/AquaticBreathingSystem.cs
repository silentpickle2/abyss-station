using Content.Server._Abyss.Flood;
using Content.Shared._Abyss.Fauna;
using Content.Shared.Damage;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Abyss.Fauna;

/// <summary>
/// Once a second checks the water level at every aquatic mob. Mobs out of water take slow asphyxiation
/// damage and are slowed.
/// </summary>
public sealed class AquaticBreathingSystem : EntitySystem
{
    [Dependency] private FloodSystem _flood = default!;
    [Dependency] private AquaticSystem _aquatic = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private IGameTiming _timing = default!;

    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);
    private TimeSpan _next;

    public override void Update(float frameTime)
    {
        if (_timing.CurTime < _next)
            return;

        _next = _timing.CurTime + Interval;

        var query = EntityQueryEnumerator<AquaticComponent>();
        while (query.MoveNext(out var uid, out var aquatic))
        {
            if (_mobState.IsDead(uid))
                continue;

            var dry = _flood.GetWaterLevelAt(uid) < aquatic.WaterThreshold;
            _aquatic.SetDry((uid, aquatic), dry);

            if (dry)
                _damageable.TryChangeDamage(uid, aquatic.DryDamage, ignoreResistances: true);
        }
    }
}
