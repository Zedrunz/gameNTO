"""Simplified worn Soviet control console for the corner, with animated controls.

Textured, dark, dirty to sit inside the game room. One FBX with a single
baked animation take (levers, toggles, buttons, knobs, gauge needles).
Origin at the floor corner; front chamfer faces the room (+X,+Y diagonal).
"""
import bpy
import bmesh
import math
from mathutils import Vector, Quaternion, Euler

D2R = math.radians
SCENE_NAME = "Console_MCP"
TEX = "D:/Unit/gameNTO/Assets/Models/Textures"

scene = bpy.data.scenes.get(SCENE_NAME) or bpy.data.scenes.new(SCENE_NAME)
for ob in list(scene.objects):
    bpy.data.objects.remove(ob, do_unlink=True)

bpy.context.window.scene = scene
for child in list(scene.collection.children):
    scene.collection.children.unlink(child)
for c in list(bpy.data.collections):
    if c.name.startswith("Console"):
        bpy.data.collections.remove(c)

coll = bpy.data.collections.new("Console")
scene.collection.children.link(coll)
layer = bpy.context.view_layer
layer.active_layer_collection = layer.layer_collection.children[coll.name]

for a in list(bpy.data.actions):
    if a.users == 0:
        bpy.data.actions.remove(a)

# ---------------------------------------------------------------- materials
def image_mat(name, texfile, metallic, rough, tint=(1, 1, 1)):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(TEX + "/" + texfile, check_existing=True)
    tex.image.colorspace_settings.name = "sRGB"
    nt.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = rough
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    return m

def plain_mat(name, color, metallic=0.0, rough=0.5, emit=None, emit_strength=0.0):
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

M_PAINT  = image_mat("M_PaintWorn", "paint.png", 0.25, 0.62)
M_PAINT2 = image_mat("M_PaintWornDark", "paint_dark.png", 0.2, 0.68)
M_METAL  = image_mat("M_MetalWorn", "metal.png", 0.8, 0.45)
M_BAKE   = image_mat("M_BakeliteWorn", "bakelite.png", 0.0, 0.38)
M_DIAL   = image_mat("M_DialAged", "dial.png", 0.0, 0.5)
M_RED    = image_mat("M_RedWorn", "red.png", 0.1, 0.6)
M_INK    = plain_mat("M_StencilInk", (0.02, 0.022, 0.02), 0.0, 0.7)
M_STEN   = plain_mat("M_StencilPaint", (0.42, 0.40, 0.34), 0.0, 0.8)
M_FACE   = plain_mat("M_GaugeFace", (0.52, 0.50, 0.42), 0.0, 0.55, emit=(0.30, 0.28, 0.22), emit_strength=0.25)
M_LRED   = plain_mat("M_LampRed2", (0.2, 0.01, 0.01), 0.0, 0.3, emit=(1.0, 0.07, 0.04), emit_strength=1.6)
M_LGREEN = plain_mat("M_LampGreen2", (0.02, 0.18, 0.04), 0.0, 0.3, emit=(0.15, 0.85, 0.25), emit_strength=1.6)
M_LAMBER = plain_mat("M_LampAmber2", (0.22, 0.12, 0.01), 0.0, 0.3, emit=(1.0, 0.5, 0.08), emit_strength=1.4)

STATIC = []
MOVING = []

def register(ob, list_):
    list_.append(ob)
    return ob

def uv_cube(ob, cube=0.45):
    if not ob.data.uv_layers:
        ob.data.uv_layers.new(name="UVMap")
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.cube_project(cube_size=cube)
    bpy.ops.object.mode_set(mode='OBJECT')

def box(name, size, loc, material, rot=(0, 0, 0), bevel=0.0, moving=False, uv=True):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    ob = bpy.context.object
    ob.name = name
    ob.scale = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        bpy.context.view_layer.objects.active = ob
        mod = ob.modifiers.new("Bevel", 'BEVEL')
        mod.width = bevel
        mod.segments = 2
        mod.limit_method = 'ANGLE'
        bpy.ops.object.modifier_apply(modifier=mod.name)
    ob.data.materials.append(material)
    if uv:
        uv_cube(ob)
    return register(ob, MOVING if moving else STATIC)

