# v22 — Combat & Equipment (phase 1)
Source of scope: Docs/DRAVIO_COMBAT_AND_EQUIPMENT_SPEC.md sections 6.1–6.6 and existing U7.1/U7.2 engine.
- Existing 15 PvE stages and 1–3 team members, battle stats, rewards, and claim replay unchanged. Boss stages currently have three opponents; no claim of Boss 3v1.
- All candidates reachable by pages of 12, selection slots shown, all legal actions reachable by pages of 6, target slot labels distinguish identical species. Existing portraits reused.
- Auto selects one legal action with Master AI and independent deterministic seed, submits normal choices. 1x/2x adjusts UI delay, not game rules. Auto pauses on closing the fight modal. Reopen Arena to resume unclaimed ongoing/won battle in memory for same save. Abandon has confirmation; no reward without accepted claim. No persistence of unfinished fights.
- Regression tests cover deterministic auto, canonical replay, pages and save identity.
- Explicitly deferred: front/back damage and promotion, combos/break, timing tap, boss 3v1, weekly raid, PvP and real relic inventory/equip/upgrade. Spec §6 marks balance and reward decisions requiring approval, and §6.4 gives contradictory upgrade formulas, no drop/cost rules. No fake equipment, new currencies or buffs. No change to save schema or Domain stats.
- Unity acceptance: open Arena from More, pick >12 roster, select up to 3, compare manual/auto with all legal choices, close/resume/abandon, test 1x/2x, win/claim and lose, compare 3D/Hybrid at mobile resolution. No Unity execution performed by this change.

Follow-up: stable candidate order, stale-turn callback guard, same-save/duplicate-claim guard, live reward preview, no repeated modal entrance animation while a fight refreshes. Arena still uses text/portrait battle UI, not 3D combat animations.
