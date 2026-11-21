import json
from collections import defaultdict
from PIL import Image

SCALE = 100.0
CENTER = (-350.0, 300.0, -350.0)
NUDGE = 0.05
placed = json.load(open('D:/Unit/gameNTO/Tools/gltf_fix/placed.json'))
objs = {o['obj']: o for o in placed}

OBJ_MAT = {'Mesh_0.002': 0, 'Mesh_1.001': 1, 'Mesh_2.001': 2, 'Mesh_0.001': 4, 'Mesh_0.005': 5,
           'Mesh_0.003': 6, 'Mesh_1.002': 7, 'Mesh_2.002': 8}
for i in range(21):
    OBJ_MAT['mesh' if i == 0 else 'mesh.%03d' % i] = 3

def b2f(v):
    return (round(v[0] * SCALE, 4), round(v[2] * SCALE, 4), round(-v[1] * SCALE, 4))

def face_normal(vs):
    e1 = [vs[1][k] - vs[0][k] for k in range(3)]
    e2 = [vs[2][k] - vs[0][k] for k in range(3)]
    cr = [e1[1]*e2[2]-e1[2]*e2[1], e1[2]*e2[0]-e1[0]*e2[2], e1[0]*e2[1]-e1[1]*e2[0]]
    ax = max(range(3), key=lambda i: abs(cr[i]))
    return ax, cr[ax]

def quadify(oname):
    o = objs[oname]
    tris = []
    for p in o['polys']:
        tv = [b2f(o['verts'][i]) for i in p['v']]
        tu = [tuple(round(x, 5) for x in p['uv'][k]) if p['uv'] else (0.0, 0.0) for k in range(len(p['v']))]
        tris.append((tv, tu))
    used = [False] * len(tris)
    em = {}
    for i, (tv, tu) in enumerate(tris):
        for e in range(3):
            em.setdefault(frozenset([tv[e], tv[(e+1) % 3]]), []).append(i)
    faces = {}
    for key, lst in em.items():
        pool = [i for i in lst if not used[i]]
        while len(pool) >= 2:
            i = pool.pop(0)
            t1, u1 = tris[i]
            if len(set(t1)) != 3:
                continue
            s1 = set(t1)
            found = None
            for k in range(len(pool)):
                t2, u2 = tris[pool[k]]
                if len(set(t2)) != 3 or len(s1 & set(t2)) != 2:
                    continue
                shared = s1 & set(t2)
                p1 = next(v for v in t1 if v not in shared)
                p2 = next(v for v in t2 if v not in shared)
                a, b = sorted(shared)
                if any(len(set(v[ax] for v in (p1, a, p2, b))) == 1 for ax in range(3)):
                    ua1 = u1[t1.index(a)]; ub1 = u1[t1.index(b)]
                    ua2 = u2[t2.index(a)]; ub2 = u2[t2.index(b)]
                    if (abs(ua1[0]-ua2[0]) < 1e-4 and abs(ua1[1]-ua2[1]) < 1e-4 and
                        abs(ub1[0]-ub2[0]) < 1e-4 and abs(ub1[1]-ub2[1]) < 1e-4):
                        found = (k, p1, a, p2, b)
                        break
            if not found:
                continue
            k, p1, a, p2, b = found
            j = pool.pop(k)
            used[i] = used[j] = True
            uvmap = dict(zip(t1, u1)); uvmap.update(dict(zip(t2, u2)))
            corners = [p1, a, p2, b]
            faces[min(i, j)] = {'vs': [list(v) for v in corners], 'uv': [uvmap[v] for v in corners], 'mat': OBJ_MAT[oname]}
    for ti, (tv, tu) in enumerate(tris):
        if not used[ti]:
            faces[ti] = {'vs': [list(v) for v in tv], 'uv': list(tu), 'mat': OBJ_MAT[oname]}
    return [faces[k] for k in sorted(faces)]

def quad_info(f):
    vs = f['vs']
    if len(vs) != 4:
        return None
    mn = [min(v[k] for v in vs) for k in range(3)]
    mx = [max(v[k] for v in vs) for k in range(3)]
    dims = [mx[k] - mn[k] for k in range(3)]
    nz = [k for k in range(3) if dims[k] < 1e-3]
    if len(nz) != 1:
        return None
    n = nz[0]
    a, b = [k for k in range(3) if k != n]
    if dims[a] < 1e-3 or dims[b] < 1e-3:
        return None
    return {'n': n, 'coord': round(mn[n], 3), 'a': a, 'b': b,
            'ra': (round(mn[a], 3), round(mx[a], 3)), 'rb': (round(mn[b], 3), round(mx[b], 3))}

