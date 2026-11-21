"""Submarine-style caged ceiling lamp for gameNTO.

Origin sits on the ceiling (z=0); the lamp hangs down along -Z.
Shines neutral white. Export: single mesh, FBX + GLB.
"""
import bpy
import math
from mathutils import Vector

D2R = math.radians
SCENE_NAME = "Lamp_MCP"

scene = bpy.data.scenes.get(SCENE_NAME) or bpy.data.scenes.new(SCENE_NAME)
for ob in list(scene.objects):
    bpy.data.objects.remove(ob, do_unlink=True)

bpy.context.window.scene = scene
for child in list(scene.collection.children):
    scene.collection.children.unlink(child)
for c in list(bpy.data.collections):
    if c.name.startswith("Lamp"):
        bpy.data.collections.remove(c)

coll = bpy.data.collections.new("Lamp")
scene.collection.children.link(coll)
layer = bpy.context.view_layer
layer.active_layer_collection = layer.layer_collection.children[coll.name]

# ---------------------------------------------------------------- materials
def mat(name, color, metallic=0.0, rough=0.5, emit=None, emit_strength=0.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = rough
    if emit is not None:
        bsdf.inputs["Emission Color"].default_value = (*emit, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emit_strength
    return m

M_DARK   = mat("M_SteelDark",  (0.032, 0.038, 0.045), 0.8, 0.5)
M_LIGHT  = mat("M_SteelLight", (0.155, 0.185, 0.205),  0.75, 0.42)
M_MID    = mat("M_SteelMid",   (0.085, 0.10, 0.115),   0.8, 0.46)
M_RED    = mat("M_AccentRed",  (0.32, 0.018, 0.014),   0.0, 0.55)
M_WHITE  = mat("M_LampGlow",   (0.85, 0.86, 0.84),     0.0, 0.25, emit=(1.0, 0.99, 0.96), emit_strength=12.0)
M_RUBBER = mat("M_Rubber",     (0.012, 0.014, 0.016),  0.0, 0.9)
M_COPPER = mat("M_Copper",     (0.30, 0.13, 0.055),    1.0, 0.4)

PARTS = []

def finish(ob, material, smooth=False):
    if material:
        ob.data.materials.append(material)
    if smooth:
        try:
            bpy.ops.object.shade_auto_smooth(angle=D2R(38))
        except Exception:
            bpy.ops.object.shade_smooth()
    PARTS.append(ob)
    return ob

def box(name, size, loc, material, rot=(0, 0, 0), bevel=0.0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    ob = bpy.context.object
    ob.name = name
    ob.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        mod = ob.modifiers.new("Bevel", 'BEVEL')
        mod.width = bevel
        mod.segments = 2
        mod.limit_method = 'ANGLE'
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return finish(ob, material)

def cyl(name, r, h, loc, material, rot=(0, 0, 0), verts=24, smooth=True):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=h,
                                        location=loc, rotation=rot)
    ob = bpy.context.object
    ob.name = name
    return finish(ob, material, smooth=smooth)

def cone(name, r1, r2, h, loc, material, verts=32):
    bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r1, radius2=r2,
                                    depth=h, location=loc)
    ob = bpy.context.object
    ob.name = name
    return finish(ob, material, smooth=True)

def sphere(name, r, loc, material, scale=(1, 1, 1), seg=24, rings=16):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings,
                                         radius=r, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(ob, material, smooth=True)

def torus(name, major, minor, loc, material, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor,
                                     major_segments=28, minor_segments=8,
                                     location=loc, rotation=rot)
    ob = bpy.context.object
    ob.name = name
    return finish(ob, material, smooth=True)

# ---------------------------------------------------------------- ceiling mount
cyl("Ceiling_Plate", 0.165, 0.035, (0, 0, -0.0175), M_DARK)
torus("Mount_Gasket", 0.14, 0.008, (0, 0, -0.036), M_RUBBER)
for i in range(4):
    a = i * math.tau / 4 + D2R(45)
    x, y = 0.115 * math.cos(a), 0.115 * math.sin(a)
    cyl("Mount_Bolt", 0.013, 0.016, (x, y, -0.040), M_LIGHT, verts=10)

# cable gland above the plate (goes into the ceiling)
cyl("Gland", 0.032, 0.055, (0, 0, 0.030), M_MID, verts=16)
cyl("Gland_Nut", 0.042, 0.020, (0, 0, 0.010), M_DARK, verts=6)

# junction box
cyl("Junction_Box", 0.085, 0.10, (0, 0, -0.088), M_MID)
torus("Junction_Band", 0.086, 0.006, (0, 0, -0.055), M_RED)
cyl("Junction_Base", 0.075, 0.018, (0, 0, -0.145), M_DARK)

# stem
cyl("Stem", 0.028, 0.15, (0, 0, -0.225), M_DARK)
torus("Stem_Collar_T", 0.031, 0.008, (0, 0, -0.155), M_COPPER)
torus("Stem_Collar_B", 0.031, 0.008, (0, 0, -0.298), M_COPPER)

# ---------------------------------------------------------------- shade
cone("Shade", 0.245, 0.105, 0.205, (0, 0, -0.400), M_LIGHT)
torus("Shade_Lip", 0.245, 0.012, (0, 0, -0.500), M_COPPER)
torus("Shade_Seam", 0.175, 0.006, (0, 0, -0.345), M_DARK)
# rivets on shade
for i in range(6):
    a = i * math.tau / 6 + D2R(30)
    x, y = 0.20 * math.cos(a), 0.20 * math.sin(a)
    sphere("Shade_Rivet", 0.012, (x, y, -0.43), M_DARK, seg=10, rings=6)

# ---------------------------------------------------------------- globe
sphere("Globe", 0.155, (0, 0, -0.555), M_WHITE, seg=28, rings=18)

# ---------------------------------------------------------------- guard cage
torus("Cage_Top", 0.208, 0.010, (0, 0, -0.505), M_DARK)
torus("Cage_Bottom", 0.178, 0.011, (0, 0, -0.705), M_DARK)
for i in range(6):
    a = i * math.tau / 6
    x, y = 0.196 * math.cos(a), 0.196 * math.sin(a)
    box("Cage_Rib", (0.022, 0.022, 0.215), (x, y, -0.605), M_DARK, rot=(0, 0, a))
# lower cross guard (thin, leaves most light open)
box("Guard_X", (0.30, 0.016, 0.014), (0, 0, -0.712), M_DARK)
box("Guard_Y", (0.016, 0.30, 0.014), (0, 0, -0.712), M_DARK)

# small rating tag
box("Tag", (0.055, 0.008, 0.030), (0.0, -0.202, -0.455), M_RED, bevel=0.004)

# ---------------------------------------------------------------- join
bpy.ops.object.select_all(action='DESELECT')
for ob in PARTS:
    ob.select_set(True)
bpy.context.view_layer.objects.active = PARTS[0]
bpy.ops.object.join()
lamp = bpy.context.object
lamp.name = "Lamp"
lamp.data.name = "LampMesh"

scene.cursor.location = (0, 0, 0)
bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

me = lamp.data
tris = sum(len(p.vertices) - 2 for p in me.polygons)
print(f"LAMP tris={tris} verts={len(me.vertices)} materials={[m.name for m in me.materials]}")

# ---------------------------------------------------------------- preview room
world = bpy.data.worlds.get("LampWorld") or bpy.data.worlds.new("LampWorld")
world.use_nodes = True
bg = world.node_tree.nodes["Background"]
bg.inputs[0].default_value = (0.004, 0.006, 0.009, 1)
bg.inputs[1].default_value = 1.0
scene.world = world

prev = bpy.data.collections.new("LampPreview")
scene.collection.children.link(prev)
prev_layer = layer.layer_collection.children[prev.name]
layer.active_layer_collection = prev_layer

M_WALL = mat("M_PreviewWall", (0.012, 0.015, 0.018), 0.0, 0.85)
M_FLOOR = mat("M_PreviewFloor", (0.02, 0.024, 0.028), 0.0, 0.8)

bpy.ops.mesh.primitive_plane_add(size=14, location=(0, 0, -2.30))
floor = bpy.context.object
floor.name = "Preview_Floor"
floor.data.materials.append(M_FLOOR)

bpy.ops.mesh.primitive_plane_add(size=14, location=(0, 1.6, -0.2),
                                 rotation=(D2R(90), 0, 0))
wall = bpy.context.object
wall.name = "Preview_Wall"
wall.data.materials.append(M_WALL)

bpy.ops.mesh.primitive_plane_add(size=14, location=(0, 0, 0.001))
ceil = bpy.context.object
ceil.name = "Preview_Ceiling"
ceil.data.materials.append(M_WALL)

# the actual white light
ld = bpy.data.lights.new("Lamp_Light", 'POINT')
ld.energy = 650
ld.color = (1.0, 0.99, 0.96)
ld.shadow_soft_size = 0.14
lamp_light = bpy.data.objects.new("Lamp_Light", ld)
prev.objects.link(lamp_light)
lamp_light.location = (0, 0, -0.55)

def area(name, loc, energy, size, color=(1, 1, 1)):
    d = bpy.data.lights.new(name, 'AREA')
    d.energy = energy
    d.size = size
    d.color = color
    ob = bpy.data.objects.new(name, d)
    prev.objects.link(ob)
    ob.location = loc
    direction = Vector((0, 0, -0.6)) - Vector(loc)
    ob.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    return ob

area("Fill", (-2.6, -1.8, -1.0), 45, 2.5, (0.55, 0.72, 1.0))
area("Rim", (2.4, 2.2, -0.8), 60, 2.0, (0.65, 0.8, 1.0))

cam_data = bpy.data.cameras.new("Preview_Cam")
cam = bpy.data.objects.new("Preview_Cam", cam_data)
prev.objects.link(cam)
scene.camera = cam

def aim(cam_ob, loc, target, lens):
    cam_ob.location = loc
    direction = Vector(target) - Vector(loc)
    cam_ob.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    cam_ob.data.lens = lens

scene.render.engine = 'BLENDER_EEVEE_NEXT'
scene.render.resolution_x = 900
scene.render.resolution_y = 1200
scene.render.resolution_percentage = 100
scene.eevee.taa_render_samples = 48

scene.use_nodes = True
nt = scene.node_tree
nt.nodes.clear()
rl = nt.nodes.new("CompositorNodeRLayers")
glare = nt.nodes.new("CompositorNodeGlare")
glare.glare_type = 'FOG_GLOW'
glare.quality = 'HIGH'
glare.threshold = 1.0
glare.size = 7
comp = nt.nodes.new("CompositorNodeComposite")
nt.links.new(rl.outputs["Image"], glare.inputs["Image"])
nt.links.new(glare.outputs["Image"], comp.inputs["Image"])

OUT = "D:/Unit/gameNTO/Tools/blender"
aim(cam, (2.3, -2.9, -0.95), (0, 0, -0.42), 55)
scene.render.filepath = OUT + "/lamp_hero.png"
bpy.ops.render.render(write_still=True)

aim(cam, (0.05, -3.6, -0.70), (0, 0, -0.45), 60)
scene.render.filepath = OUT + "/lamp_front.png"
bpy.ops.render.render(write_still=True)

aim(cam, (2.7, -3.6, -1.25), (0, 0.2, -1.75), 30)
scene.render.filepath = OUT + "/lamp_room.png"
bpy.ops.render.render(write_still=True)

# ---------------------------------------------------------------- export
import os
os.makedirs("D:/Unit/gameNTO/Assets/Models", exist_ok=True)

bpy.ops.object.select_all(action='DESELECT')
lamp.select_set(True)
bpy.context.view_layer.objects.active = lamp

bpy.ops.export_scene.fbx(
    filepath="D:/Unit/gameNTO/Assets/Models/Lamp.fbx",
    use_selection=True,
    object_types={'MESH'},
    axis_forward='-Z',
    axis_up='Y',
    apply_unit_scale=True,
    bake_space_transform=False,
    mesh_smooth_type='FACE',
    add_leaf_bones=False,
)
bpy.ops.export_scene.gltf(
    filepath="D:/Unit/gameNTO/Assets/Models/Lamp.glb",
    export_format='GLB',
    use_selection=True,
    export_apply=True,
)

bpy.ops.wm.save_as_mainfile(filepath=OUT + "/lamp.blend", copy=True)
print("DONE lamp build + export")
