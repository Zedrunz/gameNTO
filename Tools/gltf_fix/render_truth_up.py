import bpy, json, mathutils

placed = json.load(open('D:/Unit/gameNTO/Tools/gltf_fix/placed.json'))
bpy.ops.wm.read_factory_settings(use_empty=True)
TEX = ['room_atlas', 'room_panel', 'room_trim', 'prop_shelf', 'prop_sofa', 'prop_pillar', 'prop_ya', 'prop_yb', 'prop_yc']
SRC = ['UNMATCHED_meow_0', 'UNMATCHED_meow_1', 'UNMATCHED_meow_2', 'UNMATCHED_b_0', 'UNMATCHED_solo_0', 'UNMATCHED_cfk_0', 'UNMATCHED_yotti_0', 'UNMATCHED_yotti_1', 'UNMATCHED_yotti_2']
OBJ_MAT = {'Mesh_0.002': 0, 'Mesh_1.001': 1, 'Mesh_2.001': 2, 'Mesh_0.001': 4, 'Mesh_0.005': 5,
           'Mesh_0.003': 6, 'Mesh_1.002': 7, 'Mesh_2.002': 8}
for i in range(21):
    OBJ_MAT['mesh' if i == 0 else 'mesh.%03d' % i] = 3

mats = []
for i, name in enumerate(TEX):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    tex = m.node_tree.nodes.new('ShaderNodeTexImage')
    tex.image = bpy.data.images.load('D:/Unit/gameNTO/Tools/gltf_fix/tex/' + SRC[i])
    m.node_tree.links.new(tex.outputs['Color'], m.node_tree.nodes['Principled BSDF'].inputs['Base Color'])
    mats.append(m)

for o in placed:
    if o['obj'] not in OBJ_MAT:
        continue
    mi = OBJ_MAT[o['obj']]
    verts = [tuple(v) for v in o["verts"]]
    faces = [p['v'] for p in o['polys']]
    me = bpy.data.meshes.new(o['obj'])
    me.from_pydata(verts, [], faces)
    me.update()
    uvl = me.uv_layers.new(name='UVMap')
    for p in o['polys']:
        if not p['uv']:
            continue
        for k, li in enumerate(range(p['v'][0], p['v'][0])):
            pass
    # set uv by loop: loops are ordered per polygon matching p['v'] order
    li = 0
    for p in o['polys']:
        for k in range(len(p['v'])):
            if p['uv']:
                uvl.data[li].uv = p['uv'][k]
            li += 1
    me.materials.append(mats[mi])
    ob = bpy.data.objects.new(o['obj'], me)
    bpy.context.collection.objects.link(ob)

cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
bpy.context.collection.objects.link(cam)
cam.data.clip_end = 10000
cam.location = (-6.5, 1.5, 2.6)
tgt = mathutils.Vector(((0.5, 6.0, 7.5)))
d = (tgt - cam.location).normalized()
cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
scn = bpy.context.scene
scn.camera = cam
w = bpy.data.worlds.new('w')
scn.world = w
w.use_nodes = True
w.node_tree.nodes['Background'].inputs[1].default_value = 3.0
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
bpy.context.collection.objects.link(sun)
sun.data.energy = 3
sun.rotation_euler = mathutils.Euler((0.8, 0.2, 0.5))
scn.render.engine = 'CYCLES'
scn.cycles.device = 'CPU'
scn.cycles.samples = 24
scn.render.resolution_x = 960
scn.render.resolution_y = 600
scn.render.filepath = 'D:/Unit/gameNTO/Tools/gltf_fix/truth_up.png'
print('OBJS:', len(bpy.context.scene.objects))
import mathutils as mu
mn = mu.Vector((1e9,)*3); mx = mu.Vector((-1e9,)*3)
for ob in bpy.context.scene.objects:
    if ob.type=='MESH':
        for c in ob.bound_box:
            w = ob.matrix_world @ mu.Vector(c)
            mn = mu.Vector(map(min, mn, w)); mx = mu.Vector(map(max, mx, w))
print('BBOX', tuple(round(x,2) for x in mn), tuple(round(x,2) for x in mx))
bpy.ops.render.render(write_still=True)
print('rendered truth')
