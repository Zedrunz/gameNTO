import bpy, sys, os

files = sys.argv[sys.argv.index('--') + 1:]
for path in files:
    name = os.path.basename(path)
    out = os.path.splitext(path)[0] + '.fbx'
    if os.path.exists(out):
        print('SKIP existing:', out)
        continue
    try:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=path)
        meshes = [o for o in bpy.data.objects if o.type == 'MESH']
        tv = sum(len(o.data.vertices) for o in meshes)
        mats = set()
        for o in meshes:
            for m in o.data.materials:
                if m:
                    mats.add(m.name)
        bpy.ops.export_scene.fbx(
            filepath=out,
            use_selection=False,
            apply_unit_scale=True,
            apply_scale_options='FBX_SCALE_NONE',
            axis_forward='-Z',
            axis_up='Y',
            path_mode='AUTO',
            embed_textures=True,
            add_leaf_bones=False,
            bake_anim=False,
            mesh_smooth_type='FACE',
            use_mesh_modifiers=True,
        )
        size = os.path.getsize(out) if os.path.exists(out) else 0
        print('OK %-24s meshes=%d verts=%d mats=%d -> %s (%d KB)' % (name, len(meshes), tv, len(mats), os.path.basename(out), size // 1024))
    except Exception as e:
        print('FAIL', name, ':', e)
print('done')
