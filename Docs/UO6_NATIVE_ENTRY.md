# UO6 — Unity native entry flow (closed Alpha)
## Setup and use
1. Pull this branch into dravio-unity, open Unity 6000.6.10f1, wait for script compile.
2. Build machine only: Dravio > Online > Cấu hình kết nối (một lần). Paste Seoul project's sb_publishable_ key. This writes one local, ignored public-client TextAsset. Never use or store a secret/service_role key. No player password or token is saved. The client key is bundled, public by design. No key entry in the player.
3. Dravio > Online > Open Online Alpha, then Play. Or use the two dedicated Online build menus. Existing generated scenes use the updated component automatically.
4. Logo/splash → HTTPS Auth health check → login → choose S01 → explicit Enter → lease status/CAS claim (confirmation for takeover) → load world_open_v5 → native 3D pilot. Server selection does not claim a lease or bootstrap a world until Enter. Only S01 is available. The health time is measured HTTP round-trip to Auth, not a gameplay ping.
5. Logout returns to login, clears in-memory tokens, despawns previous dragons. Lost connection preserves last admitted snapshot read-only while reconnecting; lost lease clears world and requires explicit transfer. No automatic uncertain gameplay resend. All gameplay calls still use backend generation and revision guards.
## Scope
This is a screen-state flow in the existing Unity Online scene (not seven duplicated scenes); the same 3D scenery and title art direction are retained and the centred entry UI changes into the existing right-side pilot HUD. World render gated by confirmed snapshot; scenery assets already loaded. The loading stage waits on real requests, no fake % progress. No new Supabase project or migration. Auth health endpoint from Supabase API key docs. Existing auth/RPC contracts were cross-checked with the tested historical client.
## Remaining release gates
- This is closed Alpha: signup/password recovery/email OTP stay disabled pending approved SMTP/templates. Session tokens memory-only; no automatic login across restart until native secure storage is implemented (not PlayerPrefs).
- Application.version shown; no remote minimum-version policy/maintenance flag, patch CDN or authoritative shard directory yet. S01 is one logical server, not multiple databases. Actual gameplay RTT and availability not inferred from Auth health.
- Native screen-state logic covered by pure .NET policy tests; actual Unity Editor compilation, UI visual layout, real health/auth/select/takeover/disconnect flow and Windows/Android builds must be tested. Current Online pilot world is not full existing gameplay parity or release-ready. No paid services, no production deployment.

Additional safeguards: an occupied slot is sticky across disconnects; takeover control follows network/backoff state; resuming a backgrounded app requires revalidation before new commands; numeric Retry-After is respected with bounded backoff. No automatic lease transfer.
