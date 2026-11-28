"""Run with Blender --background --python scripts/art/environment/build_diorama_modules.py."""
from pathlib import Path
import bpy
from mathutils import Vector
from math import sin, cos, tau
from random import Random

out = Path(__file__).resolve().parents[3] / "Assets/Dravio/Environment/Models"
rng = Random(37)

def material(name, color):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1)
    return m

def beam(a, b, radius, mat):
    a, b = Vector(a), Vector(b)
    bpy.ops.mesh.primitive_cylinder_add(vertices=8, radius=radius, depth=(b-a).length, location=(a+b)/2)
    obj = bpy.context.object
    obj.rotation_euler = (b-a).to_track_quat('Z', 'Y').to_euler()
    obj.data.materials.append(mat)

def export(name):
    bpy.ops.export_scene.fbx(filepath=str(out/(name+".fbx")),object_types={'MESH'},add_leaf_bones=False)

bpy.ops.wm.read_factory_settings(use_empty=True)
wood = material("Bark", (.22,.12,.055))
leaf = material("Leaf", (.23,.54,.16))
beam((0,0,0),(0,0,2.5),.21,wood)
bpy.ops.mesh.primitive_uv_sphere_add(location=(0,0,3))
guide = bpy.context.object
guide.scale=(2,1.8,1.45)
for poly in guide.data.polygons: poly.use_smooth=True
for i in range(15):
    a=i*tau/9
    r=1.22 if i<9 else .62
    x,y=r*cos(a),r*sin(a)
    z=2.8+(.7 if i>=9 else 0)+rng.uniform(-.18,.18)
    if i<9: beam((0,0,1.4),(x,y,z),.09,wood)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2,radius=1,location=(x,y,z))
    obj=bpy.context.object
    obj.scale=(1.02,.86,.69)
    obj.data.materials.append(leaf)
    for poly in obj.data.polygons: poly.use_smooth=True
    mod=obj.modifiers.new("Canopy envelope normals","DATA_TRANSFER")
    mod.object=guide
    mod.use_loop_data=True
    mod.data_types_loops={'CUSTOM_NORMAL'}
    mod.loop_mapping='POLYINTERP_NEAREST'
    bpy.ops.object.modifier_apply(modifier=mod.name)
bpy.data.objects.remove(guide,do_unlink=True)
export("Diorama_Canopy")
bpy.ops.wm.read_factory_settings(use_empty=True)
frame=material("Timber",(.24,.14,.065))
glass=material("SeaGlass",(.42,.77,.73))
# Five timber portal frames and continuous faceted glazing.
profile=[(-1.5,0),(-1.5,2.1),(-.88,2.98),(0,3.3),(.88,2.98),(1.5,2.1),(1.5,0)]
for y in [-2,-1,0,1,2]:
    for (x,z),(u,v) in zip(profile,profile[1:]): beam((x,y,z),(u,y,v),.08,frame)
for x,z in profile: beam((x,-2,z),(x,2,z),.08,frame)
verts=[(x,y,z) for y in [-2,2] for x,z in profile]
faces=[(i,i+1,i+8,i+7) for i in range(6)]+[tuple(range(6,-1,-1)),tuple(range(7,14))]
mesh=bpy.data.meshes.new("Glass panels"); mesh.from_pydata(verts,[],faces); mesh.update()
panes=bpy.data.objects.new("Glazing",mesh); bpy.context.collection.objects.link(panes); mesh.materials.append(glass)
export("Diorama_Greenhouse")
