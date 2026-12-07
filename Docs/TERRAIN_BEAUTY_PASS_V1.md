# Terrain Beauty Pass v1.0

This is a presentation-only migration, independent of PR #162. It is opt-in via the optimized ZIP (not the original high-poly ZIP). Import it via Dravio > Công cụ > Art > Import Terrain Beauty Pass ZIP, then Dravio > Open Game. The existing 3D gameplay scene is upgraded once, and newly generated worlds also receive the pass. The ZIP is delivered separately; binary assets are not in this PR. OBJ + rebaked color atlases need no new glTF package. Optimized GLBs are supplied separately for DCC use.

Budgets (source → optimized): Floating Island 4,818,050 → 3,499, Cliff 95,330 → 2,500, Foliage 94,476 → 900, Lotus 99,142 → 800. Original normal/metallic maps not retained; smooth normals and rebaked albedo. Exact texture appearance is pending visual review.

Implementation: five physical island landforms (the twin islands count as two); preserve top caps and colliders, replace rock submesh with sculpted art; overlay 16 main/6 per aquatic terrace cliffs; up to 48 deterministic foliage placements excluding plot/landmark centers; five lotus clusters and hide flat proxies. Grass uses repeat 8x8 and anisotropy 4. PC SSAO intensity .45/radius .8, mobile untouched for performance. No domain/save changes.

Acceptance: import ZIP, open game, review all camera anchors and top-cap seams, terrain silhouette and aquatic waterfalls, foliage clearance, lotus waterline and pavilion, verify gameplay navigation/plots, check visual stage veil behavior, verify mobile/PC frame time, reopen twice (no duplicates). Unity compilation and play mode have not been run here. If the assets are missing the migration skips; do not commit the original high-poly ZIP. Commit the imported asset folder including generated materials and .meta files after validation.
