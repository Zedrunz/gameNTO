import bpy, json, math, mathutils
parts = json.load(open('parts.json'))
bpy.ops.wm.read_factory_settings(use_empty=True)
mats = {}
for name, col in [('Locker',(0.8,0.8,0.85)), ('LockerDoor',(1.0,0.5,0.2))]:
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree
    for n in list(nt.nodes):
        if n.type != 'OUTPUT_MATERIAL': nt.nodes.remove(n)
    em = nt.nodes.new('ShaderNodeEmission'); em.inputs['Color'].default_value = (*col,1)
    nt.links.new(em.outputs['Emission'], nt.nodes['Material Output'].inputs['Surface'])
    mats[name] = m
def add(name, faces):
    verts = []
    fl = []
    for f in faces:
        b = len(verts)
        for v in f['vs']:
            verts.append((v[0]/100.0, -v[2]/100.0, v[1]/100.0))
        fl.append(list(range(b, b+len(f['vs']))))
    me = bpy.data.meshes.new(name)
    me.from_pydata(verts, [], fl); me.update()
    me.materials.append(mats[name])
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    return ob
lock = add('Locker', parts['Locker'])
door = add('LockerDoor', parts['LockerDoor'])
# hinge at door min x, swing -100 deg around Y (blender z-up: hinge axis = Z)
xs = [v.co.x for v in door.data.vertices]
zs = [v.co.z for v in door.data.vertices]
ys = [v.co.y for v in door.data.vertices]
hinge = mathutils.Vector((min(xs), sum(ys)/len(ys), sum(zs)/len(zs)))
angle = math.radians(-100)
for v in door.data.vertices:
    p = v.co - hinge
    # rotate about blender Z axis (vertical)
    x = p.x*math.cos(angle) - p.y*math.sin(angle)
    y = p.x*math.sin(angle) + p.y*math.cos(angle)
    v.co = mathutils.Vector((hinge.x + x, hinge.y + y, v.co.z))
door.data.update()
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
bpy.context.collection.objects.link(cam)
cam.data.lens = 35
cam.location = (-1.5, 7.2, 2.3)
tgt = mathutils.Vector((-1.5, 9.48, 2.35))
d = (tgt - cam.location).normalized()
cam.rotation_euler = d.to_track_quat('-Z','Y').to_euler()
w = bpy.data.worlds.new('w'); scn = bpy.context.scene; scn.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[1].default_value = 1.5
scn.camera = cam
scn.render.engine = 'CYCLES'; scn.cycles.device = 'CPU'; scn.cycles.samples = 8
scn.render.resolution_x = 640; scn.render.resolution_y = 480
scn.render.filepath = 'D:/Unit/gameNTO/Tools/gltf_fix/door_open.png'
bpy.ops.render.render(write_still=True)
print('rendered door')
