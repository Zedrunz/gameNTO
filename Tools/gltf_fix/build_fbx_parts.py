import json, re

BASE = 'D:/Unit/gameNTO'
parts = json.load(open(BASE + '/Tools/gltf_fix/parts.json'))
orig = open(BASE + '/Tools/gltf_fix/kolodeckakoyta_original.fbx', encoding='utf-8').read()

MATNAMES = ['room_atlas', 'room_panel', 'room_trim', 'prop_shelf', 'prop_sofa', 'prop_pillar', 'prop_ya', 'prop_yb', 'prop_yc']

def norm_of(vs):
    e1 = [vs[1][k] - vs[0][k] for k in range(3)]
    e2 = [vs[2][k] - vs[0][k] for k in range(3)]
    cr = [e1[1]*e2[2]-e1[2]*e2[1], e1[2]*e2[0]-e1[0]*e2[2], e1[0]*e2[1]-e1[1]*e2[0]]
    l = max(sum(abs(x) for x in cr), 1e-9)
    return [cr[0]/l, cr[1]/l, cr[2]/l]

def fmt_arr(vals, per=18):
    return ',\n\t\t\t'.join(','.join('%g' % v for v in vals[i:i+per]) for i in range(0, len(vals), per))

def block_text(text, start_pat):
    out = []
    on = False
    for l in text.splitlines():
        if not on and re.match(start_pat, l):
            on = True
        if on:
            out.append(l)
            if l == '\t}':
                break
    return '\n'.join(out)

root_block = block_text(orig, r'\tModel: 70982201,')
header = orig[:orig.index('Definitions:')]
takes = orig[orig.index('Takes:'):]

model_names = sorted(parts.keys())
geo_texts = []
model_texts = []
conns = ['Connections:  {']
conns.append('\t;Model::group, Model::RootNode')
conns.append('\tC: "OO",70982201,0')

for pi, pname in enumerate(model_names):
    faces = parts[pname]
    mats = sorted(set(f['mat'] for f in faces))
    matmap = {m: i for i, m in enumerate(mats)}
    verts, normals, uvs, pvi, mids = [], [], [], [], []
    for f in faces:
        base = len(verts) // 3
        n = norm_of(f['vs'])
        for v, u in zip(f['vs'], f['uv']):
            verts += [float(x) for x in v]
            normals += n
            uvs += [float(u[0]), float(u[1])]
        nv = len(f['vs'])
        pvi += [base + k for k in range(nv - 1)] + [-(base + nv)]
        mids.append(matmap[f['mat']])
    gid = 990001 + pi
    geo = ['\tGeometry: %d, "Geometry::%s", "Mesh" {' % (gid, pname),
           '\t\tVertices: *%d {' % len(verts), '\t\t\ta: ' + fmt_arr(verts), '\t\t}',
           '\t\tPolygonVertexIndex: *%d {' % len(pvi), '\t\t\ta: ' + fmt_arr(pvi), '\t\t}',
           '\t\tGeometryVersion: 124',
           '\t\tLayerElementNormal: 0 {', '\t\t\tVersion: 101', '\t\t\tName: ""',
           '\t\t\tMappingInformationType: "ByPolygonVertex"', '\t\t\tReferenceInformationType: "Direct"',
           '\t\t\tNormals: *%d {' % len(normals), '\t\t\t\ta: ' + fmt_arr(normals), '\t\t\t}', '\t\t}',
           '\t\tLayerElementUV: 0 {', '\t\t\tVersion: 101', '\t\t\tName: "map1"',
           '\t\t\tMappingInformationType: "ByPolygonVertex"', '\t\t\tReferenceInformationType: "Direct"',
           '\t\t\tUV: *%d {' % len(uvs), '\t\t\t\ta: ' + fmt_arr(uvs), '\t\t\t}', '\t\t}',
           '\t\tLayerElementMaterial: 0 {', '\t\t\tVersion: 101', '\t\t\tName: ""',
           '\t\t\tMappingInformationType: "ByPolygon"', '\t\t\tReferenceInformationType: "IndexToDirect"',
           '\t\t\tMaterials: *%d {' % len(mids), '\t\t\t\ta: ' + fmt_arr(mids), '\t\t\t}', '\t\t}',
           '\t\tLayer: 0 {', '\t\t\tVersion: 100',
           '\t\t\tLayerElement:  {', '\t\t\t\tType: "LayerElementNormal"', '\t\t\t\tTypedIndex: 0', '\t\t\t}',
           '\t\t\tLayerElement:  {', '\t\t\t\tType: "LayerElementUV"', '\t\t\t\tTypedIndex: 0', '\t\t\t}',
           '\t\t\tLayerElement:  {', '\t\t\t\tType: "LayerElementMaterial"', '\t\t\t\tTypedIndex: 0', '\t\t\t}',
           '\t\t}', '\t}']
    geo_texts.append('\n'.join(geo))
    mid_id = 993001 + pi
    model_texts.append('\n'.join([
        '\tModel: %d, "Model::%s", "Mesh" {' % (mid_id, pname),
        '\t\tVersion: 232',
        '\t\tProperties70:  {',
        '\t\t\tP: "Lcl Translation", "Lcl Translation", "", "A",0,0,0',
        '\t\t\tP: "Lcl Rotation", "Lcl Rotation", "", "A",0,0,0',
        '\t\t\tP: "Lcl Scaling", "Lcl Scaling", "", "A",1,1,1',
        '\t\t}',
        '\t\tShading: Y',
        '\t\tCulling: "CullingOff"',
        '\t}']))
    conns.append('\t;Model::%s, Model::group' % pname)
    conns.append('\tC: "OO",%d,70982201' % mid_id)
    conns.append('\t;Geometry::%s, Model::%s' % (pname, pname))
    conns.append('\tC: "OO",%d,%d' % (gid, mid_id))
    for m in mats:
        conns.append('\t;Material::%s -> %s' % (MATNAMES[m], pname))
        conns.append('\tC: "OO",%d,%d' % (79900001 + m, mid_id))