def boxes_of(flist):
    boxes = []
    left = []
    cur = None
    for f in flist:
        info = quad_info(f)
        if info is None:
            left.append(f); cur = None; continue
        n, a, b = info['n'], info['a'], info['b']
        if cur is not None:
            ok = True
            for k, r in ((a, info['ra']), (b, info['rb'])):
                if cur['ranges'][k] is not None and (abs(cur['ranges'][k][0]-r[0]) > 0.01 or abs(cur['ranges'][k][1]-r[1]) > 0.01):
                    ok = False
            if ok and info['coord'] not in cur['coords'][n] and len(cur['coords'][n]) >= 2:
                ok = False
            if ok:
                for k, r in ((a, info['ra']), (b, info['rb'])):
                    if cur['ranges'][k] is None:
                        cur['ranges'][k] = r
                cur['coords'][n].add(info['coord'])
                cs = sorted(cur['coords'][n])
                cur['ranges'][n] = (cs[0], cs[-1])
                cur['faces'].append(f)
                continue
        cur = {'ranges': [None, None, None], 'coords': [set(), set(), set()], 'faces': [f]}
        for k, r in ((a, info['ra']), (b, info['rb'])):
            cur['ranges'][k] = r
        cur['coords'][n].add(info['coord'])
        cur['ranges'][n] = (info['coord'], info['coord'])
        boxes.append(cur)
    return boxes, left

def dedupe_nudge(flist, center):
    groups = defaultdict(list)
    order = []
    for f in flist:
        key = (f['mat'], tuple(sorted(tuple(v) for v in f['vs'])))
        if key not in groups:
            order.append(key)
        groups[key].append(f)
    out = []
    for key in order:
        lst = groups[key]
        if len(lst) >= 2:
            s0 = face_normal(lst[0]['vs'])
            opp = any(face_normal(f['vs'])[1] * s0[1] < 0 for f in lst[1:])
            keep = dict(lst[-1])
            if opp:
                ax = face_normal(keep['vs'])[0]
                c = [sum(v[k] for v in keep['vs'])/3 for k in range(3)]
                in_sign = 1 if center[ax] > c[ax] else -1
                vs = keep['vs']; uv = keep['uv']
                if face_normal(vs)[1] * in_sign < 0:
                    vs = list(vs)[::-1]; uv = list(uv)[::-1]
                off = -in_sign * NUDGE
                keep['vs'] = [[v[k] + (off if k == ax else 0) for k in range(3)] for v in vs]
                keep['uv'] = uv
            out.append(keep)
        else:
            out.append(lst[0])
    return out

parts = defaultdict(list)

parts['Room'] += quadify('Mesh_0.002')
for i in range(21):
    n = 'mesh' if i == 0 else 'mesh.%03d' % i
    parts['Rack'] += quadify(n)
parts['Safe'] += quadify('Mesh_0.001')

cfk = quadify('Mesh_0.005')
for f in cfk:
    vs = f['vs']
    mnz = min(v[2] for v in vs); mxz = max(v[2] for v in vs)
    thz = mxz - mnz
    is_door = (mxz >= -943.5) or (thz <= 2.5 and mnz >= -946.3)
    parts['LockerDoor' if is_door else 'Locker'].append(f)

sw = quadify('Mesh_1.001')
boxes, left = boxes_of(sw)
btn = 0
for bx in boxes:
    r = bx['ranges']
    th = sorted(r[k][1] - r[k][0] for k in range(3))
    if th[0] <= 7 and th[1] <= 14 and th[2] <= 14:
        btn += 1
        parts['ButtonSwitch%d' % btn] += bx['faces']
    else:
        parts['SwitchFrame'] += bx['faces']
parts['SwitchFrame'] += left

vl = quadify('Mesh_2.001')
barfaces = []
for f in vl:
    vs = f['vs']
    cy = sum(v[1] for v in vs) / len(vs)
    cz = max(v[2] for v in vs)
    is_bar = cz >= -944.5 and ((318.0 <= cy <= 332.5) or (349.5 <= cy <= 363.5))
    if is_bar:
        barfaces.append(f)
    else:
        parts['ValveFrame'].append(f)
barfaces.sort(key=lambda f: (round(sum(v[1] for v in f['vs'])/len(f['vs'])), sum(v[0] for v in f['vs'])/len(f['vs'])))
clusters = []
for f in barfaces:
    cx = sum(v[0] for v in f['vs']) / len(f['vs'])
    cy = sum(v[1] for v in f['vs']) / len(f['vs'])
    placed_flag = False
    for c in clusters:
        if abs(c['cy'] - cy) < 8 and abs(c['x0'] - cx) < 30:
            c['faces'].append(f)
            xs = [v[0] for g in c['faces'] for v in g['vs']]
            c['x0'] = sum(xs) / len(xs)
            placed_flag = True
            break
    if not placed_flag:
        clusters.append({'cy': cy, 'x0': cx, 'faces': [f]})
print('valve bar clusters:', len(clusters), [len(c['faces']) for c in clusters])
for i, c in enumerate(clusters):
    parts['ValveBar%d' % (i + 1)] += c['faces']

