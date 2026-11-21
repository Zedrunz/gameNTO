"""Build a low-poly sci-fi reactor for gameNTO (Blender 4.2, via MCP addon).

Front of the machine faces -Y. Units are meters. Origin at floor centre.
"""
import bpy
import math
from mathutils import Vector

D2R = math.radians

# ---------------------------------------------------------------- scene setup
SCENE_NAME = "Reactor_MCP"
old_scene = bpy.context.scene

scene = bpy.data.scenes.get(SCENE_NAME)
if scene is None:
    scene = bpy.data.scenes.new(SCENE_NAME)

# wipe only our own scene contents on re-runs
for ob in list(scene.objects):
    bpy.data.objects.remove(ob, do_unlink=True)

bpy.context.window.scene = scene
for child in list(scene.collection.children):
    scene.collection.children.unlink(child)
for c in list(bpy.data.collections):
    if c.name.startswith("Reactor"):
        bpy.data.collections.remove(c)

coll = bpy.data.collections.new("Reactor")
scene.collection.children.link(coll)
layer = bpy.context.view_layer
layer.active_layer_collection = layer.layer_collection.children[coll.name]

# ---------------------------------------------------------------- materials
def mat(name, color, metallic=0.0, rough=0.5, emit=None, emit_strength=0.0, alpha=1.0):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = rough
    if emit is not None:
        bsdf.inputs["Emission Color"].default_value = (*emit, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emit_strength
    if alpha < 1.0:
        bsdf.inputs["Alpha"].default_value = alpha
        m.surface_render_method = 'BLENDED'
    return m

M_DARK   = mat("M_SteelDark",  (0.032, 0.038, 0.045), 0.8, 0.5)
M_LIGHT  = mat("M_SteelLight", (0.155, 0.185, 0.205),  0.75, 0.42)
M_MID    = mat("M_SteelMid",   (0.085, 0.10, 0.115),   0.8, 0.46)
M_RED    = mat("M_AccentRed",  (0.32, 0.018, 0.014),  0.0, 0.55)
M_CYAN   = mat("M_CoreGlow",   (0.01, 0.10, 0.10),     0.0, 0.3, emit=(0.05, 0.88, 0.78), emit_strength=2.2)
M_ORANGE = mat("M_WarnGlow",   (0.30, 0.02, 0.012),    0.0, 0.3, emit=(1.0, 0.10, 0.05), emit_strength=2.0)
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
            try:
                bpy.ops.object.shade_smooth()
            except Exception:
                pass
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

def sphere(name, r, loc, material, scale=(1, 1, 1), seg=20, rings=12):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings,
                                         radius=r, location=loc)
    ob = bpy.context.object
    ob.name = name
    ob.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return finish(ob, material, smooth=True)

def torus(name, major, minor, loc, material, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor,
                                     major_segments=32, minor_segments=8,
                                     location=loc, rotation=rot)
    ob = bpy.context.object
    ob.name = name
    return finish(ob, material, smooth=True)

def hose(name, p1, p2, sag, r, material):
    cu = bpy.data.curves.new(name, 'CURVE')
    cu.dimensions = '3D'
    cu.bevel_depth = r
    cu.bevel_resolution = 3
    cu.resolution_u = 12
    sp = cu.splines.new('BEZIER')
    sp.bezier_points.add(1)
    a, b = sp.bezier_points
    a.co = p1
    b.co = p2
    mid = (Vector(p1) + Vector(p2)) / 2
    a.handle_left_type = a.handle_right_type = 'AUTO'
    b.handle_left_type = b.handle_right_type = 'AUTO'
    a.handle_right = Vector(p1) + Vector((0, 0, -sag))
    b.handle_left = Vector(p2) + Vector((0, 0, -sag * 0.4)) + Vector((0, -sag * 0.2, 0))
    ob = bpy.data.objects.new(name, cu)
    coll.objects.link(ob)
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.selected_objects:
        o.select_set(False)
    ob.select_set(True)
    bpy.ops.object.convert(target='MESH')
    ob = bpy.context.object
    return finish(ob, material, smooth=True)

