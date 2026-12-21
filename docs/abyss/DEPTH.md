# Depth, crush ratings and heavy gear

Depth model: `OceanDepthComponent` on ocean maps (synced from `OceanMapComponent.Depth` by `OceanDepthSyncSystem`).
`depth = clamp(BaseDepth + distanceFromMapOrigin * GradientPerTile, BaseDepth, MaxDepth)`; gradient defaults to 0. The main sector (`OceanSectorSystem`) uses 80 m at the outpost, +0.2 m per tile, capped at 1400 m: about 200 m (Twilight) at 600 tiles, 500 m (Midnight) at 2100 tiles, 1000 m (Abyss) at 4600 tiles.
Zones are `depthZone` prototypes (`Resources/Prototypes/_Abyss/Depth/zones.yml`); a depth maps to the zone with the highest `minDepth` not above it.
API: `OceanDepthSystem.GetDepth(MapCoordinates|EntityUid)`, `GetZone(...)`.

Crush ratings: `CrushRating` component (`maxDepth` meters). Divers use the best rating of worn gear (default `abyss.crush.default_diver_rating`, 50 m).
Grids use their own `CrushRating` (add `- type: CrushRating` with `maxDepth`, or `immune: true`, to a ship's grid components) or `abyss.crush.default_grid_rating` (1500 m, high enough that Frontier POIs and ships are safe anywhere in the sector by default; give shallow-rated subs an explicit lower rating).

Cvars: `abyss.crush.enabled`, `.default_grid_rating`, `.default_diver_rating`, `.hull_interval`, `.diver_grace`.
