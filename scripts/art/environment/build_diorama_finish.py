"""Blender --background --python-exit-code 1 --python scripts/art/environment/build_diorama_finish.py"""
import bpy
from pathlib import Path
from mathutils import Vector

root = Path(__file__).resolve().parents[3]
models = root / 'Assets/Dravio/Environment/Models'

def export(name):
    bpy.ops.export_scene.fbx(filepath=str(models/(name+'.fbx')), object_types={'MESH'}, add_leaf_bones=False)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(models/'Origin_VIS3c/SM_ENV_Fairytale_Cottage.fbx'))
house = next(o for o in bpy.context.scene.objects if o.type=='MESH')
mesh = house.data
paint = mesh.color_attributes.active_color
assert paint and paint.domain=='CORNER'
mesh.materials.clear()
for name in ('Timber','SlateRoof','AmberGlass','Planter','Foundation'):
    mesh.materials.append(bpy.data.materials.new(name))
# The source uses vertex paint and point UVs. Preserve ornaments by classifying
# the painted glass and planters separately from the roof above the eaves.
for poly in mesh.polygons:
    r,g,b = paint.data[poly.loop_start].color_srgb[:3]
    z = (house.matrix_world @ poly.center).z
    poly.material_index = (2 if b>r and g>r and 1<z<1.7 else 3 if g>r and g>b
                           else 4 if z<.26 else 1 if z>1.97 else 0)
assert len({p.material_index for p in mesh.polygons})==5
export('Diorama_CottagePainted')

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(root/'ArtSource/Origin_VIS10_Butterfly/Origin_Butterfly_Amber.glb'))
export('Diorama_AmberButterfly')

bpy.ops.wm.read_factory_settings(use_empty=True)
def rail(a,b,width):
    a,b=Vector(a),Vector(b)
    bpy.ops.mesh.primitive_cube_add(size=1,location=(a+b)/2)
    o=bpy.context.object
    o.scale=(width,width,(b-a).length)
    o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler()
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    mod=o.modifiers.new('Worn edges','BEVEL')
    mod.width=.035; mod.segments=2
    bpy.ops.object.modifier_apply(modifier=mod.name)
for x,h in [(-1,.99),(1,1.08)]:
    rail((x,0,0),(x+.04,0,h),.16)
for z in [.34,.76]:
    rail((-1,.04,z),(1,.04,z+.05),.13)
export('Diorama_MeadowFence')
