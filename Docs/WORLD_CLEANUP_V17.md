# World Cleanup v17

One-time pass on the saved 3D game scene, run by Dravio > Open Game (and release preparation) after v16.
Marker: `03_Zone1_OriginMeadow/WorldCleanup_v17`. It only hides, re-enables or re-winds existing objects: nothing moves
and no new geometry is created. Code: `Assets/Dravio/Environment/Editor/WorldCleanupPassV17.cs`.

| Defect seen in game | Cause | Fix |
|---|---|---|
| Stairs show as dark striped slats | `SectSteps` (v12, reused by v14) wound the tread quad downward, so it was back-face culled and only the side walls showed | Generator fixed; existing `SectV12_*Steps*` meshes get every downward-facing triangle re-wound (idempotent: a tread box has no bottom face) |
| White curved line over the sand plots | v12 re-routed the "Sun arch rising wind" LineRenderer 1.2 m above the plot caps | Ribbon renderer disabled |
| Flat waterfall card hanging in the sky | Twin waterfall cards were never re-homed by the compact layout | Legacy waterfall cards outside the v12–v16 groups are hidden: sky always, meadow/aquatic only when the connected spillway/cascade exists |
| Painted landscape background does not match the camera | v9 painted backdrop is an eye-level photo behind a high diorama camera | Backdrop off, camera back to the diorama skybox, v9-retired cloud-sea cards back on. Menu: Dravio > Công cụ > Art > Painted Backdrop On/Off (3D game) |

Runtime: photo mode hides the "drag to turn" toast while it captures, so it is not saved into the postcard. The postcard
frame and the DRAVIO SANCTUARY stamp are photo mode's own frame (toggle with the Frame button).

Not changed here: the v12–v16 island layout (tiers that overlap or float), and dragon size. Both need a check in the
Unity Editor first. Unity Editor not run for this pass.

## v17b: tier layout (in the v12 migration)
Measured offline from the committed cap and plot-support meshes (top sub-mesh triangles, scene positions):
with the first v12 targets, PLOT_A02 sat under Coastal_Terrace, PLOT_A03 was 0.7 m below the Reef top and poked out of
its cliff, PLOT_A04 was inside the Reef body above the abyss pool, PLOT_S01 lay under Twin_Island_Left and PLOT_S03
under Astral_Island; the two twin islands overlapped at the same height. New v12 targets (relative to the main
courtyard) were found by a grid search closest to the old ones under these rules: every plot support's footprint
(centre and two rings) has no other cap above it, under 5% of a tier top lies under the main plateau, under 15% under
other tiers, and same-height islands never overlap.

| Tier | old | new |
|---|---|---|
| Coastal_Terrace | -23, -2, -5 | -26.5, -2, -7.5 |
| Reef_Terrace | -27, -5.5, -13 | -25.5, -5.5, -22.5 |
| Crystal_Abyss | -25, -9.5, -20 | -16.5, -9.5, -31.5 |
| Windmill_Island | 14, 4.5, 14 | unchanged |
| Twin_Island_Left | 20, 7.5, 19 | 21.5, 7.5, 20 |
| Twin_Island_Right | 27, 7.5, 20 | 31, 7.5, 22 |
| Astral_Island | 33, 11, 24 | 38, 11, 29.5 |

Aquatic and sky plot supports also get rock sides (abyss: dark rock) instead of the greybox beige.
Only a fresh migration uses these values: discard local changes to `OriginDioramaGameplay.unity`, then Open Game.
