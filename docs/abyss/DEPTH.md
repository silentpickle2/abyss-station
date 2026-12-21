# Depth, crush ratings and heavy gear

Depth model: `OceanDepthComponent` on ocean maps (synced from `OceanMapComponent.Depth` by `OceanDepthSyncSystem`).
`depth = clamp(BaseDepth + distanceFromMapOrigin * GradientPerTile, BaseDepth, MaxDepth)`; gradient defaults to 0.
Zones are `depthZone` prototypes (`Resources/Prototypes/_Abyss/Depth/zones.yml`); a depth maps to the zone with the highest `minDepth` not above it.
API: `OceanDepthSystem.GetDepth(MapCoordinates|EntityUid)`, `GetZone(...)`.

Crush ratings: `CrushRating` component (`maxDepth` meters). Divers use the best rating of worn gear (default `abyss.crush.default_diver_rating`, 50 m).
Grids use their own `CrushRating` (add `- type: CrushRating` with `maxDepth`, or `immune: true`, to a ship's grid components) or `abyss.crush.default_grid_rating` (400 m).

Cvars: `abyss.crush.enabled`, `.default_grid_rating`, `.default_diver_rating`, `.hull_interval`, `.diver_grace`.
