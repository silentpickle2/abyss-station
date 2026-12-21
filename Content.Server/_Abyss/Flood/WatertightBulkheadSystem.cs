using Content.Shared._Abyss.Flood;
using Content.Shared.DoAfter;
using Content.Shared.Doors;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.Popups;
using Robust.Shared.Map.Components;

namespace Content.Server._Abyss.Flood;

/// <summary>
/// Makes <see cref="WatertightBulkheadComponent"/> doors hard to open against a large water level difference.
/// </summary>
public sealed class WatertightBulkheadSystem : EntitySystem
{
    [Dependency] private FloodSystem _flood = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedDoorSystem _door = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WatertightBulkheadComponent, BeforeDoorOpenedEvent>(OnBeforeOpened);
        SubscribeLocalEvent<WatertightBulkheadComponent, BulkheadForceOpenDoAfterEvent>(OnForceOpen);
    }

    /// <summary>
    /// Largest water level difference between opposite neighbours of the door's tile.
    /// </summary>
    public float GetLevelDifference(EntityUid uid)
    {
        var xform = Transform(uid);
        if (xform.GridUid is not { } gridUid || !TryComp(gridUid, out MapGridComponent? grid))
            return 0f;

        var tile = _map.TileIndicesFor(gridUid, grid, xform.Coordinates);
        var n = _flood.GetWaterLevel(gridUid, tile + new Vector2i(0, 1));
        var s = _flood.GetWaterLevel(gridUid, tile + new Vector2i(0, -1));
        var e = _flood.GetWaterLevel(gridUid, tile + new Vector2i(1, 0));
        var w = _flood.GetWaterLevel(gridUid, tile + new Vector2i(-1, 0));
        return Math.Max(Math.Abs(n - s), Math.Abs(e - w));
    }

    private void OnBeforeOpened(Entity<WatertightBulkheadComponent> ent, ref BeforeDoorOpenedEvent args)
    {
        if (ent.Comp.ForcingOpen)
            return;

        if (GetLevelDifference(ent) <= ent.Comp.MaxLevelDifference)
            return;

        args.Cancel();

        if (args.User is not { } user)
            return;

        _popup.PopupEntity(Loc.GetString("abyss-bulkhead-pressure"), ent, user);

        var doAfter = new DoAfterArgs(EntityManager, user, ent.Comp.ForceOpenDelay,
            new BulkheadForceOpenDoAfterEvent(), ent, ent)
        {
            BreakOnMove = true,
            BreakOnDamage = true,
            NeedHand = true,
        };
        _doAfter.TryStartDoAfter(doAfter);
    }

    private void OnForceOpen(Entity<WatertightBulkheadComponent> ent, ref BulkheadForceOpenDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled)
            return;

        args.Handled = true;
        ent.Comp.ForcingOpen = true;
        _door.TryOpen(ent, user: args.User);
        ent.Comp.ForcingOpen = false;
    }
}
