using Content.Shared.Movement.Components;
using Content.Shared.Movement.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Timing;

namespace Content.Shared._Abyss.Flood;

/// <summary>
/// Slows entities standing in flooded tiles. Reads the networked overlay data so the
/// result matches between client prediction and the server.
/// </summary>
public sealed partial class FloodMovementSystem : EntitySystem
{
    /// <summary>Speed multiplier at a completely flooded tile.</summary>
    public const float FullFloodSpeedModifier = 0.5f;

    private static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(0.5);

    [Dependency] private SharedFloodOverlaySystem _overlay = default!;
    [Dependency] private SharedTransformSystem _xform = default!;
    [Dependency] private MovementSpeedModifierSystem _speed = default!;
    [Dependency] private IGameTiming _timing = default!;

    private readonly Dictionary<EntityUid, float> _applied = new();
    private readonly List<EntityUid> _remove = new();
    private readonly List<EntityUid> _keys = new();
    private TimeSpan _nextUpdate;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<MovementSpeedModifierComponent, RefreshMovementSpeedModifiersEvent>(OnRefresh);
    }

    public static float GetSpeedModifier(float level)
    {
        return float.Lerp(1f, FullFloodSpeedModifier, Math.Clamp(level, 0f, 1f));
    }

    private float GetLevel(EntityUid uid)
    {
        var xform = Transform(uid);
        if (xform.GridUid is not { } grid || !TryComp(grid, out MapGridComponent? gridComp))
            return 0f;

        var tile = _xform.GetGridTilePositionOrDefault((uid, xform), gridComp);
        return _overlay.GetNetworkedLevel(grid, tile);
    }

    private void OnRefresh(EntityUid uid, MovementSpeedModifierComponent comp, RefreshMovementSpeedModifiersEvent args)
    {
        var level = GetLevel(uid);
        if (level > 0f)
            args.ModifySpeed(GetSpeedModifier(level));
    }

    public override void Update(float frameTime)
    {
        if (_timing.CurTime < _nextUpdate)
            return;

        _nextUpdate = _timing.CurTime + UpdateInterval;

        // Entities with a stale entry are cleaned up when they leave water or get deleted.
        _remove.Clear();
        _keys.Clear();
        _keys.AddRange(_applied.Keys);
        foreach (var uid in _keys)
        {
            var old = _applied[uid];
            if (Deleted(uid))
            {
                _remove.Add(uid);
                continue;
            }

            var level = GetLevel(uid);
            if (MathHelper.CloseTo(level, old))
                continue;

            _speed.RefreshMovementSpeedModifiers(uid);
            if (level <= 0f)
                _remove.Add(uid);
            else
                _applied[uid] = level;
        }

        foreach (var uid in _remove)
        {
            _applied.Remove(uid);
        }

        var query = EntityQueryEnumerator<MovementSpeedModifierComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            if (xform.GridUid == null || _applied.ContainsKey(uid))
                continue;

            var level = GetLevel(uid);
            if (level <= 0f)
                continue;

            _applied[uid] = level;
            _speed.RefreshMovementSpeedModifiers(uid);
        }
    }
}
