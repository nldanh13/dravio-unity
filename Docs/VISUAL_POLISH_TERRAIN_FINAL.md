# Visual Polish + Terrain Beauty Pass — unified test branch

Combines PR #162 and #165 on current main (including the subsequent audio changes). No gameplay, save, domain or unlock changes. Existing terrain v1 scenes get a separate v2 finish marker on Open Game; no rebuild or reimport is required if the optimized OBJ/texture folder is still present. If missing, import the previously delivered optimized ZIP using the Art menu.

Changes beyond the two PRs:
- Journey banner pinned below both top HUD corners, independent of expanded width.
- Journey offline/chapter report, collection book and toast use the same vector parchment as the drawer, with dark ink. Existing buttons and dismiss behaviour are retained.
- Continuous shallow render-only cliff lips follow actual cap boundary triangles, including on already generated v1 scenes.
- Low moss-slate debris at ruin perimeter excludes the enlarged gate bounds.
- Open-ended horizon ridge strips replaced by closed tapered silhouettes farther from the central view.
- Separate idempotent TerrainBeautyFinish_v2 marker; no change to navigation or terrain cap height.

Still pending: Unity compile and actual visual acceptance. Inspect Overview, Ruins, Astral, Meadow, Ocean close-up, including horizon, cliff seams, waterline and gate/portal grounding. Verify the two banner states, decoration tray and photo tool layout, drawer text and offline report. Check cap seams before/after and that no extra props are created on a second Open Game. The original cherry GLB conversion remains a separate local LFS/Blender prerequisite; see VISUAL_POLISH_FINAL_SIX.md. Existing imported optimized terrain assets are reused locally; binary assets are not in this PR.

The old two PRs remain open for comparison; use this branch instead of cherry-picking them individually.
