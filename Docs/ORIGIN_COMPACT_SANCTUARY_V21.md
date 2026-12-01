# Origin — Compact Sanctuary v21

Approved visual direction: the supplied compact sanctuary mock-up (curved pale paved upper courtyard, small clustered buildings, nest grove left, stone entrance lower left, lotus pond lower right, open dragon lawn, whole floating-island framing). This is a first implementation using the existing scene models, not a pixel-identical recreation or generated picture baked into the game.

## Changes
- Apply once after v20 on OriginDioramaGameplay. Online regenerates from this canonical source via recipe bump, preserves previous generated scene.
- Pure art trees and known landmark models reduced a further 12–14% around their measured base; skips objects with scripts/colliders. Original model assets, plot sizes, coordinates, habitat IDs, collision/navigation data, pond, waterfall, and existing stage gates unchanged. No artificial scaling of the already-small dragon. No new geometry for fences, lights, or new model assets; retaining old landmark positions avoids invalidating interactions. 
- Pale stone paver arc and arch approach: small separated tiles follow sampled plateau heights, outside the dragon court and reserved plot/landmark/water footprints. Single combined mesh, no colliders or shadow casting. Replace prior road renderers only if enough safe tiles are generated; Undo rollback and generated asset cleanup on failure. Existing tree positions and other decorative clusters retained for now.
- Online whole-Origin framing: keep pan and anchor unlocks, allow distance up to 100 m, set 44° pitch and 34° FOV for compact scene, include new path geometry, fit bounds rather than hard-coded zoom. No progression change. Desktop cap remains 30 FPS by default.
- No database changes. No new texture assets, shadow lights, or runtime generation. Scale does not reduce triangle count; the separate cherry LOD/texture optimization remains necessary.

## Verify in Unity
Stop Play Mode, pull branch, choose Dravio > Open Game. Check [Dravio v21] line and OriginOnlineGame generated scene. Compare whole-island framing at 16:9, footprint clearances and no clipping/floating paths, care/collect, scene reopen idempotence, local reference, and F3. Report actual screenshot. Real Unity compile/geometry and frame timing untested here. Exact concept match needs additional reviewed art assets/placement work (low hedges, fences, lanterns, pond edging, individual building cluster rearrangement) and updated physical scale audit; this PR does not fabricate those assets or claim exact match.
