# Close-up Art Pass v8

PR #166. Pull and open Unity, let Package Manager resolve glTFast 6.19.0, then Open Game. No new terrain ZIP. V8 preserves existing HUD, collider, gameplay anchors, terrain caps, grass, pond, cottage and greenhouse.

- Two-sided material clones for SM_Cliff_Wall_Sculpted (_Cull = Off), and positive-scale correction for its transforms. This resolves backface culling, not physically missing triangles.
- Manifest cherry name is already correct. The imported FBX is a reduced derivative. Open Game copies the original Git LFS GLB into a separate Assets/Dravio/Art/CherrySource folder, imports it through glTFast, then fits it to the existing central tree height and foot. It keeps source materials/normals and leaves the existing tree visible if import fails. The source GLB is a 9,755,428-byte Git LFS object; if local checkout has only a pointer, run git lfs pull --include="ArtSource/Reference_ImageTo3D/01_Zone1_Meadow/SM_Tree_CherryBlossom.glb" and Open Game again. Imported source triangle count is logged; it may exceed the 3,500-triangle target and has not been optimized or profiled here.
- Fit overlapping rock modules along actual boundaries of Coastal_Terrace, Reef_Terrace and two sand supports; retire old upper rings. The deep abyss ring remains.
- Use existing normalized PF_HabitatPlot_Meadow prefab as the aquatic 3D plot visual, preserve plot root and yaw, hide only old box/rim renderers.
- Move lotus waterfall outward against visible cliff and add a short connecting lip; place up to four foliage clumps on the seam near cottage, excluding house and habitat footprints.

Acceptance: check Console V8 counts, cherry GLB material/geometry and triangle count, the cliff from both sides, sand rim, waterfall lip and 3D plots, cottage seam (at least three clumps), then reopen twice. No Unity build, shader compile or visual acceptance executed here. GLB source binaries remain in LFS.