def cyl(name, r, h, loc, material, rot=(0, 0, 0), verts=20, uv=True, moving=False, smooth=True):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=h,
                                        location=loc, rotation=rot)
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(material)
    if smooth:
        try:
            bpy.ops.object.shade_auto_smooth(angle=D2R(38))
        except Exception:
            bpy.ops.object.shade_smooth()
    if uv:
        uv_cube(ob)
    return register(ob, MOVING if moving else STATIC)

def torus(name, major, minor, loc, material, rot=(0, 0, 0), seg=24):
    bpy.ops.mesh.primitive_torus_add(major_radius=major, minor_radius=minor,
                                     major_segments=seg, minor_segments=6,
                                     location=loc, rotation=rot)
    ob = bpy.context.object
    ob.name = name
    ob.data.materials.append(material)
    try:
        bpy.ops.object.shade_smooth()
    except Exception:
        pass
    uv_cube(ob)
    return register(ob, STATIC)

def prism(name, legs, z0, z1, material, bevel=0.0, uv=True):
    verts = [(0, 0, z0), (legs, 0, z0), (0, legs, z0),
             (0, 0, z1), (legs, 0, z1), (0, legs, z1)]
    faces = [(0, 2, 1), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)]
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    ob.data.materials.append(material)
    bpy.context.view_layer.objects.active = ob
    if bevel > 0:
        mod = ob.modifiers.new("Bevel", 'BEVEL')
        mod.width = bevel
        mod.segments = 2
        mod.limit_method = 'ANGLE'
        bpy.ops.object.modifier_apply(modifier=mod.name)
    if uv:
        uv_cube(ob, cube=4.0)
    return register(ob, STATIC)

def disk(name, r, loc, material, rot, verts=40):
    me = bpy.data.meshes.new(name)
    coords = []
    for i in range(verts):
        a = i * math.tau / verts
        coords.append((r * math.cos(a), r * math.sin(a), 0))
    coords.append((0, 0, 0))
    faces = [(i, (i + 1) % verts, verts) for i in range(verts)]
    me.from_pydata(coords, [], faces)
    me.update()
    uvl = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        for li in poly.loop_indices:
            v = me.vertices[me.loops[li].vertex_index].co
            uvl.data[li].uv = (v.x / (2 * r) + 0.5, v.y / (2 * r) + 0.5)
    ob = bpy.data.objects.new(name, me)
    coll.objects.link(ob)
    ob.data.materials.append(material)
    ob.rotation_euler = rot
    return register(ob, STATIC)

def label(name, body, loc, size, material, rot=(D2R(90), 0, D2R(135))):
    bpy.ops.object.text_add(location=loc, rotation=rot)
    ob = bpy.context.object
    ob.name = name
    ob.data.body = body
    ob.data.align_x = 'CENTER'
    ob.data.align_y = 'CENTER'
    ob.data.size = size
    ob.data.extrude = 0.0012
    bpy.ops.object.convert(target='MESH')
    ob = bpy.context.object
    ob.data.materials.append(material)
    return register(ob, STATIC)

LEGS_LOW = 1.20
LEGS_UP = 0.92
F = Vector((1, 1, 0)).normalized()
R = Vector((1, -1, 0)).normalized()
ROTZ = D2R(135)
ROT_DISC = (D2R(90), 0, ROTZ)
ROOT_Q = Euler(ROT_DISC).to_quaternion()

def face_pos(u, z, off=0.0, legs=LEGS_UP):
    return Vector((legs / 2, legs / 2, z)) + R * u + F * off

# ---------------------------------------------------------------- body
prism("Kick", LEGS_LOW + 0.012, 0.0, 0.06, M_PAINT2, bevel=0.004)
prism("Lower_Body", LEGS_LOW, 0.06, 0.74, M_PAINT, bevel=0.006)
prism("Desk", LEGS_LOW + 0.05, 0.74, 0.80, M_PAINT2, bevel=0.005)
prism("Upper_Body", LEGS_UP, 0.80, 1.88, M_PAINT, bevel=0.006)
prism("Top_Cap", LEGS_UP + 0.025, 1.88, 1.92, M_PAINT2, bevel=0.004)

