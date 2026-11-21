import json
from collections import defaultdict, Counter
from PIL import Image

SCALE = 100.0
CENTER = (-350.0, 300.0, -350.0)
NUDGE = 0.05

TEXNAMES = ['UNMATCHED_meow_0', 'UNMATCHED_meow_1', 'UNMATCHED_meow_2', 'UNMATCHED_b_0', 'UNMATCHED_solo_0', 'UNMATCHED_cfk_0', 'UNMATCHED_yotti_0', 'UNMATCHED_yotti_1', 'UNMATCHED_yotti_2']
IMGS = [Image.open('D:/Unit/gameNTO/Tools/gltf_fix/tex/' + n).convert('RGB') for n in TEXNAMES]

def uv_brightness(uv, mat):
    img = IMGS[mat]
    W, H = img.size
    us = [u[0] for u in uv]; vs = [u[1] for u in uv]
    u0, u1 = min(us), max(us); v0, v1 = min(vs), max(vs)
    tot = 0.0; n = 0
    for i in range(5):
        for j in range(5):
            uu = u0 + (u1 - u0) * (i + 0.5) / 5
            vv = v0 + (v1 - v0) * (j + 0.5) / 5
            px = img.getpixel((min(W - 1, max(0, int(uu * W))), min(H - 1, max(0, int((1.0 - vv) * H)))))
            tot += px[0] + px[1] + px[2]; n += 1
    return tot / n

placed = json.load(open('D:/Unit/gameNTO/Tools/gltf_fix/placed.json'))
objs = {o['obj']: o for o in placed}

OBJ_MAT = {'Mesh_0.002': 0, 'Mesh_1.001': 1, 'Mesh_2.001': 2, 'Mesh_0.001': 4, 'Mesh_0.005': 5,
           'Mesh_0.003': 6, 'Mesh_1.002': 7, 'Mesh_2.002': 8}
for i in range(21):
    OBJ_MAT['mesh' if i == 0 else 'mesh.%03d' % i] = 3

def b2f(v):
    return (round(v[0] * SCALE, 4), round(v[2] * SCALE, 4), round(-v[1] * SCALE, 4))

groups = defaultdict(list)
order = []
for oname, mi in OBJ_MAT.items():
    o = objs[oname]
    for p in o['polys']:
        vi = p['v']
        if len(vi) not in (3, 4):
            continue
        vs = [b2f(o['verts'][i]) for i in vi]
        uv = p['uv'] if p['uv'] else [(0.0, 0.0)] * len(vi)
        key = (mi, tuple(sorted(vs)))
        if key not in groups:
            order.append(key)
        groups[key].append((vs, uv))

faces_out = []
planes = 0
dups = 0
for key in order:
    mi, cs = key
    lst = groups[key]
    def cross_sign(vs):
        e1 = [vs[1][k] - vs[0][k] for k in range(3)]
        e2 = [vs[2][k] - vs[0][k] for k in range(3)]
        cr = [e1[1] * e2[2] - e1[2] * e2[1], e1[2] * e2[0] - e1[0] * e2[2], e1[0] * e2[1] - e1[1] * e2[0]]
        ax = max(range(3), key=lambda i: abs(cr[i]))
        return ax, cr[ax]
    if len(lst) >= 2:
        s0 = cross_sign(lst[0][0])
        opposite = any(cross_sign(vs)[1] * s0[1] < 0 for vs, _ in lst[1:])
        bright = [uv_brightness(uv, mi) for _, uv in lst]
        best_i = max(range(len(lst)), key=lambda i: bright[i])
        if opposite:
            # zero-thickness plane box: keep the textured copy facing the room, nudge outward
            ax, sgn = s0
            cx = sum(v[0] for v in lst[best_i][0]) / 3
            cy = sum(v[1] for v in lst[best_i][0]) / 3
            cz = sum(v[2] for v in lst[best_i][0]) / 3
            c = [cx, cy, cz]
            in_sign = 1 if CENTER[ax] > c[ax] else -1
            cand = [t for t in lst if cross_sign(t[0])[1] * in_sign > 0]
            keep = cand[0] if cand else lst[best_i]
            vs, uv = keep
            ax2 = cross_sign(vs)[0]
            if cross_sign(vs)[1] * in_sign < 0:
                vs = list(vs)[::-1]
                uv = list(uv)[::-1]
            off = -in_sign * NUDGE
            vs2 = [[v[k] + (off if k == ax2 else 0) for k in range(3)] for v in vs]
            faces_out.append({'vs': vs2, 'uv': uv, 'mat': mi})
            planes += 1
            dups += len(lst) - 1
            continue
        vs, uv = lst[best_i]
        dups += len(lst) - 1
        faces_out.append({'vs': list(vs), 'uv': uv, 'mat': mi})
        continue
    vs, uv = lst[0]
    dups += len(lst) - 1
    faces_out.append({'vs': list(vs), 'uv': uv, 'mat': mi})

print('faces:', len(faces_out), 'planes nudged:', planes, 'dups dropped:', dups)
print('mat hist:', dict(Counter(f['mat'] for f in faces_out)))
json.dump(faces_out, open('D:/Unit/gameNTO/Tools/gltf_fix/final_faces.json', 'w'))
print('saved')