# split valve panel frame into box + front door
vbox, vdoor = [], []
for f in parts['ValveFrame']:
    zmin = min(v[2] for v in f['vs'])
    if zmin >= -925.0:
        vdoor.append(f)
    else:
        vbox.append(f)
parts['ValveFrame'] = vbox
parts['ValveDoor'] = vdoor


parts['SafeControl1'] += quadify('Mesh_0.003')
parts['SafeControl2'] += quadify('Mesh_1.002')
parts['SafeControl3'] += quadify('Mesh_2.002')



parts['Room'] = dedupe_nudge(parts['Room'], CENTER)
for name in list(parts.keys()):
    if name != 'Room':
        parts[name] = dedupe_nudge(parts[name], CENTER)

atlas = Image.open('D:/Unit/gameNTO/Tools/gltf_fix/tex/UNMATCHED_meow_0').convert('RGB')
W, H = atlas.size
def black_frac(uv):
    us = [u[0] for u in uv]; vs = [u[1] for u in uv]
    u0, u1 = min(us), max(us); v0, v1 = min(vs), max(vs)
    tot = 0; n = 0
    for i in range(4):
        for j in range(4):
            uu = u0 + (u1-u0)*(i+0.5)/4; vv = v0 + (v1-v0)*(j+0.5)/4
            px = atlas.getpixel((min(W-1, max(0, int(uu*W))), min(H-1, max(0, int((1-vv)*H)))))
            tot += 1 if sum(px) < 30 else 0; n += 1
    return tot / n
ceil = [f for f in parts['Room'] if len(f['vs']) == 4 and abs(f['vs'][0][1]-600) < 3 and max(v[1] for v in f['vs'])-min(v[1] for v in f['vs']) < 1e-3]
good = [f for f in ceil if black_frac(f['uv']) < 0.1]
fixed = 0
for f in ceil:
    if black_frac(f['uv']) <= 0.5:
        continue
    mn = [min(v[k] for v in f['vs']) for k in range(3)]
    mx = [max(v[k] for v in f['vs']) for k in range(3)]
    dims = sorted([mx[k]-mn[k] for k in range(3)])
    best = None; bd = 1e9
    for g in good:
        gmn = [min(v[k] for v in g['vs']) for k in range(3)]
        gmx = [max(v[k] for v in g['vs']) for k in range(3)]
        gd = sorted([gmx[k]-gmn[k] for k in range(3)])
        d = abs(gd[1]-dims[1]) + abs(gd[2]-dims[2])
        if d < bd:
            bd = d; best = g
    if not best:
        continue
    ax = face_normal(best['vs'])[0]
    pa, pb = [k for k in range(3) if k != ax]
    gmn = [min(v[k] for v in best['vs']) for k in range(3)]
    gmx = [max(v[k] for v in best['vs']) for k in range(3)]
    gmap = {}
    for v, u in zip(best['vs'], best['uv']):
        fa = (v[pa]-gmn[pa])/(gmx[pa]-gmn[pa]) if gmx[pa] > gmn[pa] else 0
        fb = (v[pb]-gmn[pb])/(gmx[pb]-gmn[pb]) if gmx[pb] > gmn[pb] else 0
        gmap[(round(fa, 2), round(fb, 2))] = u
    newuv = []
    for v in f['vs']:
        fa = (v[pa]-mn[pa])/(mx[pa]-mn[pa]) if mx[pa] > mn[pa] else 0
        fb = (v[pb]-mn[pb])/(mx[pb]-mn[pb]) if mx[pb] > mn[pb] else 0
        bestk = min(gmap, key=lambda k: (k[0]-fa)**2 + (k[1]-fb)**2)
        newuv.append(gmap[bestk])
    f['uv'] = newuv
    fixed += 1
print('ceiling black faces fixed:', fixed)


# --- fix normals: interior faces must face the room center ---
def _norm(vs):
    e1 = [vs[1][k]-vs[0][k] for k in range(3)]
    e2 = [vs[2][k]-vs[0][k] for k in range(3)]
    cr = [e1[1]*e2[2]-e1[2]*e2[1], e1[2]*e2[0]-e1[0]*e2[2], e1[0]*e2[1]-e1[1]*e2[0]]
    return cr
flipped = 0
for f in parts['Room']:
    vs = f['vs']
    c = [sum(v[k] for v in vs)/len(vs) for k in range(3)]
    if not (-850 <= c[0] <= 150 and -5 <= c[1] <= 601 and -950 <= c[2] <= 250):
        continue
    cr = _norm(vs)
    d = [CENTER[k]-c[k] for k in range(3)]
    if sum(cr[k]*d[k] for k in range(3)) < 0:
        f['vs'] = list(vs)[::-1]
        f['uv'] = list(f['uv'])[::-1]
        flipped += 1
print('room faces flipped to face interior:', flipped)

for name in sorted(parts):
    print('%-14s faces:%d' % (name, len(parts[name])))
json.dump(parts, open('D:/Unit/gameNTO/Tools/gltf_fix/parts.json', 'w'))
print('saved')
