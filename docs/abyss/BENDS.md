# The bends (decompression sickness)

Simplified on purpose. Code: `Content.Shared/_Abyss/Bends`, `Content.Server/_Abyss/Bends`.

## Nitrogen load

Humanoids that swim get a `NitrogenLoad` (0 to 1), shown as the "Nitrogen load" alert.

- Pressure depth is the map depth while the diver is submerged (water level 0.9 or more) and not in a
  `PressurizedSuit` (the heavy diving suit). Dry habitats, and suited divers, count as 0 m.
- Target load = (pressure depth - 100) / 200, clamped 0..1. Nothing above 100 m (the shelf around the outpost and the whole scuba range), half at 200 m, full at 300 m.
- Load rises toward the target at `0.01 * (1 + depth / 100)` per second (about 0.04/s at 300 m).
- Load above the target falls at 0.005 per second, so a full load takes about 200 s to clear on its own.

## Getting the bends

Once per second the ascent rate (drop in pressure depth per second) is checked. If it is above 0.4 m/s and the
load was at least 0.3, the diver gets the bends. Entering a dry habitat or taking a suit on from depth counts
as an instant, very fast ascent. Severity comes from the load:

| Load      | Severity | Effects                                                     |
|-----------|----------|-------------------------------------------------------------|
| 0.3-0.5   | 1        | joint pain popups, 20% slowdown                             |
| 0.5-0.8   | 2        | adds dizziness (woozy) and jitter, 40% slowdown             |
| 0.8-1.0   | 3        | adds 1 asphyxiation and 0.5 blunt damage per second, 5%/s chance of a 3 s stun, 60% slowdown |

The bends clear by themselves once load drops below 0.1, or in a hyperbaric chamber.

## Hyperbaric chamber

`AbyssHyperbaricChamber`: powered machine, buckle the patient in. Removes 0.035 load per second (a full
load in about 30 s) and clears the bends when load is under 0.1.

## Avoiding it

Ascend slowly (0.4 m/s is roughly 2 tiles per second on the main sector), stay above 100 m, wear the heavy
suit, or rest in the habitat before climbing. Do not run for a dry airlock after a deep dive.

## Tunables

CVars: `abyss.bends.enabled`, `min_depth`, `full_depth`, `safe_ascent_rate`. Component datafields on
`NitrogenLoad`: `GainRate`, `OffgasRate`, `BendsThreshold`, `ClearLoad`; on `HyperbaricChamber`: `TreatRate`.

## Not done

Health analyzer readout (would need an upstream edit), proper art for the chamber (tinted cryo pod) and
the alert icons (reused pressure icons), a dedicated client HUD (alerts are used instead).
