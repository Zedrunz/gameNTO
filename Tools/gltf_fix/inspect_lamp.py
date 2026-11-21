import bpy
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath='D:/Unit/gameNTO/Assets/obj/Лампа.fbx')
for ob in bpy.data.objects:
    if ob.type == 'MESH':
        mats = [m.name if m else None for m in ob.data.materials]
        print('OBJ', ob.name, 'v', len(ob.data.vertices), 'mats', mats, 'dims', tuple(round(d,2) for d in ob.dimensions))
for m in bpy.data.materials:
    em = None
    try:
        bsdf = m.node_tree.nodes.get('Principled BSDF') if m.node_tree else None
        if bsdf:
            em = tuple(round(x,2) for x in bsdf.inputs['Emission Color'].default_value[:3]), round(bsdf.inputs['Emission Strength'].default_value,2)
    except Exception as e:
        pass
    print('MAT', m.name, 'emission', em)