# ---------------------------------------------------------------- lower doors (plain)
for i, u in enumerate((-0.38, 0.38)):
    dloc = face_pos(u, 0.40, -0.004, LEGS_LOW)
    box("Door", (0.68, 0.024, 0.54), dloc, M_PAINT, rot=(0, 0, ROTZ), bevel=0.004)
    box("Door_Gap", (0.70, 0.010, 0.565), face_pos(u, 0.40, -0.018, LEGS_LOW), M_PAINT2, rot=(0, 0, ROTZ))
    hx = u + (0.27 if i == 0 else -0.27)
    box("Handle", (0.028, 0.030, 0.16), face_pos(hx, 0.42, 0.020, LEGS_LOW), M_BAKE, rot=(0, 0, ROTZ), bevel=0.004)
    for k in range(3):
        box("Door_Vent", (0.22, 0.006, 0.014),
            face_pos(u, 0.56 + k * 0.035, 0.014, LEGS_LOW), M_BAKE, rot=(0, 0, ROTZ))
    label("Door_Label", "РЕАКТОР" if i == 0 else "СЕТЬ",
          face_pos(u, 0.18, 0.014, LEGS_LOW), 0.038, M_STEN)

# ---------------------------------------------------------------- title stencil
label("Title", "ПУЛЬТ РЕАКТОРА", face_pos(0, 1.77, 0.008), 0.050, M_STEN)

# ---------------------------------------------------------------- gauges
GAUGE_HUB = []
for u in (-0.27, 0.27):
    hub = face_pos(u, 1.47, 0.030)
    torus("Gauge_Rim", 0.097, 0.013, face_pos(u, 1.47, 0.022), M_METAL, rot=ROT_DISC, seg=32)
    cyl("Gauge_Face", 0.092, 0.008, face_pos(u, 1.47, 0.014), M_FACE, rot=ROT_DISC, verts=32)
    for k in range(7):
        ang = D2R(-60 + k * 20)
        dirv = R * math.sin(ang) + Vector((0, 0, 1)) * math.cos(ang)
        pos = face_pos(u, 1.47, 0.021) + dirv * 0.068
        tick = box("Gauge_Tick", (0.004, 0.002, 0.015), pos, M_INK, rot=(0, 0, ROTZ))
        tick.rotation_mode = 'QUATERNION'
        tick.rotation_quaternion = Quaternion(F, ang) @ Quaternion((0, 0, 1), ROTZ)
    cyl("Gauge_Hub", 0.010, 0.012, hub, M_METAL, rot=ROT_DISC, verts=12)
    GAUGE_HUB.append(hub)

# ---------------------------------------------------------------- lamps
for i, m in enumerate((M_LGREEN, M_LRED, M_LAMBER, M_LGREEN, M_LRED, M_LAMBER)):
    u = -0.40 + i * 0.16
    cyl("Lamp_Bezel", 0.021, 0.014, face_pos(u, 1.20, 0.0), M_BAKE, rot=ROT_DISC, verts=14)
    cyl("Lamp_Lens", 0.013, 0.010, face_pos(u, 1.20, 0.011), m, rot=ROT_DISC, verts=14)

# ---------------------------------------------------------------- toggle switches (animated)
TOGGLES = []
for i in range(6):
    u = -0.40 + i * 0.16
    box("Toggle_Base", (0.050, 0.020, 0.070), face_pos(u, 1.06, 0.0), M_BAKE, rot=(0, 0, ROTZ))
    p = face_pos(u, 1.06, 0.012)
    ob = cyl("Toggle_Lever", 0.007, 0.052, p + F * 0.026, M_BAKE,
             rot=ROT_DISC, verts=8, moving=True)
    bpy.context.scene.cursor.location = p
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    ob.rotation_mode = 'QUATERNION'
    ob.rotation_quaternion = ROOT_Q
    TOGGLES.append(ob)

# ---------------------------------------------------------------- push buttons (animated)
BUTTONS = []
for i, (u, mat) in enumerate(((-0.30, M_BAKE), (-0.10, M_BAKE),
                              (0.10, M_BAKE), (0.30, M_RED))):
    p = face_pos(u, 1.305, 0.0)
    cyl("Button_Ring", 0.030, 0.012, p + F * 0.004, M_METAL, rot=ROT_DISC, verts=16)
    ob = cyl("Button", 0.022, 0.020, p + F * 0.012, mat, rot=ROT_DISC, verts=16, moving=True)
    BUTTONS.append(ob)

