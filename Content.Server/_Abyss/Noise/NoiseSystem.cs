using Content.Server.Shuttles.Components;
using Content.Shared._Abyss.Noise;
using Content.Shared.Shuttles.Components;
using Content.Shared.Weapons.Ranged.Components;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Timing;

namespace Content.Server._Abyss.Noise;

/// <summary>
/// Computes noise levels for <see cref="NoiseEmitterComponent"/>s and answers noise queries.
/// Fauna AI calls <see cref="TryGetLoudestNoise"/> or reads <see cref="NoiseListenerComponent"/>.
/// </summary>
public sealed class NoiseSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private AppearanceSystem _appearance = default!;

    /// <summary>
    /// Upper bound for any single emitter and for the grid aggregate.
    /// </summary>
    public const float MaxNoise = 100f;

    /// <summary>
    /// Noise produced by each firing thruster.
    /// </summary>
    public const float ThrusterNoise = 8f;

    public const float ThrusterRadius = 40f;

    public const float GunshotNoise = 45f;
    public const float GunshotRadius = 60f;
    public const float DefaultSpikeSeconds = 4f;

    private const float ThrusterSyncInterval = 0.5f;
    private float _thrusterAccumulator;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<GunComponent, GunShotEvent>(OnGunShot);
    }

    private void OnGunShot(Entity<GunComponent> ent, ref GunShotEvent args)
    {
        AddSpike(ent.Owner, GunshotNoise, GunshotRadius);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<NoiseEmitterComponent>();
        while (query.MoveNext(out var comp))
        {
            if (comp.Spike <= 0f)
                continue;

            comp.Spike = MathF.Max(0f, comp.Spike - comp.SpikeDecayRate * frameTime);
        }

        _thrusterAccumulator += frameTime;
        if (_thrusterAccumulator >= ThrusterSyncInterval)
        {
            _thrusterAccumulator = 0f;
            SyncThrusters();
        }

        UpdateListeners();
    }

    /// <summary>
    /// Mirrors firing state of thrusters onto noise emitters. The thruster component is not readable from here,
    /// so the visual state the thruster system publishes is used instead.
    /// </summary>
    private void SyncThrusters()
    {
        var query = EntityQueryEnumerator<ThrusterComponent>();
        while (query.MoveNext(out var uid, out _))
        {
            var firing = _appearance.TryGetData<bool>(uid, ThrusterVisualState.Thrusting, out var value) && value;
            if (!firing && !TryComp<NoiseEmitterComponent>(uid, out _))
                continue;

            var emitter = EnsureComp<NoiseEmitterComponent>(uid);
            emitter.BaseNoise = ThrusterNoise;
            emitter.Radius = ThrusterRadius;
            emitter.Active = firing;
        }
    }

    private void UpdateListeners()
    {
        var curTime = _timing.CurTime;
        var query = EntityQueryEnumerator<NoiseListenerComponent>();
        while (query.MoveNext(out var uid, out var listener))
        {
            if (curTime < listener.NextUpdate)
                continue;

            listener.NextUpdate = curTime + TimeSpan.FromSeconds(listener.Interval);
            var coords = _transform.GetMapCoordinates(uid);
            if (TryGetLoudestNoise(coords, listener.HearingRange, out var source, out var level, uid))
            {
                listener.LastHeardSource = source;
                listener.LastHeardLevel = level;
            }
            else
            {
                listener.LastHeardSource = null;
                listener.LastHeardLevel = 0f;
            }
        }
    }

    /// <summary>
    /// Current noise at the source of an emitter: continuous noise plus spike, clamped.
    /// </summary>
    public float GetNoise(NoiseEmitterComponent emitter)
    {
        var noise = (emitter.Active ? emitter.BaseNoise : 0f) + emitter.Spike;
        return Math.Clamp(noise, 0f, MaxNoise);
    }

    public float GetNoise(EntityUid uid)
    {
        return TryComp<NoiseEmitterComponent>(uid, out var emitter) ? GetNoise(emitter) : 0f;
    }

    /// <summary>
    /// Adds a decaying noise spike to an entity, creating an emitter if needed.
    /// </summary>
    public void AddSpike(EntityUid uid, float amount, float radius, float decaySeconds = DefaultSpikeSeconds)
    {
        var emitter = EnsureComp<NoiseEmitterComponent>(uid);
        emitter.Spike = Math.Clamp(emitter.Spike + amount, 0f, MaxNoise);
        emitter.SpikeDecayRate = emitter.Spike / MathF.Max(0.1f, decaySeconds);
        emitter.Radius = MathF.Max(emitter.Radius, radius);
    }

    /// <summary>
    /// Total noise of everything on a grid, as shown on the helm. Sum of emitters, clamped.
    /// </summary>
    public float GetGridNoise(EntityUid grid)
    {
        var total = 0f;
        var query = EntityQueryEnumerator<NoiseEmitterComponent, TransformComponent>();
        while (query.MoveNext(out _, out var emitter, out var xform))
        {
            if (xform.GridUid != grid)
                continue;

            total += GetNoise(emitter);
        }

        return Math.Clamp(total, 0f, MaxNoise);
    }

    /// <summary>
    /// Finds the loudest noise audible at a position. An emitter is audible when it is within
    /// <paramref name="hearingRange"/> and inside its own radius; the level fades linearly with distance.
    /// </summary>
    /// <param name="ignore">Optional entity that cannot hear itself.</param>
    public bool TryGetLoudestNoise(
        MapCoordinates position,
        float hearingRange,
        out EntityUid source,
        out float level,
        EntityUid? ignore = null)
    {
        source = EntityUid.Invalid;
        level = 0f;

        var query = EntityQueryEnumerator<NoiseEmitterComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var emitter, out var xform))
        {
            if (uid == ignore || xform.MapID != position.MapId || emitter.Radius <= 0f)
                continue;

            var noise = GetNoise(emitter);
            if (noise <= 0f)
                continue;

            var distance = (_transform.GetWorldPosition(xform) - position.Position).Length();
            if (distance > hearingRange || distance >= emitter.Radius)
                continue;

            var heard = noise * (1f - distance / emitter.Radius);
            if (heard <= level)
                continue;

            level = heard;
            source = uid;
        }

        return source.IsValid();
    }
}
