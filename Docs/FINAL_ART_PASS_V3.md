# Final Art Pass v3

Apply on visual-polish-terrain-final through Dravio > Open Game after pulling the branch. Reuses locally imported optimized terrain assets. No ZIP extraction needed unless the terrain assets themselves are missing.

Separate markers TerrainBeautyArt_v3 and AstralPlacement_v3 allow existing v2 scenes to upgrade once. V3 replaces mismatched Zone 3/4 visual bodies with cap-boundary shells; creates repeating weathered rock and softer grass textures; adds variable ruin debris, cliff variation, waterfall curtains and atmospheric horizon; searches for portal ground contact away from habitat plots. Portal placement may retain overlap when no feasible position is found (warning in Console). V3 does not move the plot anchors or alter domain/save data.

Unity compile and Play Mode visual validation remain pending. Verify Overview, Meadow, Ocean, Ruins, Astral, and reopen twice to check idempotence. Local scene changes remain local until explicitly committed.