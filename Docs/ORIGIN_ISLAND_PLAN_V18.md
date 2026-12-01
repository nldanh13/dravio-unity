# Origin island plan v18

## Goal
The main island read as crowded: buildings were 1.25x their authored size (v12 compaction), plots hung over the rim
or touched buildings, and small props were scattered across the area where dragons walk. v18 keeps the island
size and gives it a clear plan: smaller buildings around the rim and an open lawn in the middle for the dragons.

## What changes (inside `ApplySectCompoundV12`, replacing `SectCompactMeadow`)
`Environment/Editor/OriginIslandPlanV18.cs`, `SectPlanMeadowV18`:

| Item | Centre (x, z) | Notes |
|---|---|---|
| PLOT_M01 (meadow) | -15, -0.75 | yaw squared to 0 |
| PLOT_M02 | -6.5, 12 | yaw 0 |
| PLOT_M03 (warm rocks) | 5.75, 12.5 | yaw 0 |
| PLOT_M04 (pondbank) | 15, 0.25 | yaw 0, beside the lotus pond |
| Sanctuary cottage | 14.75, 7 | x0.7 |
| Greenhouse | -16, 5.75 | x0.7 |
| Dragon nest | -13, -7 | x0.7 |
| Cherry tree (GLB) | -13, 11 | x0.7 |
| Sun archway | -3, -11 | x0.7, south entrance |
| Market stall | 0, 13 | x0.7 |
| Lotus pond | unchanged | its waterfall chain stays connected |

- Positions are footprint centres, measured offline against the Main_Plateau cap: every footprint is at least 0.5 m
  inside the rim, 0.8 m from its neighbours and outside the dragon court.
- Dragon court = `flatRectXZ` of `Environment/Data/OriginSanctuaryLocations.json` (x -8.6..8.6, z -7..7.4), where the
  dragons spawn and wander. Gameplay data is not edited.
- Small pieces standing on a building's old footprint (landmark proxy, lanterns, stones, retired FBX cherry, the
  building light) move and shrink with it. Lights move but are not scaled.
- Small loose props (under 4 m wide, 8 m tall, not water) left in the court or under a new footprint are hidden
  (renderer disabled), never deleted. Nothing near the lotus pond is touched.
- The v12 stepping-stone network and v12 dressing (trees, edge clumps, fences) treat the court as a footprint, so
  they stay out of it. Later passes (v13–v17) read the new positions as before.
- Plot `Size` and the canonical layout data are unchanged; the runtime reads plot position and yaw from the scene.
- Aquatic and sky tier targets (v17b) are unchanged because the main plateau keeps its size.

## Applying
The committed `OriginDioramaGameplay.unity` is pre-v12. Discard local changes to that scene, then run
Dravio > Open Game: v12–v17 run once in order and save the scene.

## Validation
Layout measured offline (Python, scene YAML + cap mesh). Unity Editor not run here: check the Console line
`[Dravio v18] Origin island plan: 10 plots/buildings placed ...`, the court lawn, building scale and that every plot
can still be built on.