def label(name, text, loc, size, material):
    bpy.ops.object.text_add(location=loc, rotation=(D2R(90), 0, 0))
    ob = bpy.context.object
    ob.name = name
    ob.data.body = text
    ob.data.align_x = 'CENTER'
    ob.data.align_y = 'CENTER'
    ob.data.size = size
    ob.data.extrude = 0.0015
    bpy.ops.object.convert(target='MESH')
    ob = bpy.context.object
    return finish(ob, material)

# ---------------------------------------------------------------- base
box("Base_Plate", (1.34, 0.70, 0.10), (0, 0, 0.05), M_DARK, bevel=0.012)
box("Base_Hazard", (1.352, 0.712, 0.030), (0, 0, 0.108), M_RED, bevel=0.006)
box("Pedestal", (1.10, 0.58, 0.24), (0, 0, 0.25), M_DARK, bevel=0.018)
# feet
for sx in (-1, 1):
    for sy in (-1, 1):
        cyl("Foot", 0.035, 0.02, (sx * 0.58, sy * 0.27, 0.012), M_MID, verts=12)
# pedestal vents
for i in range(4):
    box("Vent", (0.52, 0.018, 0.016), (0, -0.292, 0.175 + i * 0.045), M_MID)
# red tick marks on pedestal front (callback to the old panel)
for i, x in enumerate((-0.105, 0, 0.105)):
    box("Tick", (0.028, 0.016, 0.10), (x, -0.298, 0.285), M_RED)

# ---------------------------------------------------------------- electronics bay
box("Lower_Bay", (1.02, 0.52, 0.26), (0, 0, 0.50), M_LIGHT, bevel=0.014)
# inset console face
box("Console", (0.44, 0.03, 0.19), (0, -0.262, 0.50), M_DARK, bevel=0.008)
box("Console_Screen", (0.24, 0.012, 0.095), (0, -0.281, 0.525), M_CYAN)
for x in (-0.105, 0.0, 0.105):
    sphere("Led", 0.014, (x, -0.282, 0.452), M_ORANGE, seg=12, rings=8)
for x in (-0.185, 0.185):
    cyl("Button", 0.019, 0.014, (x, -0.279, 0.452), M_MID, rot=(D2R(90), 0, 0), verts=14)
# side vents on bay
for sx in (-1, 1):
    for i in range(3):
        box("SideVent", (0.015, 0.30, 0.02), (sx * 0.513, 0, 0.44 + i * 0.05), M_DARK)

# ---------------------------------------------------------------- flanges
cyl("Bottom_Flange", 0.43, 0.08, (0, 0, 0.67), M_DARK)
torus("Gasket_Bottom", 0.365, 0.022, (0, 0, 0.714), M_RUBBER)
cyl("Top_Flange", 0.43, 0.08, (0, 0, 1.62), M_DARK)
torus("Gasket_Top", 0.365, 0.022, (0, 0, 1.576), M_RUBBER)

# flange bolts
for i in range(8):
    a = i * math.tau / 8 + math.pi / 8
    x, y = 0.385 * math.cos(a), 0.385 * math.sin(a)
    cyl("BoltB", 0.017, 0.022, (x, y, 0.718), M_LIGHT, verts=10)
    cyl("BoltT", 0.017, 0.022, (x, y, 1.572), M_LIGHT, verts=10)

# ---------------------------------------------------------------- chamber cage
for i in range(4):
    a = D2R(45 + i * 90)
    x, y = 0.355 * math.cos(a), 0.355 * math.sin(a)
    box("Cage_Strut", (0.055, 0.055, 0.86), (x, y, 1.145), M_MID, rot=(0, 0, a + D2R(45)))
for z in (0.84, 1.16, 1.48):
    torus("Cage_Ring", 0.362, 0.018, (0, 0, z), M_MID)

# ---------------------------------------------------------------- core
cyl("Core_Rod", 0.055, 0.80, (0, 0, 1.145), M_DARK)
cyl("Core_Column", 0.085, 0.60, (0, 0, 1.145), M_CYAN, verts=24)
for z in (0.90, 1.145, 1.39):
    torus("Core_Ring", 0.145, 0.014, (0, 0, z), M_CYAN)
