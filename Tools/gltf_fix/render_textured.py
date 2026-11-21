import bpy, json, mathutils

faces = json.load(open('D:/Unit/gameNTO/Tools/gltf_fix/final_faces.json'))
bpy.ops.wm.read_factory_settings(use_empty=True)
TEX = ['room_atlas', 'room_panel', 'room_trim', 'prop_shelf', 'prop_sofa', 'prop_pillar', 'prop_ya', 'prop_yb', 'prop_yc']
SRC = ['UNMATCHED_meow_0', 'UNMATCHED_meow_1', 'UNMATCHED_meow_2', 'UNMATCHED_b_0', 'UNMATCHED_solo_0', 'UNMATCHED_cfk_0', 'UNMATCHED_yotti_0', 'UNMATCHED_yotti_1', 'UNMATCHED_yotti_2']

verts, faces_l, uvs, uv_loop = [], [], [], []
for f in faces:
    b = len(verts)
    for v, u in zip(f['vs'], f['uv']):
        verts.append((v[0] / 100.0, -v[2] / 100.0, v[1] / 100.0))
        uvs.append(u)
    faces_l.append(list(range(b, b + len(f['vs']))))
    uv_loop += list(range(b, b + len(f['vs'])))
me = bpy.data.meshes.new('room')
me.from_pydata(verts, [], faces_l)
me.update()
uvl = me.uv_layers.new(name='UVMap')
for li, vi in enumerate(uvl.data):
    uvl.data[li].uv = uvs[me.loops[li].vertex_index]
mats = []
for i, name in enumerate(TEX):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    tex = nt.nodes.new('ShaderNodeTexImage')
    img = bpy.data.images.load('D:/Unit/gameNTO/Tools/gltf_fix/tex/' + SRC[i])
    img.name = name
    tex.image = img
    bsdf = nt.nodes.get('Principled BSDF')
    nt.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
    mats.append(m)
    me.materials.append(m)
for p, f in zip(me.polygons, faces):
    p.material_index = f['mat']
ob = bpy.data.objects.new('room', me)
bpy.context.collection.objects.link(ob)

cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
bpy.context.collection.objects.link(cam)
cam.data.clip_end = 10000
cam.location = (-6.5, 1.5, 2.6)
tgt = mathutils.Vector((1.5, 9.5, 2.2))
d = (tgt - cam.location).normalized()
cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
scn = bpy.context.scene
scn.camera = cam
scn.render.engine = 'CYCLES'
scn.cycles.device = 'CPU'
scn.cycles.samples = 24
scn.render.resolution_x = 960
scn.render.resolution_y = 600
w = bpy.data.worlds.new('w')
scn.world = w
w.use_nodes = True
bg = w.node_tree.nodes.get('Background')
bg.inputs[0].default_value = (0.9, 0.9, 0.9, 1)
bg.inputs[1].default_value = 1.0
sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
bpy.context.collection.objects.link(sun)
sun.data.energy = 3
sun.rotation_euler = mathutils.Euler((mathutils.Vector((0.5, -0.3, -0.8)).to_track_quat('-Z', 'Y'))).to_euler() if False else mathutils.Euler((0.8, 0.2, 0.5))
scn.render.filepath = 'D:/Unit/gameNTO/Tools/gltf_fix/textured_view.png'
bpy.ops.render.render(write_still=True)
print('rendered textured')
