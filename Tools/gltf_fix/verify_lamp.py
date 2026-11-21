import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath='D:/Unit/gameNTO/Tools/gltf_fix/Лампа_split.fbx')
for o in bpy.data.objects:
    if o.type == 'MESH':
        print('OBJ', o.name, 'polys', len(o.data.polygons), 'mats', [m.name for m in o.data.materials], 'dims', tuple(round(d,2) for d in o.dimensions), 'loc', tuple(round(x,2) for x in o.location))
