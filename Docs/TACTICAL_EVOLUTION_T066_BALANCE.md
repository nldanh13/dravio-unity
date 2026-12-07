# T06.6 — balance baseline
No new mechanics or tuning without measured evidence. 108 deterministic practice matches + two repeatability matches and sandbox check. Production planner/resolver; normalized 30 HP, fixed enemy behavior, no RNG.
- 60: four three-dragon teams (two Common, one Rare, one mixed celestial), three maps, five AI focuses, Lv10 default circuits, no relic/bond.
- 18: same Common mixed team, same Sky carrier, Balanced, three maps, all relics incl None.
- 18: six starting permutations of Common mixed at Lv1, three maps.
- 12: celestial team with/without existing Water inheritance, Common team with/without Guard bond, all maps.
Default circuit selection can leave an inherited affinity unequipped; this is default-loadout access, not optimized fourth-element builds. Rarity comparison confounded by anatomy/skills. Zero relic activation can reflect carrier or AI. No human win-rate estimates.

Run:
```
dotnet test "Assets/Dravio/Tests/Domain/DotNet~/Dravio.Domain.Tests.csproj" --filter FullyQualifiedName~TacticalBalanceTests --logger "console;verbosity=detailed"
```
DRAVIO_BALANCE rows: suite, team, map, focus, variant, outcome, rounds, plan commands, total legal candidate forecasts, peak per suggestion, surviving HP, survivors, actual damage, reactions, relic uses, bond participation. DRAVIO_BALANCE_SUMMARY: outcomes, mean rounds, peak, runner elapsed milliseconds. Candidate ceiling 126 equipped and 976 sandbox (conservative bounds, not observed counts). Assert legality, exact preview/commit, terminal within 12 rounds, command/candidate limits, repeatability. No changes to AI scoring or rewards.

Review Common wins, timeout and stalled positions, starting-order sensitivity, paired relic effects and candidate counts before tuning. Provisional target 4–8 rounds, not a hard threshold. Unity device profiling (p50/p95 Suggest Team latency, allocations) and first-time player comprehension/manual taps still required; elapsed runner time not mobile benchmark. T07/T08 remain paused until evidence review.

## Evidence capture
The initial general CI passed on Linux and Windows, but its default console logger did not retain individual balance rows. A targeted read-only GitHub Actions job now runs the filtered matrix with detailed logging, validates all 108 distinct rows by suite, produces CSV and grouped Markdown, and uploads the report. No tuning until this evidence is available. The report is a runner simulation, not a Unity/device measurement.