# materials + textures + videos (same as before)
mats_block = []
import base64
TEXDIR = BASE + '/Tools/gltf_fix/tex/'
EMB = ['UNMATCHED_meow_0','UNMATCHED_meow_1','UNMATCHED_meow_2','UNMATCHED_b_0','UNMATCHED_solo_0','UNMATCHED_cfk_0','UNMATCHED_yotti_0','UNMATCHED_yotti_1','UNMATCHED_yotti_2']
for i, name in enumerate(MATNAMES):
    mid = 79900001 + i
    mats_block.append('\n'.join([
        '\tMaterial: %d, "Material::%s", "" {' % (mid, name), '\t\tVersion: 102', '\t\tShadingModel: "phong"', '\t\tMultiLayer: 0',
        '\t\tProperties70:  {', '\t\t\tP: "Emissive", "Vector3D", "Vector", "",0.8,0.8,0.8',
        '\t\t\tP: "Ambient", "Vector3D", "Vector", "",0.2,0.2,0.2', '\t\t\tP: "Diffuse", "Vector3D", "Vector", "",0.8,0.8,0.8',
        '\t\t\tP: "Opacity", "double", "Number", "",1', '\t\t}', '\t}']))
    tid = 74000001 + i
    vid = 75800001 + i
    png = open(TEXDIR + EMB[i], 'rb').read()
    mats_block.append('\n'.join([
        '\tTexture: %d, "Texture::%s", "" {' % (tid, name), '\t\tType: "TextureVideoClip"', '\t\tVersion: 202',
        '\t\tTextureName: "Texture::%s"' % name, '\t\tMedia: "Video::%s"' % name, '\t\tFileName: "%s.png"' % name,
        '\t\tRelativeFilename: "%s.png"' % name, '\t\tModelUVTranslation: 0,0', '\t\tModelUVScaling: 1,1',
        '\t\tTexture_Alpha_Source: "None"', '\t\tCropping: 0,0,0,0', '\t}']))
    mats_block.append('\n'.join([
        '\tVideo: %d, "Video::%s", "Clip" {' % (vid, name), '\t\tType: "Clip"', '\t\tProperties70:  {',
        '\t\t\tP: "Path", "KString", "XRefUrl", "", "%s"' % name, '\t\t}', '\t\tUseMipMap: 0',
        '\t\tFilename: "%s.png"' % name, '\t\tRelativeFilename: "%s.png"' % name,
        '\t\tContent: "%s"' % base64.b64encode(png).decode(), '\t}']))
    conns.append('\t;Texture::%s, Material::%s' % (name, name))
    conns.append('\tC: "OP",%d,%d, "DiffuseColor"' % (tid, mid))
    conns.append('\t;Video::%s, Texture::%s' % (name, name))
    conns.append('\tC: "OO",%d,%d' % (vid, tid))
conns.append('}')

nparts = len(model_names)
defs = ('Definitions:  {\n\tVersion: 100\n\tCount: %d\n\tObjectType: "GlobalSettings" {\n\t\tCount: 1\n\t}\n'
        '\tObjectType: "Model" {\n\t\tCount: %d\n\t}\n\tObjectType: "Geometry" {\n\t\tCount: %d\n\t}\n'
        '\tObjectType: "Material" {\n\t\tCount: 9\n\t}\n\tObjectType: "Texture" {\n\t\tCount: 9\n\t}\n'
        '\tObjectType: "Video" {\n\t\tCount: 9\n\t}\n}\n') % (nparts * 2 + 19, nparts + 1, nparts)

out = header + defs + 'Objects:  {\n'
out += '\n'.join(geo_texts) + '\n'
out += '\n'.join(model_texts) + '\n'
out += root_block + '\n'
out += '\n'.join(mats_block) + '\n}\n'
out += '\n'.join(conns) + '\n' + takes
open(BASE + '/Tools/gltf_fix/room_parts.fbx', 'w', encoding='utf-8').write(out)
print('wrote room_parts.fbx, models:', nparts)
