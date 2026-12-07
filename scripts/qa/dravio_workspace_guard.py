#!/usr/bin/env python3
"""Audit and optionally transfer a dirty Dravio checkout onto an updated main.

Run with Unity closed. No reset, clean, force push, auto-commit or stash pop.
Only --sync-main changes the checkout; ordinary invocation writes a local report.
"""
import argparse
import collections
import datetime as dt
import json
import os
from pathlib import Path
import subprocess
import sys


def git(root, *args, check=True):
    p = subprocess.run(["git", "-C", str(root), *args], stdout=subprocess.PIPE,
                       stderr=subprocess.PIPE)
    if check and p.returncode:
        raise RuntimeError("git " + " ".join(args) + ": " +
                           p.stderr.decode("utf-8", "replace").strip() + "\n" +
                           p.stdout.decode("utf-8", "replace").strip())
    return p


def out(root, *args):
    return git(root, *args).stdout.decode("utf-8", "replace").strip()


def parse_status(raw):
    parts = raw.split(b"\0")
    result = []
    i = 0
    while i < len(parts) and parts[i]:
        entry = parts[i]
        i += 1
        status = entry[:2].decode("ascii")
        path = os.fsdecode(entry[3:]).replace("\\", "/") if os.name == "nt" else os.fsdecode(entry[3:])
        item = {"status": status, "path": path}
        if "R" in status or "C" in status:
            item["previous_path"] = os.fsdecode(parts[i])
            i += 1
        result.append(item)
    return result


def classify(path):
    p = path.lower()
    if p.endswith(".meta"):
        return "unity_guid_and_import_settings_review"
    if p.startswith("assets/dravio/art/terrainbeautypass/"):
        return "terrain_inputs_and_generated_assets_review"
    if p.startswith("assets/dravio/art/cherrysource/") or p.startswith("assets/dravio/art/textures/"):
        return "approved_art_and_local_outputs_review"
    if p.startswith("assets/dravio/audio/") or "sanctuaryaudiobank.asset" in p:
        return "audio_review"
    if p.endswith(".unity") or p.endswith(".prefab") or p.endswith(".asset") or p.endswith(".mat"):
        return "scene_prefab_material_data_review"
    if p.startswith("assets/") or p.startswith("artsource/"):
        return "other_assets_review"
    return "source_config_other_review"


def status(root):
    return parse_status(git(root, "status", "--porcelain=v1", "-z", "--untracked-files=all").stdout)


def report(root):
    changes = status(root)
    for item in changes:
        item["category"] = classify(item["path"])
    data = {"branch": out(root, "rev-parse", "--abbrev-ref", "HEAD"),
            "head": out(root, "rev-parse", "HEAD"),
            "total": len(changes),
            "counts": dict(collections.Counter(i["category"] for i in changes)),
            "changes": changes,
            "note": "Review candidates, not deletion rules. Ignored files are not listed."}
    folder = root / ".dravio-local"
    folder.mkdir(exist_ok=True)
    path = folder / "workspace-report.json"
    path.write_text(json.dumps(data, ensure_ascii=True, indent=2), encoding="utf-8")
    print("Branch:", data["branch"], "| changes:", data["total"])
    for k, v in sorted(data["counts"].items()):
        print(f"{v:5d}  {k}")
    print("Report:", path)
    return changes


def ref(root, name):
    p = git(root, "rev-parse", "--verify", name, check=False)
    return p.stdout.decode().strip() if p.returncode == 0 else None


def ancestor(root, a, b):
    p = git(root, "merge-base", "--is-ancestor", a, b, check=False)
    if p.returncode not in (0, 1):
        raise RuntimeError(p.stderr.decode("utf-8", "replace"))
    return p.returncode == 0


def sync_main(root):
    # Refuse to act while another Git operation is underway or the index is conflicted.
    for name in ("MERGE_HEAD", "CHERRY_PICK_HEAD", "REVERT_HEAD", "rebase-merge", "rebase-apply", "sequencer"):
        path = Path(out(root, "rev-parse", "--git-path", name))
        if not path.is_absolute():
            path = root / path
        if path.exists():
            raise RuntimeError("Finish the existing Git operation first: " + name)
    if git(root, "ls-files", "-u").stdout:
        raise RuntimeError("Unmerged files exist; resolve them first.")
    git(root, "fetch", "origin", "main")
    remote = ref(root, "refs/remotes/origin/main")
    current = ref(root, "HEAD")
    local_main = ref(root, "refs/heads/main")
    if not remote or not current or not ancestor(root, current, remote):
        raise RuntimeError("Current HEAD is not included in origin/main. No files were moved.")
    if local_main and not ancestor(root, local_main, remote):
        raise RuntimeError("Local main has divergent commits. No files were moved.")
    backup = None
    if status(root):
        old = ref(root, "refs/stash")
        stamp = dt.datetime.now(dt.timezone.utc).strftime("%Y%m%dT%H%M%S%fZ")
        git(root, "stash", "push", "--include-untracked", "-m", "Dravio safe sync " + stamp)
        backup = ref(root, "refs/stash")
        if not backup or backup == old:
            raise RuntimeError("No new stash was confirmed. Stop and inspect git status.")
        pinned = "refs/dravio/workspace-backups/" + stamp
        git(root, "update-ref", pinned, backup)
        print("Local backup retained:", backup, pinned, flush=True)
        if status(root):
            raise RuntimeError("Checkout is not clean after backup; stopped. Backup retained.")
    if local_main:
        git(root, "switch", "main")
        git(root, "merge", "--ff-only", remote)
    else:
        git(root, "switch", "-c", "main", "--track", "origin/main")
    if backup:
        # apply, never pop: retain the snapshot, including untracked assets and the previous index.
        p = git(root, "stash", "apply", "--index", backup, check=False)
        if p.returncode:
            raise RuntimeError("Local changes could not be reapplied cleanly. STOP: do not discard files. "
                               "Backup retained: " + backup + "\n" +
                               p.stderr.decode("utf-8", "replace") + "\n" +
                               p.stdout.decode("utf-8", "replace"))
    print("main updated; local work retained. No files committed or pushed.")
    report(root)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sync-main", action="store_true",
                        help="explicitly back up tracked/untracked changes, fast-forward main, and reapply without dropping the backup")
    args = parser.parse_args()
    root = Path(out(Path.cwd(), "rev-parse", "--show-toplevel"))
    try:
        report(root)
        if args.sync_main:
            sync_main(root)
    except (RuntimeError, OSError) as exc:
        print("STOP:", exc, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
