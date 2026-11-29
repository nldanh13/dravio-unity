# Final Art Pass v6 — verified terrain geometry

PR #166, same branch. No new external assets, no manual ZIP import. Open Game applies v6 after v5, once per scene.

## Evidence and scope
An offline inspection of the optimized terrain OBJ package found open and nonmanifold edges in the sculpted island source after merging coincident positions (207 boundary edges, 507 edges with more than two incident faces; diagnostic counts depend on the weld tolerance). Those imported models are retained as relief, not treated as closed terrain. The five original authored Zone 3/4 cap outlines in Phase1bTerrain.json were independently checked: each is flat, has 16 boundary edges forming a single loop, and has no nonmanifold edges.

## Migration
- Refine the existing V5 core rather than generate another overlapping island body. Seat both copies of the top ring at the authored cap level and preserve the V4 cap material and world-space UV scale.
- Validate all five meshes before changing scene references: weld positions at 1 mm for analysis only, reject degenerate faces, open/nonmanifold edges, inconsistent edge directions, non-positive signed volume.
- Confirm each original cap triangle's vertices and centroid are supported by the new cap, plus nine samples across the Astral portal footprint. This is a sampling test, not a gameplay collision or visual proof.
- Retire only the original cap Renderer once the replacement passes. Keep the original mesh, all colliders, plot positions, landmarks' XZ positions, and save/domain/HUD/audio unchanged. Adjust the portal's vertical grounding to 5 mm above the new surface.
- Optional editor menu: Dravio > Công cụ > Worlds > Validate Terrain Geometry. On success Open Game logs 5/5 verified generated cores. The audit is for generated cores, not a repair of the original imported OBJ topology.

## Acceptance still pending
Run Unity compilation and Open Game, inspect the v6 log and Overview/Zone 3/Zone 4 from multiple angles, verify terrain silhouette, textures and portal foot/plot clearance. Reopen twice to confirm idempotence. Check waterfalls and meadow/aquatic cliffs from v5. Imported sculpted relief may still exhibit local artifacts; visual validation remains required. No Unity execution was available during this change.