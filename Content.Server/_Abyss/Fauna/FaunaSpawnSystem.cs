using System.Numerics;
using Content.Server._Abyss.Flood;
using Content.Shared._Abyss.CVars;
using Content.Shared._Abyss.Depth;
using Content.Shared._Abyss.Fauna;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Configuration;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Abyss.Fauna;

/// <summary>
/// Spawns ambient fauna off-grid near players on ocean maps, chosen from the <see cref="FaunaTablePrototype"/>
/// for the depth zone, and removes spawned fauna that no player is near any more.
/// </summary>
public sealed class FaunaSpawnSystem : EntitySystem
{
    [Dependency] private IConfigurationManager _cfg = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private OceanDepthSystem _depth = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedTransformSystem _xform = default!;
    [Dependency] private SharedMapSystem _maps = default!;

    private readonly record struct PlayerPos(MapId Map, Vector2 Pos);


    private List<Entity<MapGridComponent>> _grids = new();
    private TimeSpan _next;
    private readonly List<PlayerPos> _players = new();
    private readonly List<(EntityUid Uid, MapId Map, Vector2 Pos)> _fauna = new();
    private readonly List<EntityUid> _toDelete = new();

    public override void Update(float frameTime)
    {
        if (_timing.CurTime < _next)
            return;

        _next = _timing.CurTime + TimeSpan.FromSeconds(Math.Max(1f, _cfg.GetCVar(AbyssCVars.FaunaSpawnInterval)));

        if (!_cfg.GetCVar(AbyssCVars.FaunaSpawnEnabled))
            return;

        RunPass();
    }

    /// <summary>Runs one spawn and despawn pass immediately.</summary>
    public void RunPass()
    {
        CollectPlayers();
        CollectFauna();
        Despawn();

        var mapCap = _cfg.GetCVar(AbyssCVars.FaunaMapCap);
        var playerCap = _cfg.GetCVar(AbyssCVars.FaunaPlayerCap);
        var minDist = _cfg.GetCVar(AbyssCVars.FaunaMinSpawnDistance);
        var maxDist = Math.Max(minDist + 1f, _cfg.GetCVar(AbyssCVars.FaunaMaxSpawnDistance));
        var areaRadiusSq = maxDist * maxDist;

        _random.Shuffle(_players);
        foreach (var player in _players)
        {
            if (!_maps.TryGetMap(player.Map, out var map)
                || !HasComp<OceanMapComponent>(map)
                || !HasComp<OceanDepthComponent>(map))
            {
                continue;
            }

            var onMap = 0;
            var nearPlayer = 0;
            foreach (var f in _fauna)
            {
                if (f.Map != player.Map)
                    continue;

                onMap++;
                if ((f.Pos - player.Pos).LengthSquared() <= areaRadiusSq)
                    nearPlayer++;
            }

            if (onMap >= mapCap || nearPlayer >= playerCap)
                continue;

            var angle = _random.NextAngle();
            var dist = minDist + _random.NextFloat() * (maxDist - minDist);
            var pos = player.Pos + angle.ToVec() * dist;
            var coords = new MapCoordinates(pos, player.Map);

            // Off-grid only, and never within a grid's neighbourhood where it would look like it popped in.
            if (IsNearGrid(coords, minDist))
                continue;

            if (_depth.GetZone(coords) is not { } zone || PickFauna(zone.ID) is not { } proto)
                continue;

            var mob = Spawn(proto, coords);
            EnsureComp<SpawnedFaunaComponent>(mob);
            _fauna.Add((mob, player.Map, pos));
        }
    }

    /// <summary>Picks a weighted random fauna prototype for a depth zone, or null if the zone has no entries.</summary>
    public EntProtoId? PickFauna(string zoneId, string tableId = FaunaTablePrototype.DefaultId)
    {
        if (!_proto.TryIndex<FaunaTablePrototype>(tableId, out var table)
            || !table.Zones.TryGetValue(zoneId, out var entries)
            || entries.Count == 0)
        {
            return null;
        }

        var total = 0f;
        foreach (var entry in entries)
        {
            total += Math.Max(0f, entry.Weight);
        }

        if (total <= 0f)
            return null;

        var roll = _random.NextFloat() * total;
        foreach (var entry in entries)
        {
            roll -= Math.Max(0f, entry.Weight);
            if (roll <= 0f)
                return entry.Proto;
        }

        return entries[^1].Proto;
    }

    private bool IsNearGrid(MapCoordinates coords, float range)
    {
        var box = Box2.CenteredAround(coords.Position, new Vector2(range, range) * 0.5f);
        _grids.Clear();
        _maps.FindGridsIntersecting(coords.MapId, box, ref _grids);
        return _grids.Count > 0;
    }

    private void CollectPlayers()
    {
        _players.Clear();
        var query = EntityQueryEnumerator<ActorComponent, MobStateComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out _, out var xform))
        {
            if (xform.MapID == MapId.Nullspace || _mobState.IsDead(uid))
                continue;

            _players.Add(new PlayerPos(xform.MapID, _xform.GetWorldPosition(xform)));
        }
    }

    private void CollectFauna()
    {
        _fauna.Clear();
        var query = EntityQueryEnumerator<SpawnedFaunaComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out _, out var xform))
        {
            _fauna.Add((uid, xform.MapID, _xform.GetWorldPosition(xform)));
        }
    }

    private void Despawn()
    {
        var limitSq = MathF.Pow(_cfg.GetCVar(AbyssCVars.FaunaDespawnDistance), 2);
        _toDelete.Clear();
        foreach (var f in _fauna)
        {
            var near = false;
            foreach (var p in _players)
            {
                if (p.Map == f.Map && (p.Pos - f.Pos).LengthSquared() <= limitSq)
                {
                    near = true;
                    break;
                }
            }

            if (!near)
                _toDelete.Add(f.Uid);
        }

        foreach (var uid in _toDelete)
        {
            QueueDel(uid);
        }

        _fauna.RemoveAll(f => _toDelete.Contains(f.Uid));
    }
}
