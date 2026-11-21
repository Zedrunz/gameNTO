import bpy, json, mathutils, sys

VIEW = sys.argv[sys.argv.index('--') + 1]
placed = json.load(open('D:/Unit/gameNTO/Tools/gltf_fix/placed.json'))
TEX = ['room_atlas', 'room_panel', 'room_trim', 'prop_shelf', 'prop_sofa', 'prop_pillar', 'prop_ya', 'prop_yb', 'prop_yc']
SRC = ['UNMATCHED_meow_0', 'UNMATCHED_meow_1', 'UNMATCHED_meow_2', 'UNMATCHED_b_0', 'UNMATCHED_solo_0', 'UNMATCHED_cfk_0', 'UNMATCHED_yotti_0', 'UNMATCHED_yotti_1', 'UNMATCHED_yotti_2']
OBJ_MAT = {'Mesh_0.002': 0, 'Mesh_1.001': 1, 'Mesh_2.001': 2, 'Mesh_0.001': 4, 'Mesh_0.005': 5,
           'Mesh_0.003': 6, 'Mesh_1.002': 7, 'Mesh_2.002': 8}
for i in range(21):
    OBJ_MAT['mesh' if i == 0 else 'mesh.%03d' % i] = 3

bpy.ops.wm.read_factory_settings(use_empty=True)
mats = []
for i, name in enumerate(TEX):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        if n.type != 'OUTPUT_MATERIAL':
            nt.nodes.remove(n)
    tex = nt.nodes.new('ShaderNodeTexImage')
    tex.image = bpy.data.images.load('D:/Unit/gameNTO/Tools/gltf_fix/tex/' + SRC[i])
    em = nt.nodes.new('ShaderNodeEmission')
    nt.links.new(tex.outputs['Color'], em.inputs['Color'])
    nt.links.new(em.outputs['Emission'], nt.nodes['Material Output'].inputs['Surface'])
    mats.append(m)

for o in placed:
    if o['obj'] not in OBJ_MAT:
        continue
    verts = [tuple(v) for v in o['verts']]
    me = bpy.data.meshes.new(o['obj'])
    me.from_pydata(verts, [], [p['v'] for p in o['polys']])
    me.update()
    uvl = me.uv_layers.new(name='UVMap')
    li = 0
    for p in o['polys']:
        for k in range(len(p['v'])):
            if p['uv']:
                uvl.data[li].uv = p['uv'][k]
            li += 1
    me.materials.append(mats[OBJ_MAT[o['obj']]])
    ob = bpy.data.objects.new(o['obj'], me)
    bpy.context.collection.objects.link(ob)

w = bpy.data.worlds.new('w')
scn = bpy.context.scene
scn.world = w
w.use_nodes = True
w.node_tree.nodes['Background'].inputs[1].default_value = 1.0

cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
bpy.context.collection.objects.link(cam)
cam.data.clip_end = 2000
cam.data.lens = 16
# Unity camera (3.35,3.23,-5.59) looking +z  -> blender (-3.35, 5.59, 3.23) looking -y
if VIEW == 'front':
    cam.location = (-3.35, 5.59, 3.23)
    tgt = mathutils.Vector((-3.35, -3.0, 3.1))
elif VIEW == 'back':
    cam.location = (-3.35, 5.59, 3.23)
    tgt = mathutils.Vector((-3.35, 14.0, 3.0))
elif VIEW == 'top':
    cam.location = (1.0, 3.5, 20.0)
    tgt = mathutils.Vector((1.0, 3.5, 0.0))
else:
    cam.location = (12.0, 12.0, 10.0)
    tgt = mathutils.Vector((0.0, 3.5, 3.0))
d = (tgt - cam.location).normalized()
cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
scn.camera = cam
scn.render.engine = 'CYCLES'
scn.cycles.device = 'CPU'
scn.cycles.samples = 12
scn.render.resolution_x = 960
scn.render.resolution_y = 600
scn.render.filepath = 'D:/Unit/gameNTO/Tools/gltf_fix/view_%s.png' % VIEW
bpy.ops.render.render(write_still=True)
print('rendered', VIEW)
