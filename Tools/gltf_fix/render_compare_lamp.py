import bpy, json, mathutils, sys

MODE = sys.argv[sys.argv.index('--') + 1]  # 'truth' or 'final'
TEX = ['room_atlas', 'room_panel', 'room_trim', 'prop_shelf', 'prop_sofa', 'prop_pillar', 'prop_ya', 'prop_yb', 'prop_yc']
SRC = ['UNMATCHED_meow_0', 'UNMATCHED_meow_1', 'UNMATCHED_meow_2', 'UNMATCHED_b_0', 'UNMATCHED_solo_0', 'UNMATCHED_cfk_0', 'UNMATCHED_yotti_0', 'UNMATCHED_yotti_1', 'UNMATCHED_yotti_2']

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
    m.diffuse_color = (1, 0, 1, 1)
    mats.append(m)

def add_mesh(name, verts, faces, uvs, matidx):
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], faces)
    me.update()
    uvl = me.uv_layers.new(name='UVMap')
    for p, uv in zip(me.polygons, uvs):
        for k, li in enumerate(range(p.loop_start, p.loop_start + p.loop_total)):
            if uv and k < len(uv):
                uvl.data[li].uv = uv[k]
    for m in mats:
        me.materials.append(m)
    for p, mi in zip(me.polygons, matidx):
        p.material_index = mi
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)

if MODE == 'truth':
    placed = json.load(open('D:/Unit/gameNTO/Tools/gltf_fix/placed.json'))
    OBJ_MAT = {'Mesh_0.002': 0, 'Mesh_1.001': 1, 'Mesh_2.001': 2, 'Mesh_0.001': 4, 'Mesh_0.005': 5,
               'Mesh_0.003': 6, 'Mesh_1.002': 7, 'Mesh_2.002': 8}
    for i in range(21):
        OBJ_MAT['mesh' if i == 0 else 'mesh.%03d' % i] = 3
    for o in placed:
        if o['obj'] not in OBJ_MAT:
            continue
        add_mesh(o['obj'], [tuple(v) for v in o['verts']], [p['v'] for p in o['polys']],
                 [p['uv'] for p in o['polys']], [OBJ_MAT[o['obj']]] * len(o['polys']))
else:
    faces = json.load(open('D:/Unit/gameNTO/Tools/gltf_fix/final_faces.json'))
    verts, fl, uvs, ms = [], [], [], []
    for f in faces:
        b = len(verts)
        for v in f['vs']:
            verts.append((v[0] / 100.0, -v[2] / 100.0, v[1] / 100.0))
        fl.append(list(range(b, b + len(f['vs']))))
        uvs.append(f['uv'])
        ms.append(f['mat'])
    add_mesh('final', verts, fl, uvs, ms)

cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
bpy.context.collection.objects.link(cam)
cam.data.clip_end = 10000
cam.data.lens = 24
cam.location = (-0.62, -0.5, 1.3)
tgt = mathutils.Vector((-0.62, 1.33, 2.63))
d = (tgt - cam.location).normalized()
cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
scn = bpy.context.scene
scn.camera = cam
scn.render.engine = 'CYCLES'
scn.cycles.device = 'CPU'
scn.cycles.samples = 8
scn.render.resolution_x = 900
scn.render.resolution_y = 700
scn.render.filepath = 'D:/Unit/gameNTO/Tools/gltf_fix/lamp_%s.png' % MODE
bpy.ops.render.render(write_still=True)
print('rendered', MODE)
