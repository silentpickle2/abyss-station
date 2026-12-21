using Content.Server.Atmos;
using Content.Server.Atmos.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Body.Components;
using Content.Server.Body.Systems;
using Content.Shared._Abyss.Flood;
using Content.Shared.Atmos;
using Robust.Shared.Map.Components;
using Robust.Shared.Map;

namespace Content.Server._Abyss.Flood;

/// <summary>
/// Server-side flood simulation: per-tile water levels stored alongside atmos tile data
/// (<see cref="TileAtmosphere.WaterLevel"/>), spreading through non-airtight connections,
/// ocean tiles as infinite sources, and air displacement.
/// </summary>
/// <remarks>
/// Spreading: every <see cref="TickInterval"/> seconds, each active tile exchanges
/// <see cref="FlowRate"/> * (level difference) with each atmos-adjacent neighbour (adjacency already
/// respects walls and closed doors). Ocean source tiles are pinned at level 1 and push
/// <see cref="SourceFlowRate"/> * depth factor * (1 - level) into adjacent tiles.
/// Only tiles that changed (and their neighbours) stay active, so settled grids cost nothing.
/// </remarks>
public sealed partial class FloodSystem : EntitySystem
{
    [Dependency] private AtmosphereSystem _atmos = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedTransformSystem _xform = default!;

    /// <summary>Seconds between simulation steps.</summary>
    public const float TickInterval = 0.25f;

    /// <summary>Seconds between scans for new sources (breaches) on ocean grids.</summary>
    public const float ScanInterval = 1f;

    /// <summary>Fraction of the level difference exchanged between two grid tiles per step.</summary>
    public const float FlowRate = 0.25f;

    /// <summary>Base fraction of (1 - level) a tile gains per step from an adjacent ocean source.</summary>
    public const float SourceFlowRate = 0.5f;

    /// <summary>Hard cap on the per-step source fraction, keeps the integration stable.</summary>
    public const float MaxSourceFlowRate = 1f;

    /// <summary>Level differences below this are ignored so the simulation settles.</summary>
    public const float MinFlow = 0.002f;

    /// <summary>Tiles within this distance of full next to a source snap to full.</summary>
    public const float SnapDistance = 0.02f;

    private sealed class GridState
    {
        public HashSet<TileAtmosphere> Active = new();
        public HashSet<TileAtmosphere> Next = new();
        public float ScanTimer;

        /// <summary>Tiles currently above the dry threshold, used to keep their air displaced.</summary>
        public HashSet<TileAtmosphere> Flooded = new();

        /// <summary>While positive, sources are scanned every tick (set when airtightness or tiles change).</summary>
        public float FastScanTime;
    }

    /// <summary>Seconds of per-tick source scanning after the grid's tiles or airtight entities change.</summary>
    public const float FastScanDuration = 3f;