# dark segment collars over the glow so it does not read as a white blob
for z in (0.99, 1.10, 1.21, 1.32):
    torus("Core_Collar", 0.088, 0.012, (0, 0, z), M_DARK)
# fission rods around core with glowing tips
for i in range(6):
    a = i * math.tau / 6 + D2R(30)
    x, y = 0.205 * math.cos(a), 0.205 * math.sin(a)
    cyl("Fuel_Rod", 0.012, 0.72, (x, y, 1.145), M_LIGHT, verts=10)
    sphere("Rod_Tip_T", 0.020, (x, y, 1.505), M_CYAN, seg=12, rings=8)
    sphere("Rod_Tip_B", 0.020, (x, y, 0.785), M_CYAN, seg=12, rings=8)
# top / bottom core caps
cyl("Core_Cap_B", 0.13, 0.07, (0, 0, 0.775), M_DARK, verts=20)
cyl("Core_Cap_T", 0.13, 0.07, (0, 0, 1.515), M_DARK, verts=20)

# ---------------------------------------------------------------- top
cyl("Top_Cap", 0.345, 0.10, (0, 0, 1.705), M_LIGHT)
cyl("Top_Lid", 0.30, 0.045, (0, 0, 1.775), M_MID)
for r in (0.12, 0.20, 0.27):
    torus("Lid_Rib", r, 0.011, (0, 0, 1.80), M_DARK)
cyl("Hatch", 0.095, 0.028, (0, 0, 1.80), M_DARK, verts=20)
for i in range(8):
    a = i * math.tau / 8
    x, y = 0.285 * math.cos(a), 0.285 * math.sin(a)
    cyl("Top_Bolt", 0.014, 0.018, (x, y, 1.762), M_MID, verts=8)

for sx in (-1, 1):
    cyl("Exhaust", 0.06, 0.32, (sx * 0.17, 0.04, 1.90), M_DARK)
    cyl("Exhaust_Cap", 0.075, 0.05, (sx * 0.17, 0.04, 2.085), M_RED)
    torus("Exhaust_Ring", 0.062, 0.010, (sx * 0.17, 0.04, 1.78), M_COPPER)

# beacon
cyl("Beacon_Base", 0.038, 0.05, (0.24, -0.19, 1.77), M_DARK, verts=12)
sphere("Beacon_Glow", 0.048, (0.24, -0.19, 1.81), M_ORANGE, scale=(1, 1, 0.75))

# ---------------------------------------------------------------- side tanks
for sx in (-1, 1):
    x = sx * 0.62
    box("Tank_Bracket", (0.16, 0.16, 0.10), (sx * 0.545, -0.02, 0.60), M_MID, bevel=0.008)
    cyl("Tank", 0.085, 0.56, (x, -0.02, 0.56), M_LIGHT)
    cap_b = sphere("Tank_Cap_B", 0.085, (x, -0.02, 0.28), M_LIGHT, scale=(1, 1, 0.55))
    sphere("Tank_Cap_T", 0.085, (x, -0.02, 0.84), M_LIGHT, scale=(1, 1, 0.55))
    torus("Tank_Band", 0.087, 0.012, (x, -0.02, 0.56), M_RED)
    label("Tank_Label", "O2" if sx < 0 else "H2", (x, -0.109, 0.655), 0.062, M_DARK)
    cyl("Tank_Valve", 0.028, 0.07, (x, -0.02, 0.885), M_MID, verts=12)
    torus("Valve_Wheel", 0.048, 0.010, (x, -0.02, 0.915), M_RED, rot=(D2R(90), 0, 0))
    hose("Hose", (x, 0.02, 0.885), (sx * 0.30, 0.18, 0.72), 0.14, 0.018, M_RUBBER)
    # pressure gauge
    cyl("Gauge", 0.035, 0.02, (sx * 0.545, -0.10, 0.50), M_DARK,
        rot=(D2R(90), 0, 0), verts=14)
    cyl("Gauge_Face", 0.026, 0.004, (sx * 0.545, -0.112, 0.50), M_CYAN,
        rot=(D2R(90), 0, 0), verts=14)

