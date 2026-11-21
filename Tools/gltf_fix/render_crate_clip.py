import bpy, json, mathutils
parts = json.load(open('parts.json'))
faces = parts['SafeControl1']
bpy.ops.wm.read_factory_settings(use_empty=True)
m = bpy.data.materials.new('crate'); m.use_nodes = True
nt = m.node_tree
bsdf = nt.nodes['Principled BSDF']
tex = nt.nodes.new('ShaderNodeTexImage')
tex.image = bpy.data.images.load('D:/Unit/gameNTO/Tools/gltf_fix/tex/UNMATCHED_yotti_0')
nt.links.new(tex.outputs['Color'], bsdf.inputs['Base Color'])
mt = nt.nodes.new('ShaderNodeMath'); mt.operation = 'GREATER_THAN'; mt.inputs[1].default_value = 0.5
nt.links.new(tex.outputs['Alpha'], mt.inputs[0])
nt.links.new(mt.outputs['Value'], bsdf.inputs['Alpha'])
m.blend_method = 'CLIP'
verts, fl, uvs = [], [], []
for f in faces:
    b = len(verts)
    for v, u in zip(f['vs'], f['uv']):
        verts.append((v[0]/100.0, -v[2]/100.0, v[1]/100.0))
        uvs.append(u)
    fl.append(list(range(b, b+len(f['vs']))))
me = bpy.data.meshes.new('crate')
me.from_pydata(verts, [], fl); me.update()
uvl = me.uv_layers.new(name='UVMap')
for li in range(len(uvl.data)):
    uvl.data[li].uv = uvs[me.loops[li].vertex_index]
me.materials.append(m)
ob = bpy.data.objects.new('crate', me); bpy.context.collection.objects.link(ob)
xs=[v.co.x for v in me.vertices]; ys=[v.co.y for v in me.vertices]; zs=[v.co.z for v in me.vertices]
c = ((min(xs)+max(xs))/2, (min(ys)+max(ys))/2, (min(zs)+max(zs))/2)
ext = max(max(xs)-min(xs), max(ys)-min(ys), max(zs)-min(zs))
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.collection.objects.link(cam)
cam.data.lens = 45
cam.location = (c[0]+ext*1.2, c[1]-ext*1.6, c[2]+ext*1.4)
d = (mathutils.Vector(c) - cam.location).normalized()
cam.rotation_euler = d.to_track_quat('-Z','Y').to_euler()
w = bpy.data.worlds.new('w'); scn = bpy.context.scene; scn.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[1].default_value = 1.2
scn.camera = cam
scn.render.engine = 'CYCLES'; scn.cycles.device = 'CPU'; scn.cycles.samples = 16
scn.render.resolution_x = 640; scn.render.resolution_y = 480
scn.render.filepath = 'D:/Unit/gameNTO/Tools/gltf_fix/crate_clip.png'
bpy.ops.render.render(write_still=True)
print('rendered crate')
