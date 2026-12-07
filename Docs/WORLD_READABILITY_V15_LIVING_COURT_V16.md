# World Layout & Navigation v15 / Living Court v16

## Goal
Readable, cozy connected sanctuary, not more visual density. Applied through Open Game/release migration after v14. Separate section markers and scene backup, no save/economy changes. Existing v14 terrain, artwork, rain, eggs and HUD retained.

## v15
- Reserve an open grass courtyard near authored origin_meadow spawns; find a safe radius 1.6–2.8m. Keep building/plot/pond and dressing footprints clear.
- Surface-sampled shared road network to nest, greenhouse, Sun Gate, cottage, stall and lotus. Main corridors approximately 2.1m with 0.9m clearance target on secondary paths. Approach points favour camera-facing building side; not a certified doorway or walkable navmesh. Attempt links to existing aquatic, upper, ruins landings. Keep v12 path network if any of six building links fail; still reserve the courtyard and avoid overlapping its border with old paths. Log unlinked exits. The camera-policy marker is independent of successful physical court generation.
- Ruins horizontal scale .90 -> 19% reduction in plan area (not guaranteed screen area), retain gate scale and Y, add new embedded foothill shoulder, refit cloud veils. Ruins has no canonical plot IDs.
- Overview 26 degrees, 89% width/84% height fit, leave HUD space. Scene-resolved local views 36 degrees; Aquatic 38 degrees to show more terrace surfaces. Legacy adaptive camera remains unchanged. Highlight selected region and show brief bilingual orientation hints; existing unlocks continue to apply.
- Aquatic and sky positions remain v14 rather than retranslate already-fused meshes. Existing connected cascades, wind route and stairs retained; verify all three water surfaces and destination visibility before another geometry move.

## v16 first safe implementation
Use existing EnvironmentInteractions, SanctuaryNavigationSurface, behaviour policy and Domain rules, not an independent controller. Clone only the scene's interaction registry data and add up to three ground points (rest, stargaze, inspect_rune) using approved templates, same origin_meadow habitat, actual cap-height tolerance, footprint clearance and successful path from an authored spawn. No new point if these checks fail. Original locations/interaction data not edited; same save IDs, no new domain commands. Existing ground A*, animation cues, reservations, weather and day phases remain. Actual cross-habitat/cross-zone traversal is NOT added: Domain travel, unlocks and species locomotion/volume rules must govern that separately. No new resource economy, research/evolution/expedition mechanics. These are proposed functional zoning, not shipped gameplay features.

## Validation
CI type-check stubs updated to match the Unity APIs already used by v13 rain; no test disabled. Added camera regression for custom local pitch persistence and resetting to legacy preset. Unity acceptance: inspect all six building routes, stair exits, open grass for dragons, pond/plots unobstructed, ruin shape/gate/veil, full overview, local camera, and actual dragon ground actions. Check Console for counts/skipped migrations; second Open Game should not repeat successful sections. Generated scene/asset checkpoint still required after visual acceptance. Unity Editor not run here; do not claim all placements or new spots succeed until measured.
