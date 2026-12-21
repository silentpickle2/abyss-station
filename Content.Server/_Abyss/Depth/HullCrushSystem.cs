using Content.Shared._Abyss.CVars;
using Content.Shared._Abyss.Depth;
using Content.Shared.Camera;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Popups;
using Content.Shared.Tag;
using Robust.Server.Audio;
using Robust.Server.Player;
using Robust.Shared.Audio;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;

namespace Content.Server._Abyss.Depth;

/// <summary>
/// Grids deeper than their hull rating take structural damage on random exterior walls and windows.
/// When a wall breaks the flood system takes over naturally. Runs on a slow interval to stay cheap.
/// </summary>
public sealed class HullCrushSystem : EntitySystem
{
    private static readonly SoundSpecifier CreakSound = new SoundPathSpecifier("/Audio/Machines/airlock_creaking.ogg");

    [Dependency] private OceanDepthSystem _depth = default!;
    [Dependency] private CrushRatingSystem _rating = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedTransformSystem _xform = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedCameraRecoilSystem _recoil = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private AudioSystem _audio = default!;
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IRobustRandom _random = default!;

    private float _accumulator;
    private readonly Dictionary<EntityUid, float> _overGrids = new();
    private readonly Dictionary<EntityUid, List<EntityUid>> _candidates = new();

    public override void Update(float frameTime)
    {
        _accumulator += frameTime;
        if (_accumulator < _cfg.GetCVar(AbyssCVars.CrushHullInterval))
            return;

        _accumulator = 0;
        if (_cfg.GetCVar(AbyssCVars.CrushEnabled))
            RunPass();
    }

    /// <summary>Runs one crush pass immediately.</summary>
    public void RunPass()
    {
        _overGrids.Clear();
        foreach (var list in _candidates.Values)
            list.Clear();

        var grids = EntityQueryEnumerator<MapGridComponent, TransformComponent>();
        while (grids.MoveNext(out var grid, out _, out var xform))
        {
            if (xform.MapUid is not { } map || !HasComp<OceanDepthComponent>(map))
                continue;

            if (_rating.GetGridRating(grid) is not { } rating)
                continue;

            var depth = _depth.GetDepth(map, _xform.GetWorldPosition(xform));
            if (depth == null || depth.Value <= rating)
                continue;

            // How far past the rating, as a fraction of the rating.
            _overGrids[grid] = (depth.Value - rating) / MathF.Max(rating, 1f);
        }

        if (_overGrids.Count == 0)
            return;

        var walls = EntityQueryEnumerator<TagComponent, TransformComponent, DamageableComponent>();
        while (walls.MoveNext(out var uid, out var tags, out var xform, out _))
        {
            if (!xform.Anchored || xform.GridUid is not { } grid || !_overGrids.ContainsKey(grid))
                continue;

            if (!_tag.HasAnyTag(tags, "Wall", "Window") || !IsExterior(grid, xform))
                continue;

            if (!_candidates.TryGetValue(grid, out var list))
                _candidates[grid] = list = new List<EntityUid>();
            list.Add(uid);
        }

        foreach (var (grid, over) in _overGrids)
        {
            if (!_candidates.TryGetValue(grid, out var list) || list.Count == 0)
                continue;

            CrushGrid(grid, list, over);
        }
    }

    private void CrushGrid(EntityUid grid, List<EntityUid> walls, float over)
    {
        var count = Math.Clamp(1 + (int) (over * 4), 1, 5);
        var amount = Math.Min(10f + 150f * over, 200f);
        var spec = new DamageSpecifier(_proto.Index<DamageTypePrototype>("Structural"), amount);

        for (var i = 0; i < count && walls.Count > 0; i++)
        {
            var index = _random.Next(walls.Count);
            var wall = walls[index];
            walls[index] = walls[^1];
            walls.RemoveAt(walls.Count - 1);

            if (TerminatingOrDeleted(wall))
                continue;

            _damageable.TryChangeDamage(wall, spec, ignoreResistances: true);
            _audio.PlayPvs(CreakSound, wall);
        }

        // Tell everyone inside.
        var mobs = EntityQueryEnumerator<Robust.Shared.Player.ActorComponent, TransformComponent>();
        while (mobs.MoveNext(out var mob, out _, out var xform))
        {
            if (xform.GridUid != grid)
                continue;

            _popup.PopupEntity(Loc.GetString("abyss-crush-hull-groan"), mob, mob, PopupType.MediumCaution);
            _recoil.KickCamera(mob, _random.NextAngle().ToVec() * 0.2f);
        }
    }

    private bool IsExterior(EntityUid grid, TransformComponent xform)
    {
        if (!TryComp(grid, out MapGridComponent? gridComp))
            return false;

        var indices = _map.TileIndicesFor(grid, gridComp, xform.Coordinates);
        foreach (var dir in new[] { Vector2i.Up, Vector2i.Down, Vector2i.Left, Vector2i.Right })
        {
            if (!_map.TryGetTileRef(grid, gridComp, indices + dir, out var tile) || tile.Tile.IsEmpty)
                return true;
        }

        return false;
    }
}
