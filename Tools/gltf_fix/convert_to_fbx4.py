import bpy, sys, os

files = sys.argv[sys.argv.index('--') + 1:]
for path in files:
    path = os.path.abspath(path)
    folder = os.path.dirname(path)
    base = os.path.splitext(os.path.basename(path))[0]
    out = os.path.splitext(path)[0] + '.fbx'
    try:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=path)
        imgs = [im for im in bpy.data.images if im.name not in ('Render Result', 'Viewer Node')]
        for i, im in enumerate(imgs):
            texname = '%s_tex%d' % (base, i + 1)
            fpath = os.path.join(folder, texname + '.png')
            im.filepath_raw = fpath
            im.file_format = 'PNG'
            try:
                im.save()
            except Exception as e:
                print('  save warn', im.name, e)
            im.name = texname
            im.filepath = fpath
        bpy.ops.export_scene.fbx(
            filepath=out, use_selection=False, apply_unit_scale=True,
            apply_scale_options='FBX_SCALE_NONE', axis_forward='-Z', axis_up='Y',
            path_mode='COPY', embed_textures=True, add_leaf_bones=False,
            bake_anim=False, mesh_smooth_type='FACE', use_mesh_modifiers=True)
        data = open(out, 'rb').read()
        refs = sum(data.count(('%s_tex%d.png' % (base, i + 1)).encode()) for i in range(len(imgs)))
        print('OK %-20s imgs=%d refs=%d embedPNG=%d %dKB' % (
            os.path.basename(path), len(imgs), refs, data.count(b'\x89PNG'), len(data)//1024))
    except Exception as e:
        print('FAIL', os.path.basename(path), ':', e)
print('done')