    private readonly Dictionary<EntityUid, GridState> _states = new();
    private readonly Dictionary<TileAtmosphere, float> _deltas = new();
    private readonly List<(TileAtmosphere Tile, float Delta)> _deltaList = new();
    private readonly List<EntityUid> _staleGrids = new();
    private readonly List<TileAtmosphere> _staleTiles = new();
    private float _accumulator;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<OceanMapComponent, ComponentStartup>(OnOceanStartup);
        SubscribeLocalEvent<AirtightChanged>(OnAirtightChanged);
        SubscribeLocalEvent<TileChangedEvent>(OnTileChanged);
        SubscribeLocalEvent<RespiratorComponent, InhaleLocationEvent>(OnInhaleLocation,
            after: new[] { typeof(InternalsSystem) });
    }

    public override void Update(float frameTime)
    {
        _accumulator += frameTime;
        if (_accumulator < TickInterval)
            return;

        var dt = _accumulator;
        _accumulator = 0f;

        var query = EntityQueryEnumerator<GridAtmosphereComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var atmos, out var xform))
        {
            OceanMapComponent? ocean = null;
            if (xform.MapUid is { } mapUid)
                TryComp(mapUid, out ocean);

            var hasState = _states.TryGetValue(uid, out var state);
            if (ocean != null)
            {
                if (!hasState)
                {
                    state = new GridState();
                    _states[uid] = state;
                    hasState = true;
                }

                state!.ScanTimer -= dt;
                state.FastScanTime -= dt;
                if (state.ScanTimer <= 0f || state.FastScanTime > 0f)
                {
                    state.ScanTimer = ScanInterval;
                    ScanSources(uid, atmos, state);
                }
            }

            if (!hasState)
                continue;

            if (state!.Active.Count > 0)
                Step(uid, atmos, state, ocean);

            ClampFloodedAir(state);
        }

        // Drop state for grids that no longer exist.
        _staleGrids.Clear();
        foreach (var uid in _states.Keys)
        {
            if (!Exists(uid) || TerminatingOrDeleted(uid))
                _staleGrids.Add(uid);
        }

        foreach (var uid in _staleGrids)
        {
            _states.Remove(uid);
        }
    }

    private void OnAirtightChanged(ref AirtightChanged ev)
    {
        if (ev.Position.Grid != default)
            RequestFastScan(ev.Position.Grid);
    }

    private void OnTileChanged(ref TileChangedEvent ev)
    {
        RequestFastScan(ev.Entity.Owner);
    }

    /// <summary>
    /// Makes the grid scan for new ocean sources every tick for a short while, so breaches start flooding
    /// as soon as atmos marks the tile as exposed to the map instead of waiting for the periodic scan.
    /// </summary>
    private void RequestFastScan(EntityUid grid)
    {
        if (_states.TryGetValue(grid, out var state))
            state.FastScanTime = FastScanDuration;
    }

    private void OnOceanStartup(Entity<OceanMapComponent> ent, ref ComponentStartup args)
    {
        EnsureOceanAtmosphere(ent.Owner);
        EnsureComp<OceanWaterComponent>(ent.Owner); // Abyss: networked marker for client prediction
    }

    /// <summary>
    /// Makes a map an ocean map: adds <see cref="OceanMapComponent"/> and gives the map a breathable
    /// atmosphere (so breaches do not cause explosive decompression). Safe to call repeatedly.
    /// </summary>
    public void MakeOcean(EntityUid map, float? depth = null)
    {
        var ocean = EnsureComp<OceanMapComponent>(map);
        if (depth != null)
            ocean.Depth = depth.Value;

        EnsureOceanAtmosphere(map);
    }

    private void EnsureOceanAtmosphere(EntityUid map)
    {
        // Do not override an atmosphere that was explicitly configured on the map.
        if (HasComp<MapAtmosphereComponent>(map) || !HasComp<MapComponent>(map))
            return;

        var mix = new GasMixture(Atmospherics.CellVolume) { Temperature = Atmospherics.T20C };
        mix.AdjustMoles(Gas.Oxygen, Atmospherics.OxygenMolesStandard);
        mix.AdjustMoles(Gas.Nitrogen, Atmospherics.NitrogenMolesStandard);
        _atmos.SetMapAtmosphere(map, false, mix);
    }

    /// <summary>
    /// Submerged mobs cannot inhale tile air. Internals (checked earlier) still provide gas.
    /// </summary>
    private void OnInhaleLocation(Entity<RespiratorComponent> ent, ref InhaleLocationEvent args)
    {
        if (args.Gas != null)
            return;

        if (GetWaterLevelAtInternal(ent.Owner) < FloodConstants.SubmergedThreshold)
            return;

        // An empty mixture means there is nothing to breathe.
        args.Gas = new GasMixture(Atmospherics.CellVolume) { Temperature = Atmospherics.T20C };
    }

    private bool TryGetTile(EntityUid grid, Vector2i index, out GridAtmosphereComponent atmos, out TileAtmosphere tile)
    {
        tile = default!;
        if (!TryComp(grid, out GridAtmosphereComponent? comp))
        {
            atmos = default!;
            return false;
        }

        atmos = comp;
        return atmos.Tiles.TryGetValue(index, out tile!);
    }

    private float GetWaterLevelInternal(EntityUid grid, Vector2i tile)
    {
        if (!TryGetTile(grid, tile, out _, out var t))
            return 0f;

        return IsOceanSource(grid, t) ? 1f : t.WaterLevel;
    }

    private float GetWaterLevelAtInternal(EntityUid entity)
    {
        var xform = Transform(entity);
        if (xform.GridUid is not { } gridUid || !TryComp(gridUid, out MapGridComponent? grid))
        {
            // Off-grid on an ocean map means open water.
            return xform.MapUid is { } map && HasComp<OceanMapComponent>(map) ? 1f : 0f;
        }

        var index = _map.WorldToTile(gridUid, grid, _xform.GetWorldPosition(xform));
        return GetWaterLevelInternal(gridUid, index);
    }

    private void SetWaterLevelInternal(EntityUid grid, Vector2i index, float level)
    {
        if (!TryGetTile(grid, index, out var atmos, out var tile))
            return;

        var state = EnsureState(grid);

        ApplyLevel(grid, atmos, tile, level);
        state.Active.Add(tile);
    }

    private IEnumerable<(Vector2i Tile, float Level)> GetFloodedTilesInternal(EntityUid grid)
    {
        var result = new List<(Vector2i, float)>();
        if (!TryComp(grid, out GridAtmosphereComponent? atmos))
            return result;

        foreach (var (index, tile) in atmos.Tiles)
        {
            if (!tile.NoGridTile && tile.WaterLevel > FloodConstants.DryThreshold)
                result.Add((index, tile.WaterLevel));
        }

        return result;
    }

    private bool IsOceanSource(EntityUid grid, TileAtmosphere tile)
    {
        if (!tile.MapAtmosphere)
            return false;

        return Transform(grid).MapUid is { } map && HasComp<OceanMapComponent>(map);
    }
}
