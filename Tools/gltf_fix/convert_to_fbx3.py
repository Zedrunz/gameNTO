import bpy, sys, os

files = sys.argv[sys.argv.index('--') + 1:]
for path in files:
    path = os.path.abspath(path)
    base = os.path.splitext(path)[0]
    bname = os.path.basename(base)
    out = base + '.fbx'
    try:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.gltf(filepath=path)
        imgs = [im for im in bpy.data.images if im.name not in ('Render Result', 'Viewer Node')]
        for i, im in enumerate(imgs):
            texname = '%s_tex%d' % (bname, i + 1)
            tp = os.path.join(os.path.dirname(path), texname + '.png')
            im.name = texname
            if os.path.exists(tp):
                im.filepath = tp
        meshes = [o for o in bpy.data.objects if o.type == 'MESH']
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
        data = open(out, 'rb').read()
        ref = sum(data.count(('%s_tex%d.png' % (bname.encode(), i + 1)).encode()) for i in range(len(imgs)))
        print('OK %-22s meshes=%d imgs=%d refs=%d embed=%d %dKB' % (
            os.path.basename(path), len(meshes), len(imgs), ref, data.count(b'\x89PNG'), len(data)//1024))
    except Exception as e:
        print('FAIL', os.path.basename(path), ':', e)
print('done')
