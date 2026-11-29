# Final Art Pass v4 — Sculpted Terrain Restoration

On branch visual-polish-terrain-final, PR #166. The migration runs after V3 via Dravio > Open Game, including existing generated scenes. It reuses previously imported optimized assets, never overwrites gameplay plot positions, colliders, save data, HUD or the runtime hotfix.

- Restore the original five sculpted island bodies; match each to its cap by nearest XZ centre and recess the existing closure behind the rock. If a body is missing, retain the closed V3 shell.
- Replace regular ruin cap stripes with periodic irregular stone joints and moss, add larger variable rock relief while avoiding the gate.
- Add a closed visual rock shelf and sculpted buttresses beneath the existing portal footprint, preserving portal height and position. Check actual overlap with the Habitat in Unity; the shelf is render-only.
- Tone down meadow texture and grass support caps, soften local water materials and replace the thick solid dark reef/abyss rim with warm stone, retain waterfall animation.
- Hide named distant ridge meshes, retain sky and cloud sea.

Acceptance (Unity, not executed here): Open Game twice; no duplicates or errors. Inspect Zone 3/4 silhouettes, seam continuity, portal ground contact and Habitat clearance, Aquatic waterline and fall animation, meadow support tones, overview horizon, HUD, and frame time. Confirm console line '[Dravio Art] V4 sculpted restoration: 5/5 island bodies'. This is a visual migration with generated local assets; scene output is not committed here.