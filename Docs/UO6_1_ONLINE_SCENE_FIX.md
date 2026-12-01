# UO6.1 — Online scene creation guard
A Windows Unity Editor screenshot reported the generic "Expected one enabled Online controller with one valid visual manager and locations" during scene generation. The message alone cannot distinguish duplicates, missing components, wrong active scene or missing links. The screenshot also shows many earlier Console errors whose text is unknown.

The builder now creates a disposable copy of the saved scenery scene before touching components, explicitly activates the copy and places the controller in that scene. It removes preview-only roots and stale Online/dragon visual drivers in that copy only; legacy session/HUD/living components are still rejected. A fresh enabled controller and one linked manager are required, along with catalog, location asset and perspective camera. It saves, reopens, validates serialized references, and installs the final scene only after validation. Failed attempts clean up only their own temporary scene. Existing invalid scenes are preserved; a separate Rebuild Online Alpha (keep backup) menu can regenerate them with confirmation. The scene validation menu prints counts, hierarchy paths and link/activation conditions rather than a generic error.

## Verify on the build machine
1. Exit Play Mode, pull the fix, wait for Unity compilation. Save any scene work.
2. In Console, click Clear and enable Collapse (does not fix compilation errors; makes new error text easier to inspect).
3. Dravio > Online > Open Online Alpha. If an old invalid Online scene already exists, use Rebuild Online Alpha (keep backup) and confirm.
4. Confirm the hierarchy root scene is OriginOnlineAlpha and exactly one Dravio Server Online controller exists. Dravio > Online > Validate Online Alpha scene, then Play.
5. If generation fails, send the first fresh red error and the detailed [Dravio Online] diagnostic. Do not delete Library, source scenes, or reset accounts.
No Unity Editor binary was available to execute this fix here. CI metadata/domain checks cannot prove actual scene construction. No backend/credentials/game balance changes.
