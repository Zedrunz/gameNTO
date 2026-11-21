import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath='D:/Unit/gameNTO/Assets/obj/Лампа.fbx')
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
print('meshes:', [(o.name, [m.name for m in o.data.materials]) for o in meshes])
lamp = meshes[0]
bpy.context.view_layer.objects.active = lamp
lamp.select_set(True)
glow_idx = [i for i, m in enumerate(lamp.data.materials) if m and 'Glow' in m.name]
print('glow material idx:', glow_idx)
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='DESELECT')
bpy.ops.object.mode_set(mode='OBJECT')
for p in lamp.data.polygons:
    if p.material_index in glow_idx:
        p.select = True
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.separate(type='SELECTED')
bpy.ops.object.mode_set(mode='OBJECT')
meshes = [o for o in bpy.data.objects if o.type == 'MESH']
print('after split:', [(o.name, len(o.data.polygons), [m.name for m in o.data.materials]) for o in meshes])
meshes.sort(key=lambda o: len(o.data.polygons))
glass = meshes[0]
body = meshes[1]
glass.name = 'LampGlass'
body.name = 'LampBody'
for ob in (glass, body):
    me = ob.data
    used = sorted(set(p.material_index for p in me.polygons))
    old = list(me.materials)
    remap = {oi: ni for ni, oi in enumerate(used)}
    for p in me.polygons:
        p.material_index = remap[p.material_index]
    me.materials.clear()
    for i in used:
        me.materials.append(old[i])
    print(ob.name, 'materials:', [m.name for m in me.materials], 'polys:', len(me.polygons))
bpy.ops.object.select_all(action='DESELECT')
glass.select_set(True)
body.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.export_scene.fbx(
    filepath='D:/Unit/gameNTO/Tools/gltf_fix/Лампа_split.fbx',
    use_selection=True,
    object_types={'MESH'},
    axis_forward='-Z',
    axis_up='Y',
    apply_unit_scale=True,
    bake_space_transform=False,
    mesh_smooth_type='FACE',
    add_leaf_bones=False,
)
print('exported split lamp')