# ---------------------------------------------------------------- desk levers (animated)
LEVERS = []
for row_d, us in ((0.700, (-0.26, 0.0, 0.26)), (0.790, (-0.39, -0.13, 0.13, 0.39))):
    for u in us:
        base = F * row_d + R * u + Vector((0, 0, 0.80))
        box("Lever_Base", (0.095, 0.075, 0.014), base + Vector((0, 0, 0.002)),
            M_BAKE, rot=(0, 0, ROTZ))
        ob = box("Lever", (0.032, 0.032, 0.105), base + Vector((0, 0, 0.060)),
                 M_BAKE, rot=(0, 0, ROTZ), bevel=0.005, moving=True)
        bpy.context.scene.cursor.location = base
        bpy.ops.object.select_all(action='DESELECT')
        ob.select_set(True)
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
        ob.rotation_mode = 'QUATERNION'
        LEVERS.append(ob)

# ---------------------------------------------------------------- desk knobs (animated)
KNOBS = []
for u in (-0.50, 0.50):
    p = F * 0.750 + R * u + Vector((0, 0, 0.80))
    cyl("Knob_Base", 0.040, 0.012, p, M_METAL, verts=20)
    bpy.ops.mesh.primitive_cylinder_add(vertices=20, radius=0.030, depth=0.030,
                                        location=p + Vector((0, 0, 0.016)))
    knob = bpy.context.object
    knob.name = "Knob"
    knob.data.materials.append(M_BAKE)
    bpy.ops.mesh.primitive_cube_add(size=1, location=p + Vector((0, 0, 0.032)))
    ptr = bpy.context.object
    ptr.scale = (0.008, 0.006, 0.036)
    ptr.data.materials.append(M_METAL)
    bpy.ops.object.select_all(action='DESELECT')
    knob.select_set(True)
    ptr.select_set(True)
    bpy.context.view_layer.objects.active = knob
    bpy.ops.object.join()
    knob = bpy.context.object
    uv_cube(knob)
    register(knob, MOVING)
    knob.rotation_mode = 'XYZ'
    KNOBS.append(knob)

# ---------------------------------------------------------------- emergency mushroom (animated press)
p = F * 0.72 + R * 0.58 + Vector((0, 0, 0.80))
cyl("Mush_Base", 0.046, 0.014, p, M_METAL, verts=20)
cyl("Mush_Stem", 0.020, 0.030, p + Vector((0, 0, 0.016)), M_BAKE, verts=16)
mush = cyl("Mush_Cap", 0.048, 0.028, p + Vector((0, 0, 0.040)), M_RED, verts=22, moving=True)

# ---------------------------------------------------------------- gauge needles (animated)
NEEDLES = []
for hub in GAUGE_HUB:
    bpy.ops.mesh.primitive_cube_add(size=1, location=hub + Vector((0, 0, 0.030)))
    ob = bpy.context.object
    ob.name = "Needle"
    ob.scale = (0.005, 0.002, 0.068)
    ob.data.materials.append(M_INK)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bpy.context.scene.cursor.location = hub
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
    bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
    ob.rotation_mode = 'QUATERNION'
    ob.rotation_quaternion = Quaternion((0, 0, 1), ROTZ)
    NEEDLES.append(ob)
    register(ob, MOVING)

# ---------------------------------------------------------------- join static, build hierarchy
bpy.ops.object.select_all(action='DESELECT')
for ob in STATIC:
    ob.select_set(True)
bpy.context.view_layer.objects.active = STATIC[0]
bpy.ops.object.join()
body = bpy.context.object
body.name = "Reactor_Body"
body.data.name = "ReactorBodyMesh"
scene.cursor.location = (0, 0, 0)
bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

root = bpy.data.objects.new("Reactor", None)
coll.objects.link(root)
for ob in [body] + MOVING:
    ob.parent = root

# clean names for Unity
body.name = "Reactor_Body"
for i, ob in enumerate(TOGGLES):
    ob.name = f"Toggle_{i+1:02d}"
for i, ob in enumerate(BUTTONS):
    ob.name = f"Button_{i+1:02d}"
for i, ob in enumerate(LEVERS):
    ob.name = f"Lever_{i+1:02d}"
for i, ob in enumerate(KNOBS):
    ob.name = f"Knob_{i+1:02d}"
for i, ob in enumerate(NEEDLES):
    ob.name = f"Needle_{i+1:02d}"
mush.name = "Emergency_Button"

me = body.data
tris = sum(len(p.vertices) - 2 for p in me.polygons)
print(f"BODY tris={tris} verts={len(me.vertices)} mats={[m.name for m in me.materials]}")
print("moving objects:", len(MOVING))

