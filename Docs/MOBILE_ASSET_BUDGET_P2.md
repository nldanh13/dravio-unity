# P2 — Mobile asset budget & reviewed LODs

P1 baseline: 510.3k authored near triangles, 365 pre-batch draw estimate, 193 MB textures. Those are not measured device GPU frame counters. This PR does not change P1 or claim savings.

## Workflow
1. Open the canonical Local Development Game; stop Play mode. Dravio > Công cụ > Hiệu năng > P2 - Audit vật thể scene. The selection variant also accepts a selected prefab asset/scene hierarchy.
2. Read Logs/DravioMobileAssetAudit.md. Prioritize the heaviest LOD0 rows, missing/weak LOD reductions, large textures and repeated static mesh/material pairs. Inactive objects and alternative LODs are included, not a visible frame. Name-based categories are hints, unknowns require manual classification. Prefab parts with separate LODGroups are separate rows; selection may be partial.
3. For an explicitly selected plain, opaque, static decoration with a readable single-submesh mesh, no baked lighting/extra vertex channels/children/scripts, use P2 - Tạo LOD thử cho vật tĩnh đã chọn. Produces separate meshes and two distance levels, retaining original source, materials and collider; no cull threshold for the distant LOD. Approximate 40%/10% targets, not guarantees; abort if either reduction is inadequate. Generated mesh assets remain after Undo; remove only unreferenced copies manually. No automatic scene saving. Do not run on dragons, hero assets or terrain. Review UV seams, silhouettes, shadows, sorting, shader compatibility, selection and movement before saving. Do not enable source mesh read/write globally merely to bypass the guard.
4. Save only approved changes to canonical scene; rebuild Online using Dravio > Open Game. Audit both scenes, compare identical camera and device settings. Runtime dragons are audited separately in Play mode. Verify rendering and server care as before.

## Proposed asset budgets (triangles per complete object)
Grass 60/20/0; flowers and small rocks 200/80/20; fence 300/120/40; lantern 400/160/60; tree 1200/480/120; cherry 3000/1200/300; building 4000/1600/400; small dragon 5000/2000/600; adult dragon 8000/3200/800. LOD2 grass zero is a review target, not an automatic cull action. These budgets are aggressive starting goals, not measured Rise of Kingdoms values; existing rigs may require much higher limits. Existing PerfBudgetPolicy scene budgets are untouched.

## Acceptance
Unity compile and actual menu execution; save/reopen and compare both modes. On phone, measure same zoom/scene/quality, CPU/GPU frame time, p95, actual triangles, draw calls, memory and 10-minute thermal stability; check Frame Debugger for batching. Pure policy tests are included in integration suite; Unity/phone results pending. Atlas, verified instancing, chunk rendering and animated dragon LODs are separate phases. No server, economy, save, source model or existing scene changes.
