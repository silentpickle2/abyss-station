using Content.Server._Abyss.Noise;
using Content.Server.Shuttles.Systems;
using Content.Shared._Abyss.Flood;
using Content.Shared._Abyss.Sonar;
using Content.Shared.Shuttles.Components;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Abyss.Sonar;

/// <summary>
/// Turns radar consoles on ocean maps into sonar: reduced passive range, a timed active ping with a
/// longer range, and a noise readout for the helm.
/// </summary>
public sealed class SonarSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private NoiseSystem _noise = default!;
    [Dependency] private RadarConsoleSystem _radar = default!;

    public static readonly SoundSpecifier PingSound = new SoundPathSpecifier("/Audio/Machines/sonar-ping.ogg");

    private const float ScanInterval = 1f;
    private const float NoiseInterval = 0.5f;
    private float _scanAccumulator;
    private float _noiseAccumulator;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<SonarConsoleComponent, SonarPingMessage>(OnPingMessage);
    }

    private void OnPingMessage(Entity<SonarConsoleComponent> ent, ref SonarPingMessage args)
    {
        TryPing(ent);
    }

    /// <summary>
    /// Sends an active ping if the cooldown allows. Returns whether a ping was sent.
    /// </summary>
    public bool TryPing(Entity<SonarConsoleComponent> ent)
    {
        var curTime = _timing.CurTime;
        if (curTime < ent.Comp.NextPing)
            return false;

        ent.Comp.ActiveUntil = curTime + ent.Comp.PingDuration;
        ent.Comp.NextPing = curTime + ent.Comp.PingCooldown;
        Dirty(ent);

        _audio.PlayPvs(PingSound, ent.Owner);
        _noise.AddSpike(ent.Owner, ent.Comp.PingNoise, ent.Comp.PingNoiseRadius);
        ApplyRange(ent);
        return true;
    }

    public bool IsPingActive(SonarConsoleComponent comp)
    {
        return _timing.CurTime < comp.ActiveUntil;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _scanAccumulator += frameTime;
        if (_scanAccumulator >= ScanInterval)
        {
            _scanAccumulator = 0f;
            ScanConsoles();
        }

        _noiseAccumulator += frameTime;
        var updateNoise = _noiseAccumulator >= NoiseInterval;
        if (updateNoise)
            _noiseAccumulator = 0f;

        var query = EntityQueryEnumerator<SonarConsoleComponent, RadarConsoleComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var sonar, out _, out var xform))
        {
            ApplyRange((uid, sonar));

            if (!updateNoise || xform.GridUid is not { } grid)
                continue;

            var level = MathF.Round(_noise.GetGridNoise(grid));
            if (MathF.Abs(level - sonar.NoiseLevel) < 0.5f)
                continue;

            sonar.NoiseLevel = level;
            Dirty(uid, sonar);
        }
    }

    /// <summary>
    /// Adds sonar to radar consoles that are on ocean maps and removes it from those that left one.
    /// </summary>
    private void ScanConsoles()
    {
        var query = EntityQueryEnumerator<RadarConsoleComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var radar, out var xform))
        {
            var onOcean = xform.MapUid != null && HasComp<OceanWaterComponent>(xform.MapUid);
            var hasSonar = TryComp<SonarConsoleComponent>(uid, out var sonar);

            if (onOcean && !hasSonar)
            {
                sonar = AddComp<SonarConsoleComponent>(uid);
                sonar.BaseRange = radar.MaxRange;
                Dirty(uid, sonar);
                ApplyRange((uid, sonar));
            }
            else if (!onOcean && hasSonar && sonar != null)
            {
                _radar.SetRange(uid, sonar.BaseRange, radar);
                RemComp<SonarConsoleComponent>(uid);
            }
        }
    }

    private void ApplyRange(Entity<SonarConsoleComponent> ent, RadarConsoleComponent? radar = null)
    {
        if (!Resolve(ent, ref radar, false))
            return;

        var factor = IsPingActive(ent.Comp) ? ent.Comp.ActiveRangeFactor : ent.Comp.PassiveRangeFactor;
        _radar.SetRange(ent, ent.Comp.BaseRange * factor, radar);
    }
}