# ---------------------------------------------------------------- animation
scene.frame_start = 1
scene.frame_end = 96
scene.render.fps = 24

def key_q(ob, frame, q):
    ob.rotation_mode = 'QUATERNION'
    ob.rotation_quaternion = q
    ob.keyframe_insert(data_path="rotation_quaternion", frame=frame)

def key_loc(ob, frame, loc):
    ob.location = loc
    ob.keyframe_insert(data_path="location", frame=frame)

# levers: staggered flips
for i, ob in enumerate(LEVERS):
    s = 1 if i % 2 == 0 else -1
    t = 10 + i * 6
    ang = D2R(20) * s
    key_q(ob, 1, Quaternion(R, 0))
    key_q(ob, t, Quaternion(R, 0))
    key_q(ob, t + 4, Quaternion(R, ang))
    key_q(ob, t + 26, Quaternion(R, ang))
    key_q(ob, t + 30, Quaternion(R, 0))
    key_q(ob, 96, Quaternion(R, 0))

# toggles: staggered small flips
for i, ob in enumerate(TOGGLES):
    t = 6 + i * 8
    ang = D2R(16) * (1 if i % 2 == 0 else -1)
    key_q(ob, 1, ROOT_Q)
    key_q(ob, t, ROOT_Q)
    key_q(ob, t + 3, Quaternion(R, ang) @ ROOT_Q)
    key_q(ob, t + 18, Quaternion(R, ang) @ ROOT_Q)
    key_q(ob, t + 21, ROOT_Q)
    key_q(ob, 96, ROOT_Q)

# buttons: press in/out
for i, ob in enumerate(BUTTONS):
    t = 14 + i * 10
    p0 = ob.location.copy()
    key_loc(ob, 1, p0)
    key_loc(ob, t, p0)
    key_loc(ob, t + 2, p0 - F * 0.008)
    key_loc(ob, t + 7, p0 - F * 0.008)
    key_loc(ob, t + 10, p0)
    key_loc(ob, 96, p0)

# mushroom press
mp = mush.location.copy()
key_loc(mush, 1, mp)
key_loc(mush, 66, mp)
key_loc(mush, 68, mp - Vector((0, 0, 0.008)))
key_loc(mush, 76, mp - Vector((0, 0, 0.008)))
key_loc(mush, 80, mp)
key_loc(mush, 96, mp)

# knobs rotate back and forth
for i, ob in enumerate(KNOBS):
    base_q = Quaternion((0, 0, 1), 0)
    a = D2R(40) * (1 if i == 0 else -1)
    for f, q in ((1, base_q), (18, base_q), (34, Quaternion((0, 0, 1), a)),
                 (50, Quaternion((0, 0, 1), a)), (70, base_q), (96, base_q)):
        key_q(ob, f, q)

# gauge needles: slow sweep
for i, ob in enumerate(NEEDLES):
    qb = Quaternion((0, 0, 1), ROTZ)
    for f in (1, 16, 32, 48, 64, 80, 96):
        sweep = D2R(10) * math.sin(((f - 1) / 95.0) * math.tau + i * 2.1)
        key_q(ob, f, Quaternion(F, sweep) @ qb)

# ---------------------------------------------------------------- preview room
world = bpy.data.worlds.get("ConsoleWorld") or bpy.data.worlds.new("ConsoleWorld")
world.use_nodes = True
bg = world.node_tree.nodes["Background"]
bg.inputs[0].default_value = (0.004, 0.006, 0.008, 1)
bg.inputs[1].default_value = 1.0
scene.world = world

prev = bpy.data.collections.new("ConsolePreview")
scene.collection.children.link(prev)
layer.active_layer_collection = layer.layer_collection.children[prev.name]

floor_mat = bpy.data.materials.new("M_PreviewFloor")
floor_mat.use_nodes = True
nodes = floor_mat.node_tree.nodes
links = floor_mat.node_tree.links
bsdf = nodes["Principled BSDF"]
checker = nodes.new("ShaderNodeTexChecker")
checker.inputs["Scale"].default_value = 22.0
checker.inputs["Color1"].default_value = (0.030, 0.034, 0.035, 1)
checker.inputs["Color2"].default_value = (0.060, 0.065, 0.066, 1)
links.new(checker.outputs["Color"], bsdf.inputs["Base Color"])
bsdf.inputs["Roughness"].default_value = 0.5