# ---------------------------------------------------------------- join
bpy.ops.object.select_all(action='DESELECT')
for ob in PARTS:
    ob.select_set(True)
bpy.context.view_layer.objects.active = PARTS[0]
bpy.ops.object.join()
reactor = bpy.context.object
reactor.name = "Reactor"
reactor.data.name = "ReactorMesh"

scene.cursor.location = (0, 0, 0)
bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

# statistics
me = reactor.data
tris = sum(len(p.vertices) - 2 for p in me.polygons)
print(f"REACTOR tris={tris} verts={len(me.vertices)} materials={[m.name for m in me.materials]}")

# ---------------------------------------------------------------- preview rig
world = bpy.data.worlds.get("ReactorWorld") or bpy.data.worlds.new("ReactorWorld")
world.use_nodes = True
bg = world.node_tree.nodes["Background"]
bg.inputs[0].default_value = (0.006, 0.009, 0.013, 1)
bg.inputs[1].default_value = 1.0
scene.world = world

ground_mat = mat("M_Ground", (0.02, 0.025, 0.03), 0.0, 0.75)
bpy.ops.mesh.primitive_plane_add(size=30, location=(0, 0, -0.002))
ground = bpy.context.object
ground.name = "Preview_Ground"
ground.data.materials.append(ground_mat)

def area(name, loc, energy, size, color=(1, 1, 1), rot=None):
    d = bpy.data.lights.new(name, 'AREA')
    d.energy = energy
    d.size = size
    d.color = color
    ob = bpy.data.objects.new(name, d)
    coll.objects.link(ob)
    ob.location = loc
    if rot:
        ob.rotation_euler = rot
    else:
        direction = Vector((0, 0, 1.0)) - Vector(loc)
        ob.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    return ob

area("Key", (3.0, -3.4, 4.2), 520, 3.2, (0.95, 0.97, 1.0))
area("Fill", (-4.0, -2.4, 2.0), 150, 4.0, (0.55, 0.75, 1.0))
area("Rim", (-0.6, 3.6, 3.0), 320, 3.0, (0.70, 0.90, 1.0))
area("Front", (0.0, -3.0, 1.6), 80, 2.0, (0.8, 0.9, 1.0))

cam_data = bpy.data.cameras.new("Preview_Cam")
cam = bpy.data.objects.new("Preview_Cam", cam_data)
coll.objects.link(cam)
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
scene.render.film_transparent = False
scene.eevee.taa_render_samples = 48

# compositor glow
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
aim(cam, (2.7, -3.7, 2.35), (0, 0, 0.98), 58)
scene.render.filepath = OUT + "/reactor_hero.png"
bpy.ops.render.render(write_still=True)

aim(cam, (0.35, -4.4, 1.25), (0, 0, 1.0), 62)
scene.render.filepath = OUT + "/reactor_front.png"
bpy.ops.render.render(write_still=True)

aim(cam, (1.5, -2.2, 1.45), (0, 0, 1.18), 85)
scene.render.filepath = OUT + "/reactor_core.png"
bpy.ops.render.render(write_still=True)

# ---------------------------------------------------------------- export
import os
os.makedirs("D:/Unit/gameNTO/Assets/Models", exist_ok=True)

# hide preview helpers from export by selecting only the reactor
bpy.ops.object.select_all(action='DESELECT')
reactor.select_set(True)
bpy.context.view_layer.objects.active = reactor

bpy.ops.export_scene.fbx(
    filepath="D:/Unit/gameNTO/Assets/Models/Reactor.fbx",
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
    filepath="D:/Unit/gameNTO/Assets/Models/Reactor.glb",
    export_format='GLB',
    use_selection=True,
    export_apply=True,
)

# save a copy of the blend next to the sources, keep current file untouched
bpy.ops.wm.save_as_mainfile(filepath=OUT + "/reactor.blend", copy=True)

print("DONE reactor build + export")
