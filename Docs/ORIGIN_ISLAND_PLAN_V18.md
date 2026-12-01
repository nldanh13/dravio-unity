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
- v18b (after the first Unity check): the four meadow plots stand on the flat plateau, so their raised support discs
  and the shells named for them are hidden (the seams drew lines across the lawn); v12/v14 build no skirt or
  shoulder for a hidden support. Trees whose trunk is in the court or within 1.6 m of a plot/building footprint are
  hidden too, and v12 dressing adds one backdrop tree per building at 0.7 size (was three full-size trees).
- v18c (screenshot review): the cherry tree is scaled 0.55 (its canopy covered the north lawn); every tree that
  stays on the main island is scaled 0.7 about its base; lone fence pieces are hidden and v12 dressing places no rim
  fences; the pier pavilion / shore deck is hidden when its centre hangs past the plateau edge; v12 dressing places
  6 rim clumps (was 16) and the lotus bank one clump per 1.8 m (was 0.9 m); v15 accepts its road network when only
  the lotus pond approach fails (the pond borders the open court).
- Ruins: target moved 6 m further south-east to (33, -4.5, -27) from the main centre, so the plateau no longer sits
  under the lotus waterfall, and the ruins gate is scaled 0.7 about its base (v15 still keeps that size).
- Aquatic and sky tiers: after the tier move, an `LM_*` / `SM_Prop_*` model that overlaps a plot of its zone (the
  windmill on PLOT_S01) slides across its own tier until it clears every plot by 0.5 m (at most 8 m, same height).
- The v3 warm-rock shells (`V3_Shell_*`, meadow and aquatic) get a moss top tint (`M_SectV12_ShellMossTopV18`):
  their white top read as a flat beige band between the grass and the cliffs.
- Aquatic plots that sit wholly on a dry tier top (PLOT_A01 on the sand terrace) are set on the tier and their
  support disc is hidden (it drew a curved ledge through the plot). Water tiers keep their sand-island supports.
- Sky: the Astral portal is scaled 0.7 about its base (it towered over the buildings and a pillar hung past the island).
- Ruins: sculpted floating-rock chunks that now stand inside the plaza are hidden.
- Plot pads (the gameplay slot, not its support) slide up to 3 m across their own support top when an aquatic pad
  comes within 0.8 m of a higher tier's top outline (its cliff) or a sky pad lies under the v12 stone bridge.
- Sky island tops are their plot supports with plain greybox sides: each rim gets the main island's sculpted cliff
  model every ~2.4 m, tops tucked 7 cm under the grass, in the v12 warm-rock material.
- HUD (runtime, not editor): building name chips in the 3D game sit above the visible model's bounds instead of a
  fixed height above the first object with the landmark's name, so "Kho"/"Bách khoa" follow the moved, smaller
  buildings. The care bar's three meter labels no longer use best-fit text, which drew nothing when the Vietnamese
  line was taller than its 18 px box.
- The v12 stepping-stone network and v12 dressing (trees, edge clumps, fences) treat the court as a footprint, so
  they stay out of it. Later passes (v13–v17) read the new positions as before.
- Plot `Size` and the canonical layout data are unchanged; the runtime reads plot position and yaw from the scene.
- Aquatic and sky tier targets (v17b) are unchanged because the main plateau keeps its size.

## v19: island declutter (`IslandDeclutterPassV19.cs`)
A one-time pass after v17 (marker `03_Zone1_OriginMeadow/IslandDeclutter_v19`). It runs on a scene that already went
through v12–v17, so Open Game applies it without discarding the scene. It only hides or rescales existing objects:
- the dark stone ring around the dragon court and the v12 / Sun Arch stepping-stone trails (the light v15 roads stay);
- every meadow fence piece (plot objects excluded);
- mossy rock clumps: none in the court; the rest keep 3 m apart and stay only within 2.6 m of the rim or 1.6 m of the
  lotus pond;
- trees whose trunk is on a plot (+1 m) or in the court, or whose canopy covers the middle of a plot (the cherry stays);
- the ruins gate, scaled 0.75 again about its base (0.53 of the authored size), so it no longer fills the foreground;
- aquatic and sky: a sculpted cliff or rock chunk (under 10 m) that rises through a plot pad.
- meadow plots: any disc or ring still drawn around a plot (pieces named for the plot, the v14 plot shoulders, or a
  flat piece 0.9–2.6× the plot size centred within 2.5 m of it and level with the lawn) is hidden and the pad is set on
  the lawn. Hidden names are logged as `[Dravio v19] Plot discs hidden: ...`;
- the plot on the dry upper sand terrace (`Coastal_Terrace`): the same for its sand disc (0.9–1.9×), terrace pieces kept;
- an aquatic pad less than 1 m under a water surface is lifted, with its sand island, to 0.18 m above the water;
- the mangrove dock is sunk by 8% of its height so its flat hexagon of baked ground goes under the sand.

Console line: `[Dravio v19] Island declutter: ...`.

## v20: island polish (`IslandPolishPassV20.cs`)
One-time pass after v19 (marker `03_Zone1_OriginMeadow/IslandPolish_v20`), also applied by Open Game without
discarding the scene:
- the stone steps from the main plateau to the sand terrace are rebuilt 3.2 m wide (was 2.1 m) in a light sandstone
  (`M_SectV12_SandstoneStepsV20`, #E6D6AF, no moss) on the same landing points; the old steps are hidden;
- each uploaded coral cluster is sunk by 35% of its height so its grey rock base goes under the water.
- every enabled v12/v14 water ribbon (lotus spillway, lotus shore curtain, aquatic cascades) is rebuilt as two curved
  layers with the same material: an outer sheet bulging 0.22× its width away from the cliff and a core 0.62× as wide
  bulging 0.38× with offset streaks. Where a fall lands on a terrace (within 0.7 m), a foam ring and three low splash
  cards (`M_SectV12_FallFoamV20`) sit at its foot. The flat ribbon is hidden. Dragons keep their size (by request).

The photo-mode postcard frame (`SanctuaryPhotoMode`) now sizes the name plate to its line (220–640 px) and puts a
smaller stamp (96 px) on the paper border's corner instead of over the picture.

Console line: `[Dravio v20] Island polish: ...`.

## Applying
The committed `OriginDioramaGameplay.unity` is pre-v12. Discard local changes to that scene, then run
Dravio > Open Game: v12–v17 run once in order and save the scene.

## Validation
Layout measured offline (Python, scene YAML + cap mesh). Unity Editor not run here: check the Console line
`[Dravio v18] Origin island plan: 10 plots/buildings placed ...`, the court lawn, building scale and that every plot
can still be built on.