M_WALL = plain_mat("M_PreviewWall2", (0.012, 0.016, 0.015), 0.0, 0.85)

bpy.ops.mesh.primitive_plane_add(size=16, location=(6, 6, 0))
floor = bpy.context.object
floor.name = "Preview_Floor"
floor.data.materials.append(floor_mat)

bpy.ops.mesh.primitive_plane_add(size=14, location=(6, -0.005, 1.6), rotation=(D2R(-90), 0, 0))
wall_y = bpy.context.object
wall_y.name = "Preview_Wall_Y"
wall_y.data.materials.append(M_WALL)

bpy.ops.mesh.primitive_plane_add(size=14, location=(-0.005, 6, 1.6), rotation=(0, D2R(90), 0))
wall_x = bpy.context.object
wall_x.name = "Preview_Wall_X"
wall_x.data.materials.append(M_WALL)

def area(name, loc, energy, size, color=(1, 1, 1), target=(0, 0, 1.0)):
    d = bpy.data.lights.new(name, 'AREA')
    d.energy = energy
    d.size = size
    d.color = color
    ob = bpy.data.objects.new(name, d)
    prev.objects.link(ob)
    ob.location = loc
    direction = Vector(target) - Vector(loc)
    ob.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    return ob

area("Key", (3.4, 3.4, 3.4), 450, 3.0, (1.0, 0.97, 0.92))
area("Fill", (5.2, 0.5, 1.6), 100, 3.0, (0.6, 0.75, 1.0))
area("Rim", (0.5, 5.2, 2.4), 150, 2.5, (0.7, 0.85, 1.0))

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
scene.render.resolution_x = 1000
scene.render.resolution_y = 1150
scene.render.resolution_percentage = 100
scene.eevee.taa_render_samples = 48

scene.use_nodes = True
nt = scene.node_tree
nt.nodes.clear()
rl = nt.nodes.new("CompositorNodeRLayers")
glare = nt.nodes.new("CompositorNodeGlare")
glare.glare_type = 'FOG_GLOW'
glare.quality = 'HIGH'
glare.threshold = 1.2
glare.size = 6
comp = nt.nodes.new("CompositorNodeComposite")
nt.links.new(rl.outputs["Image"], glare.inputs["Image"])
nt.links.new(glare.outputs["Image"], comp.inputs["Image"])

OUT = "D:/Unit/gameNTO/Tools/blender"
scene.frame_set(30)
aim(cam, (4.1, 1.15, 1.95), (0.42, 0.42, 0.95), 46)
scene.render.filepath = OUT + "/console_corner.png"
bpy.ops.render.render(write_still=True)

scene.frame_set(60)
aim(cam, (3.4, 3.4, 1.50), (0.35, 0.35, 0.98), 55)
scene.render.filepath = OUT + "/console_front.png"
bpy.ops.render.render(write_still=True)

aim(cam, (2.85, 2.2, 1.50), (0.30, 0.30, 1.20), 78)
scene.render.filepath = OUT + "/console_panel.png"
bpy.ops.render.render(write_still=True)

# ---------------------------------------------------------------- export
import os
os.makedirs("D:/Unit/gameNTO/Assets/Models", exist_ok=True)

bpy.ops.object.select_all(action='DESELECT')
root.select_set(True)
body.select_set(True)
for ob in MOVING:
    ob.select_set(True)
bpy.context.view_layer.objects.active = body

bpy.ops.export_scene.fbx(
    filepath="D:/Unit/gameNTO/Assets/Models/Reactor.fbx",
    use_selection=True,
    object_types={'MESH', 'EMPTY'},
    axis_forward='-Z',
    axis_up='Y',
    apply_unit_scale=True,
    bake_space_transform=False,
    mesh_smooth_type='FACE',
    add_leaf_bones=False,
    bake_anim=True,
    bake_anim_use_all_actions=False,
    bake_anim_use_nla_strips=False,
    bake_anim_force_startend_keying=True,
    bake_anim_step=1.0,
    bake_anim_simplify_factor=0.0,
    path_mode='COPY',
    embed_textures=True,
)
bpy.ops.export_scene.gltf(
    filepath="D:/Unit/gameNTO/Assets/Models/Reactor.glb",
    export_format='GLB',
    use_selection=True,
    export_apply=True,
    export_animations=True,
)

bpy.ops.wm.save_as_mainfile(filepath=OUT + "/reactor_console.blend", copy=True)
print("DONE console build + export")
