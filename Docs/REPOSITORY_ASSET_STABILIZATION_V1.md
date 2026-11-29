# Repository & Asset Pipeline Stabilization v1

## Findings
Main includes 20 tracked DioramaAssets FBX metadata files. The example DragonNest meta stores meshCompression 1, while the previous postprocessor imposed Medium (2) at import. Existing import settings now remain authoritative; the new-asset defaults still apply when importSettingsMissing is true. This deliberately does not silently normalize all tracked or local metadata, change GUIDs, or revert the developer's existing Medium settings. Audio defaults likewise apply to first import only.

The V11 material clone was being invoked even when its scene migrations were complete; this is now lazy. Two-sided variants are preserved after creation. Failed section markers are included in their Undo group. The backdrop no longer triggers a global AssetDatabase refresh on every Open Game, and its edit-time positioning only runs on actual setup changes. The display diagnostic no longer modifies renderer bindings or persistent materials during Play; disabled legacy renderers are not repaired. Edit-mode repair remains active for visible imported models.

## Safe transfer for the existing dirty checkout
Close Unity. In a terminal at the project root run:
    py -3 scripts/qa/dravio_workspace_guard.py
This writes .dravio-local/workspace-report.json, with paths, Git statuses and review categories. No changes to Assets, commits or branches. The report is ignored; share it for review if desired. Categories are not discard rules.

To explicitly transfer work to main after the art branch has been merged:
    py -3 scripts/qa/dravio_workspace_guard.py --sync-main
The tool fetches origin/main, refuses divergent/unmerged history, uses git stash push --include-untracked (appends rather than overwrites), pins that snapshot with refs/dravio/workspace-backups/, fast-forwards main, and applies the exact snapshot with --index without dropping it. Existing stashes remain. If Git detects conflicts, stop; the backup remains. No commits or pushes. Ignored files and external downloads are not captured. Close Unity before running.

## Official assets and generated content
Keep Unity .meta files paired with their assets; never globally ignore .meta, .unity, .prefab, .mat or the TerrainBeautyPass folder. The current local scene, imported terrain package, source backdrop, audio metadata and generated assets are not present in full on GitHub. Do not assume they are disposable. Review the local report and then publish an approved scene + referenced assets + matching metadata in a separate asset checkpoint commit/PR, or deliberately establish a reproducible generation process. Generated assets may contain unique GUIDs; no automatic removal or broad ignore has been introduced. Existing tracked asset import settings can be deliberately standardized later via an audited Unity reimport.

## Verification
Run Python unittest discovery in scripts/qa. Unity 6000.6.10f1 acceptance: on a backed-up local checkout, apply outstanding migrations once, close Unity, capture git status, reopen/Open Game twice without edits, close again, compare the status and inspect Console plus scene. Initial imports may still generate metadata for assets missing it on GitHub; only redundant writes are targeted here. No Unity editor execution or access to the developer's 1,069 local changes is available from the connector.
