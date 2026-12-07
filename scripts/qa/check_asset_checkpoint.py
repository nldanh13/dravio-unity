#!/usr/bin/env python3
"""Read-only audit of new Unity asset checkpoint metadata. Does not import Unity."""
import argparse
import collections
from pathlib import Path
import re
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[2]
GUID = re.compile(r"^guid:\s*([0-9a-fA-F]{32})\s*$", re.M)
REF = re.compile(r"\bguid:\s*([0-9a-fA-F]{32})\b")
REQUIRED = [
    "Assets/Dravio/Art/Textures/T_Dravio_ScenicBackdrop.jpg",
    "Assets/Dravio/Art/CherrySource/SM_Tree_CherryBlossom.glb",
    "Assets/Dravio/Art/TerrainBeautyPass/SM_Cliff_Wall_Sculpted.obj",
    "Assets/Dravio/Scenes/OriginDioramaGameplay.unity",
    "Assets/Dravio/Resources/Dravio/SanctuaryAudioBank.asset",
    "Assets/Dravio/Audio/LivingWorld/Music/Music_Main.wav",
]

def paths(*args):
    raw = subprocess.check_output(["git", "-C", str(ROOT), *args])
    return set(p.decode("utf-8") for p in raw.split(b"\0") if p)

def unity_ignored(p):
    """Unity does not import hidden or tilde-suffixed folders (.NET test projects live in Tests/*~): no .meta there."""
    return any(x.startswith(".") or x.endswith("~") for x in Path(p).parts[:-1])


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--base", required=True, help="Git base commit for checkpoint")
    args = ap.parse_args()
    tracked = paths("ls-files", "-z", "--", "Assets")
    changed = paths("diff", "--name-only", "--diff-filter=ACMR", "-z", args.base + "...HEAD", "--", "Assets/Dravio")
    meta = collections.defaultdict(list)
    errors = []
    for p in sorted(tracked):
        if not p.endswith(".meta"):
            continue
        if unity_ignored(p):
            continue
        m = GUID.search((ROOT / p).read_text(encoding="utf-8-sig", errors="replace"))
        if not m:
            if p in changed:
                errors.append("Invalid GUID: " + p)
            continue
        meta[m.group(1).lower()].append(p)
    for guid, entries in meta.items():
        if len(entries) > 1 and any(p in changed for p in entries):
            errors.append("Duplicate GUID " + guid + ": " + ", ".join(entries))
    for p in sorted(changed):
        if not p.endswith(".meta") and not unity_ignored(p) and p + ".meta" not in tracked:
            errors.append("Missing tracked .meta: " + p)
    for p in REQUIRED:
        if p not in tracked or p + ".meta" not in tracked:
            errors.append("Required asset or metadata missing: " + p)
    scene = ROOT / "Assets/Dravio/Scenes/OriginDioramaGameplay.unity"
    if scene.exists():
        refs = set(x.lower() for x in REF.findall(scene.read_text(encoding="utf-8-sig", errors="replace")))
        unresolved = sorted(refs - set(meta))
        print(f"Scene GUIDs: {len(refs)} distinct, {len(unresolved)} not in tracked Assets metadata.")
        print("Unresolved GUIDs may be package or built-in Unity assets; this is not a missing-reference verdict.")
        for guid in unresolved[:50]:
            print("  external/unresolved:", guid)
    print(f"Audited {len(changed)} changed asset paths and {sum(map(len, meta.values()))} tracked metadata files.")
    if errors:
        print("\n".join(errors), file=sys.stderr)
    else:
        print("Checkpoint metadata audit PASS")
    return int(bool(errors))

if __name__ == "__main__":
    sys.exit(main())
