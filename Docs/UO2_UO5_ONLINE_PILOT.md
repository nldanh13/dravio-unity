# UO2–UO5 — Unity-native Online Alpha pilot

The only game implementation is Unity. This branch provides a **separate native Online pilot**, not an overwrite of the existing production-intended 3D scene/HUD. Backend currently covers four land species and Origin, not the full Unity domain.

## Open and test
- Unity 6000.6.10f1; open this branch in the existing Unity checkout. Verify compilation first.
- If assets are not generated, use Dravio > Open Game (Edit Mode only), then **Dravio > Online > Open Online Alpha**. The builder copies the existing scenery-only world to OriginOnlineAlpha, removes known preview systems/dragon placeholders, checks no legacy gameplay/session components, and attaches the native Online controller + existing DragonVisualManager/catalog/location data. Press Play. No npm/Vite.
- Enter the Seoul public publishable key and verified Alpha credentials locally. Password cleared after sign-in; no disk save. Explicit takeover only. Existing account progress is reused.
- The native right-side UI supports server collect, care, rename, placement, production toggle, Origin unlock, starter incubation/hatch, breeding/hatch, logout/global logout. Timers shown are last-server-snapshot estimates; refresh to enable completed cooldowns. Server remains sole authority. Unsupported systems are not shown; no local balance/save fallback. Uncertain actions trigger read/reconciliation, not automatic resend.
- Render placed dragons through existing pooled models, server UUID/variant/genes and confirmed growth stage, static safe ground spawn points. Missing models/points reported, no fake dragons or invented position. Full movement, camera/visual quality, safe-area/mobile layout and old CornerHud adaptation still require Unity validation. The scene uses scenery preview, not all latest gameplay-scene V18 modifications.
- Dedicated Windows/Android development build menu includes only Online scene; Android uses separate test package ID com.dravio.onlinealpha and debug signing. No store publish, no hosted frontend. No binary built in this chat. Restore project settings after build. Generated scene is local, do not commit large unreviewed scene changes.

## Release blockers
Unity Editor compilation, actual camera and spawn alignment, Windows/Android build and physical device testing; account/login/lease/reconnect on real Unity client; native UI accessibility/quality; all unsupported Unity gameplay parity (food inventory, construction, exploration, economy, quests, battles, world expansion) and audited migrations. Current local scene remains unchanged as development reference; it is not a server-backed Online game and must not be used for Online release. No paid service changes or database mutations.

## Regression checks
Added five pure C# NUnit cases to the existing Persistence .NET test suite, exercising exact microgold, snapshot fields, genes, timers, lease conflict, malformed/duplicate data and public-key gating. Scene generation validates the in-memory copy before saving, uses exactly one manager and no legacy gameplay host. Takeover and global logout require confirmation. Auth refresh 400/422 resets safely, manual polls throttled. Actual editor/Android/Windows compilation remains pending.
