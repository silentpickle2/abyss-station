# Flood debug commands
cmd-setwater-desc = Sets the water level of a single tile.
cmd-setwater-help = Usage: setwater <gridId> <x> <y> <level 0-1>
cmd-floodarea-desc = Sets the water level of all tiles within a radius.
cmd-floodarea-help = Usage: floodarea <gridId> <x> <y> <radius> <level 0-1>
cmd-drain-desc = Removes all water from a grid.
cmd-drain-help = Usage: drain <gridId>
cmd-waterlevel-desc = Prints the water level at your attached entity.
cmd-waterlevel-help = Usage: waterlevel

cmd-flood-invalid-grid = Invalid grid.
cmd-flood-invalid-args = Invalid arguments.
cmd-flood-set = Set water level of { $count } tile(s) to { $level }.
cmd-flood-drained = Drained { $count } tile(s).
cmd-waterlevel-result = Water level at { $entity }: { $level }
cmd-waterlevel-no-entity = You have no attached entity.
