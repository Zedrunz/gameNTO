import bpy, json, mathutils, sys

VIEW = sys.argv[sys.argv.index('--') + 1]
placed = json.load(open('D:/Unit/gameNTO/Tools/gltf_fix/placed.json'))
OBJ_MAT = {'Mesh_0.002': 0, 'Mesh_1.001': 1, 'Mesh_2.001': 2, 'Mesh_0.001': 4, 'Mesh_0.005': 5,
           'Mesh_0.003': 6, 'Mesh_1.002': 7, 'Mesh_2.002': 8}
for i in range(21):
    OBJ_MAT['mesh' if i == 0 else 'mesh.%03d' % i] = 3

COL = {'Mesh_0.002': (0.3, 0.3, 0.3), 'Mesh_1.001': (1, 0.1, 0.1), 'Mesh_2.001': (0.1, 1, 0.1),
       'Mesh_0.005': (0.1, 0.3, 1), 'Mesh_0.001': (1, 0.9, 0.1), 'mesh': (1, 0.1, 1),
       'Mesh_0.003': (0.1, 0.9, 0.9), 'Mesh_1.002': (1, 0.5, 0.1), 'Mesh_2.002': (0.6, 0.1, 1)}

bpy.ops.wm.read_factory_settings(use_empty=True)
mats = {}
for oname, c in COL.items():
    m = bpy.data.materials.new(oname)
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        if n.type != 'OUTPUT_MATERIAL':
            nt.nodes.remove(n)
    em = nt.nodes.new('ShaderNodeEmission')
    em.inputs['Color'].default_value = (*c, 1)
    nt.links.new(em.outputs['Emission'], nt.nodes['Material Output'].inputs['Surface'])
    mats[oname] = m

for o in placed:
    if o['obj'] not in OBJ_MAT:
        continue
    oname = o['obj']
    if oname not in COL:
        oname = 'mesh' if oname.startswith('mesh.') else oname
    me = bpy.data.meshes.new(o['obj'])
    me.from_pydata([tuple(v) for v in o['verts']], [], [p['v'] for p in o['polys']])
    me.update()
    me.materials.append(mats[oname])
    ob = bpy.data.objects.new(o['obj'], me)
    bpy.context.collection.objects.link(ob)

w = bpy.data.worlds.new('w')
scn = bpy.context.scene
scn.world = w
w.use_nodes = True
w.node_tree.nodes['Background'].inputs[1].default_value = 0.3

cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
bpy.context.collection.objects.link(cam)
cam.data.clip_end = 2000
cam.data.lens = 16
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
scn.cycles.samples = 8
scn.render.resolution_x = 960
scn.render.resolution_y = 600
scn.render.filepath = 'D:/Unit/gameNTO/Tools/gltf_fix/color_%s.png' % VIEW
bpy.ops.render.render(write_still=True)
print('rendered', VIEW)
