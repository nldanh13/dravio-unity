# UO1 — Unity Online: Seoul session boundary

**Unity is the only game client.** The old TypeScript repository is historical reference for backend contracts, SQL migrations and tests, not a second game or deployment target. No React/Vite needed.

## Verify in Unity 6000.6.10f1
1. Checkout this feature branch in the existing Unity clone; wait for script import and no Console compile errors. Exit Play Mode.
2. Open **Dravio > Online > Kiểm tra kết nối Seoul**. Enter the publishable key from the existing dravio-staging project (Seoul; ref ecyszmbcymvuftfdwiyk). Only sb_publishable_ is accepted. Never enter service_role or secret key.
3. Click Khởi tạo kết nối. Enter the verified Alpha email/password locally, then Đăng nhập. Credentials are not saved, logged, or committed.
4. If a prior browser/client holds a play slot, explicitly confirm Chơi trên thiết bị này. Verify saved gold, roster, habitats, growth and starter egg match the existing account.
5. Toggle network offline then online, verify reconnect; use Đăng xuất thiết bị này before closing the window. Closing aborts pending requests and clears memory only; server session may persist until revocation or explicit takeover.

## Scope and safety
- Runtime Dravio.Online assembly uses existing Dravio.Persistence.Json parser, UnityWebRequest HTTPS, 12 s timeout, redirects disabled, memory-only access/refresh tokens, serial requests, 30 s visible polling, retry backoff, verified lease generation, explicit takeover. Snapshot parser checks safe integer ranges, unique UUIDs, known pilot species and roster counts. Probe does not submit gameplay commands (claiming a play slot/world bootstrap and local logout can change server session/initialization).
- Editor window is an integration probe, not a replacement HUD or scene. Existing DravioSessionHost, Domain, local saves, 3D assets and scene builders untouched. Do not run offline local GameSession and server-backed mutations together. No hosted backend changes or paid upgrades.
- No Unity editor/build execution available in this session; compilation and real hosted Unity login must be verified by owner. Do not mark UO1 complete before Unity Console and login checks.
- UO2: design an online runtime session adapter and immutable view mapping for existing 3D scene, keep cosmetic movement client-side; do not hydrate legacy GameState as writable state. Map server-supported care/placement/collect/hatch/breed commands with revision/request IDs and reconcile response loss. UO3: inventory, feeding, levels, exploration, construction, quests, battle, economy and catalog parity require a reviewed backend expansion before Online release. Current backend supports only 4 land species, fixed pilot rates and Origin; cannot silently replace full Unity progression.

UO2/UO3 groundwork: strict snapshot adds genes/ancestry, mutation, cooldown, discovery and both egg IDs/timers. Native command methods cover all currently supported gameplay RPCs. Each uses the confirmed revision/lease and a new UUID where applicable, disables concurrent requests, refreshes after a result, and does not blindly repeat uncertain mutations. Local GameState is not used. Hosted schema untouched. Code review only until Unity compilation and live verification.

See also [UO2–UO5 native Online pilot](UO2_UO5_ONLINE_PILOT.md).
