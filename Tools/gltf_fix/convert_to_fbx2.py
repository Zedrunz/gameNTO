import bpy, sys, os

files = sys.argv[sys.argv.index('--') + 1:]
for path in files:
    name = os.path.basename(path)
    base = os.path.splitext(path)[0]
    out = base + '.fbx'
    try:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=path)
        folder = os.path.dirname(path)
        # save packed images next to the model with unique names
        idx = 0
        for im in list(bpy.data.images):
            if im.name in ('Render Result', 'Viewer Node'):
                continue
            idx += 1
            fname = os.path.basename(base) + '_tex%d.png' % idx
            fpath = os.path.join(folder, fname)
            try:
                im.filepath_raw = fpath
                im.file_format = 'PNG'
                im.save()
                im.filepath = fpath
            except Exception as e:
                print('  tex fail', im.name, e)
        meshes = [o for o in bpy.data.objects if o.type == 'MESH']
        tv = sum(len(o.data.vertices) for o in meshes)
        bpy.ops.export_scene.fbx(
            filepath=out,
            use_selection=False,
            apply_unit_scale=True,
            apply_scale_options='FBX_SCALE_NONE',
            axis_forward='-Z',
            axis_up='Y',
            path_mode='COPY',
            embed_textures=True,
            add_leaf_bones=False,
            bake_anim=False,
            mesh_smooth_type='FACE',
            use_mesh_modifiers=True,
        )
        data = open(out, 'rb').read()
        size = len(data) // 1024
        print('OK %-22s meshes=%d verts=%d imgs=%d embedPNG=%d -> %d KB' % (
            name, len(meshes), tv, idx, data.count(b'\x89PNG'), size))
    except Exception as e:
        print('FAIL', name, ':', e)
print('done')
