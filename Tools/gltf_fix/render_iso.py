import bpy, json, mathutils, sys
NAME = sys.argv[sys.argv.index('--') + 1]
placed = json.load(open('D:/Unit/gameNTO/Tools/gltf_fix/placed.json'))
TEX = ['UNMATCHED_meow_0','UNMATCHED_meow_1','UNMATCHED_meow_2','UNMATCHED_b_0','UNMATCHED_solo_0','UNMATCHED_cfk_0','UNMATCHED_yotti_0','UNMATCHED_yotti_1','UNMATCHED_yotti_2']
OBJ_MAT = {'Mesh_0.002': 0, 'Mesh_1.001': 1, 'Mesh_2.001': 2, 'Mesh_0.001': 4, 'Mesh_0.005': 5, 'Mesh_0.003': 6, 'Mesh_1.002': 7, 'Mesh_2.002': 8}
for i in range(21):
    OBJ_MAT['mesh' if i == 0 else 'mesh.%03d' % i] = 3
bpy.ops.wm.read_factory_settings(use_empty=True)
mats = {}
for i, t in enumerate(TEX):
    m = bpy.data.materials.new(t)
    m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        if n.type != 'OUTPUT_MATERIAL':
            nt.nodes.remove(n)
    tex = nt.nodes.new('ShaderNodeTexImage')
    tex.image = bpy.data.images.load('D:/Unit/gameNTO/Tools/gltf_fix/tex/' + t)
    em = nt.nodes.new('ShaderNodeEmission')
    nt.links.new(tex.outputs['Color'], em.inputs['Color'])
    nt.links.new(em.outputs['Emission'], nt.nodes['Material Output'].inputs['Surface'])
    mats[i] = m
TARGET = [x for x in placed if x['obj'] == NAME][0]
for o in [TARGET]:
    me = bpy.data.meshes.new(NAME)
    me.from_pydata([tuple(v) for v in o['verts']], [], [p['v'] for p in o['polys']])
    me.update()
    uvl = me.uv_layers.new(name='UVMap')
    li = 0
    for p in o['polys']:
        for k in range(len(p['v'])):
            if p['uv']:
                uvl.data[li].uv = p['uv'][k]
            li += 1
    me.materials.append(mats[OBJ_MAT[NAME]])
    ob = bpy.data.objects.new(NAME, me)
    bpy.context.collection.objects.link(ob)
xs = [v[0] for v in TARGET['verts']]; ys = [v[1] for v in TARGET['verts']]; zs = [v[2] for v in TARGET['verts']]
cx = (min(xs)+max(xs))/2; cy = (min(ys)+max(ys))/2; cz = (min(zs)+max(zs))/2
ext = max(max(xs)-min(xs), max(ys)-min(ys), max(zs)-min(zs))
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
bpy.context.collection.objects.link(cam)
cam.data.clip_end = 100
cam.data.lens = 40
cam.location = (cx + ext*0.9, cy + ext*0.9, cz + ext*0.7)
d = (mathutils.Vector((cx, cy, cz)) - cam.location).normalized()
cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
w = bpy.data.worlds.new('w'); scn = bpy.context.scene; scn.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[1].default_value = 1.0
scn.camera = cam
scn.render.engine = 'CYCLES'; scn.cycles.device = 'CPU'; scn.cycles.samples = 8
scn.render.resolution_x = 640; scn.render.resolution_y = 480
scn.render.filepath = 'D:/Unit/gameNTO/Tools/gltf_fix/iso_%s.png' % NAME.replace('.', '_')
bpy.ops.render.render(write_still=True)
print('rendered', NAME, 'ext', round(ext,2))
