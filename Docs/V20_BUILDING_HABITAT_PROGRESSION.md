# v20 — Building & Habitat progression
> **2026-12:** các phần Hybrid trong tài liệu này (sprite sảnh Lv1/2/3, màu nền habitat theo tier, thumbnail habitat) đã gỡ cùng pilot Hybrid 2.5D. Phần 3D giữ nguyên.

## Approved rules retained
No schema migration, price change, new currency or gameplay bonus. Origin starts with its existing meadow; first-home M01 remains pre-unlocked (an explicit construction requirement would require a separate onboarding/domain decision). Habitat unlock/survey and tier upgrades use existing commands, free at level 5 / 10 for tiers 2 / 3. Capacity is shared by realm, not a hard per-habitat limit. Restoration follows the existing 60 cosmetic project catalog with gold and per-world materials; no additional benefits.
## Changes
- Main Build dock opens construction hub, with habitat/grid mode, restoration, material inventory and expedition access.
- Restoration panel reads exact live gold and material quote, shows missing requirements, explicit second confirmation and revalidates project identity/price/material list and current eligibility before command dispatch. Real BuildSanctuaryProjectCommand retains immediate-save transaction handling.
- Hybrid hall chip opens restoration; use original hall Lv1/2/3 sprites at 0/4/8 projects respectively (cosmetic display milestones proposed for v20, not a new economic progression). Reuse existing material/mesh during change. Reopen Hybrid builder to refresh serialized sprite references. 3D default stays intact.
- Habitat tray shows actual residents and effective realm capacity, tier and gold multiplier; confirm checks live eligibility. Habitat chip shows tier; Hybrid ground tint changes with tier without changing navigation.
- Regression tests for restoration debit/quote invalidation and habitat data.
## Acceptance
Run CI, then Unity compile and Play Mode in both 3D and Hybrid. Check poor/funded restoration, material shortage, confirmation cancellation, stale quote, persisted project count and hall sprite switching at 4/8, tier 1/2/3, habitat unlock, placement and save/reload. Existing scene source / native asset references require local Unity generation. No device performance/visual acceptance here. Full 2D terrain art, explicit M01 construction, new production buildings, building-level economies and animation remain deferred; no claim of complete v20.
