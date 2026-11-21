import bpy, os
bpy.ops.wm.read_factory_settings(use_empty=True)
gltf = 'C:/Users/Artem/Downloads/Telegram Desktop/b.gltf'
bpy.ops.import_scene.gltf(filepath=gltf)
for im in bpy.data.images:
    print('IMG name=%r filepath=%r packed=%s size=%s source=%s' % (im.name, im.filepath, bool(im.packed_file), tuple(im.size), im.source))
for m in bpy.data.materials:
    print('MAT', m.name, 'nodes:', [n.type for n in m.node_tree.nodes] if m.node_tree else None)
    if m.node_tree:
        for n in m.node_tree.nodes:
            if n.type == 'TEX_IMAGE':
                print('   texnode image=', n.image.name if n.image else None)
# try saving images
for i, im in enumerate([x for x in bpy.data.images if x.name != 'Render Result']):
    for target in ['C:/Users/Artem/Downloads/Telegram Desktop/__test_save.png', 'D:/Unit/gameNTO/Temp/__test_save.png']:
        try:
            im.filepath_raw = target
            im.file_format = 'PNG'
            im.save()
            print('SAVED', im.name, '->', target, os.path.getsize(target))
        except Exception as e:
            print('SAVEFAIL', im.name, '->', target, ':', e)
