import json, base64, os, sys
from PIL import Image
import io

files = sys.argv[1:]
for path in files:
    base = os.path.splitext(path)[0]
    d = json.load(open(path, encoding='utf-8'))
    for i, im in enumerate(d.get('images', [])):
        uri = im.get('uri', '')
        data = None
        if uri.startswith('data:'):
            data = base64.b64decode(uri.split(',', 1)[1])
        elif uri:
            p2 = os.path.join(os.path.dirname(path), uri)
            if os.path.exists(p2):
                data = open(p2, 'rb').read()
        if data is None:
            continue
        out = '%s_tex%d.png' % (base, i + 1)
        img = Image.open(io.BytesIO(data))
        img.save(out)
        print('TEX', os.path.basename(out), img.size, img.mode)
print('done')
