"""Restore the original cherry tree GLB as a Unity-ready FBX (Blender background mode).
Run from repository root after git lfs pull:
blender -b -t 2 --python scripts/art/environment/restore_cherry_blossom_glb.py
Then in Unity run Normalize Imported 3D Assets and Open Game.
"""
from pathlib import Path
import bpy

root = Path(__file__).resolve().parents[3]
source = root / "ArtSource/Reference_ImageTo3D/01_Zone1_Meadow/SM_Tree_CherryBlossom.glb"
target = root / "Assets/Dravio/Art/DioramaAssets/01_Zone1_Meadow/SM_Tree_CherryBlossom.fbx"
with source.open("rb") as f:
    if f.read(4) != b"glTF":
        raise RuntimeError("Fetch the original GLB with git lfs pull before conversion.")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(source))
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
if not meshes:
    raise RuntimeError("The GLB has no meshes; existing FBX has not been changed.")
for obj in meshes:
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
bpy.ops.export_scene.fbx(filepath=str(target), object_types={"MESH", "EMPTY"},
                         mesh_smooth_type="FACE", add_leaf_bones=False,
                         bake_anim=False, axis_forward="-Z", axis_up="Y")
print(f"Restored {len(meshes)} original GLB mesh(es) to {target}")
