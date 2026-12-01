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
