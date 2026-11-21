import bpy, json, mathutils
faces = json.load(open('D:/Unit/gameNTO/Tools/gltf_fix/final_faces.json'))
bpy.ops.wm.read_factory_settings(use_empty=True)
COLORS = [(0.9,0.9,0.9),(0.2,0.5,0.9),(0.9,0.6,0.2),(0.3,0.8,0.3),(0.8,0.3,0.6),(0.6,0.4,0.9),(0.2,0.8,0.8),(0.9,0.9,0.3),(0.5,0.3,0.2)]
verts, faces_l = [], []
for f in faces:
    b = len(verts)
    for v in f['vs']:
        verts.append((v[0]/100.0, -v[2]/100.0, v[1]/100.0))
    faces_l.append((list(range(b, b+len(f['vs']))), f['mat']))
me = bpy.data.meshes.new('room')
me.from_pydata(verts, [], [c[0] for c in faces_l])
me.update()
for c in COLORS:
    m = bpy.data.materials.new('m%d' % len(me.materials))
    m.diffuse_color = (*c, 1)
    me.materials.append(m)
for p, (_, mi) in zip(me.polygons, faces_l):
    p.material_index = mi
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
scn.render.engine = 'BLENDER_WORKBENCH'
scn.display.shading.light = 'STUDIO'
scn.display.shading.color_type = 'MATERIAL'
scn.render.resolution_x = 960
scn.render.resolution_y = 600
scn.render.filepath = 'D:/Unit/gameNTO/Tools/gltf_fix/final_view.png'
bpy.ops.render.render(write_still=True)
print('rendered')
