import json, os, re, random

BASE = 'D:/Unit/gameNTO'
faces = json.load(open(BASE + '/Tools/gltf_fix/final_faces.json'))
orig = open(BASE + '/Tools/gltf_fix/kolodeckakoyta_original.fbx', encoding='utf-8').read()

MATNAMES = ['room_atlas', 'room_panel', 'room_trim', 'prop_shelf', 'prop_sofa', 'prop_pillar', 'prop_ya', 'prop_yb', 'prop_yc']
EMB = ['UNMATCHED_meow_0', 'UNMATCHED_meow_1', 'UNMATCHED_meow_2', 'UNMATCHED_b_0', 'UNMATCHED_solo_0', 'UNMATCHED_cfk_0', 'UNMATCHED_yotti_0', 'UNMATCHED_yotti_1', 'UNMATCHED_yotti_2']

def norm_of(vs):
    e1 = [vs[1][k] - vs[0][k] for k in range(3)]
    e2 = [vs[2][k] - vs[0][k] for k in range(3)]
    cr = [e1[1] * e2[2] - e1[2] * e2[1], e1[2] * e2[0] - e1[0] * e2[2], e1[0] * e2[1] - e1[1] * e2[0]]
    l = max(sum(abs(x) for x in cr), 1e-9)
    return [cr[0] / l, cr[1] / l, cr[2] / l]

verts, normals, uvs, pvi, mats_idx = [], [], [], [], []
for f in faces:
    base = len(verts) // 3
    n = norm_of(f['vs'])
    for v, u in zip(f['vs'], f['uv']):
        verts += [float(x) for x in v]
        normals += n
        uvs += [float(u[0]), float(u[1])]
    nv = len(f['vs'])
    pvi += [base + k for k in range(nv - 1)] + [-(base + nv)]
    mats_idx.append(f['mat'])

def fmt_arr(vals, per=18):
    return ',\n\t\t\t'.join(','.join('%g' % v for v in vals[i:i + per]) for i in range(0, len(vals), per))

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

geo = []
geo.append('\tGeometry: 990001, "Geometry::room_colored", "Mesh" {')
geo.append('\t\tVertices: *%d {' % len(verts))
geo.append('\t\t\ta: ' + fmt_arr(verts))
geo.append('\t\t}')
geo.append('\t\tPolygonVertexIndex: *%d {' % len(pvi))
geo.append('\t\t\ta: ' + fmt_arr(pvi))
geo.append('\t\t}')
geo.append('\t\tGeometryVersion: 124')
geo.append('\t\tLayerElementNormal: 0 {')
geo.append('\t\t\tVersion: 101')
geo.append('\t\t\tName: ""')
geo.append('\t\t\tMappingInformationType: "ByPolygonVertex"')
geo.append('\t\t\tReferenceInformationType: "Direct"')
geo.append('\t\t\tNormals: *%d {' % len(normals))
geo.append('\t\t\t\ta: ' + fmt_arr(normals))
geo.append('\t\t\t}')
geo.append('\t\t}')
geo.append('\t\tLayerElementUV: 0 {')
geo.append('\t\t\tVersion: 101')
geo.append('\t\t\tName: "map1"')
geo.append('\t\t\tMappingInformationType: "ByPolygonVertex"')
geo.append('\t\t\tReferenceInformationType: "Direct"')
geo.append('\t\t\tUV: *%d {' % len(uvs))
geo.append('\t\t\t\ta: ' + fmt_arr(uvs))
geo.append('\t\t\t}')
geo.append('\t\t}')
geo.append('\t\tLayerElementMaterial: 0 {')
geo.append('\t\t\tVersion: 101')
geo.append('\t\t\tName: ""')
geo.append('\t\t\tMappingInformationType: "ByPolygon"')
geo.append('\t\t\tReferenceInformationType: "IndexToDirect"')
geo.append('\t\t\tMaterials: *%d {' % len(mats_idx))
geo.append('\t\t\t\ta: ' + fmt_arr(mats_idx))
geo.append('\t\t\t}')
geo.append('\t\t}')
geo.append('\t\tLayer: 0 {')
geo.append('\t\t\tVersion: 100')
geo.append('\t\t\tLayerElement:  {')
geo.append('\t\t\t\tType: "LayerElementNormal"')
geo.append('\t\t\t\tTypedIndex: 0')
geo.append('\t\t\t}')
geo.append('\t\t\tLayerElement:  {')
geo.append('\t\t\t\tType: "LayerElementUV"')
geo.append('\t\t\t\tTypedIndex: 0')
geo.append('\t\t\t}')
geo.append('\t\t\tLayerElement:  {')
geo.append('\t\t\t\tType: "LayerElementMaterial"')
geo.append('\t\t\t\tTypedIndex: 0')
geo.append('\t\t\t}')
geo.append('\t\t}')
geo.append('\t}')

model = '\n'.join([
    '\tModel: 990002, "Model::room_colored", "Mesh" {',
    '\t\tVersion: 232',
    '\t\tProperties70:  {',
    '\t\t\tP: "Lcl Translation", "Lcl Translation", "", "A",0,0,0',
    '\t\t\tP: "Lcl Rotation", "Lcl Rotation", "", "A",0,0,0',
    '\t\t\tP: "Lcl Scaling", "Lcl Scaling", "", "A",1,1,1',
    '\t\t}',
    '\t\tShading: Y',
    '\t\tCulling: "CullingOff"',
    '\t}',
])

mats = []
import base64
TEXDIR = 'D:/Unit/gameNTO/Tools/gltf_fix/tex/'
for i, name in enumerate(MATNAMES):
    mid = 79900001 + i
    mats.append('\n'.join([
        '\tMaterial: %d, "Material::%s", "" {' % (mid, name),
        '\t\tVersion: 102',
        '\t\tShadingModel: "phong"',
        '\t\tMultiLayer: 0',
        '\t\tProperties70:  {',
        '\t\t\tP: "Emissive", "Vector3D", "Vector", "",0.8,0.8,0.8',
        '\t\t\tP: "Ambient", "Vector3D", "Vector", "",0.2,0.2,0.2',
        '\t\t\tP: "Diffuse", "Vector3D", "Vector", "",0.8,0.8,0.8',
        '\t\t\tP: "Opacity", "double", "Number", "",1',
        '\t\t}',
        '\t}',
    ]))
    tid = 74000001 + i
    vid = 75800001 + i
    png = open(TEXDIR + EMB[i], 'rb').read()
    b64 = base64.b64encode(png).decode()
    mats.append('\n'.join([
        '\tTexture: %d, "Texture::%s", "" {' % (tid, name),
        '\t\tType: "TextureVideoClip"',
        '\t\tVersion: 202',
        '\t\tTextureName: "Texture::%s"' % name,
        '\t\tMedia: "Video::%s"' % name,
        '\t\tFileName: "%s.png"' % name,
        '\t\tRelativeFilename: "%s.png"' % name,
        '\t\tModelUVTranslation: 0,0',
        '\t\tModelUVScaling: 1,1',
        '\t\tTexture_Alpha_Source: "None"',
        '\t\tCropping: 0,0,0,0',
        '\t}',
    ]))
    mats.append('\n'.join([
        '\tVideo: %d, "Video::%s", "Clip" {' % (vid, name),
        '\t\tType: "Clip"',
        '\t\tProperties70:  {',
        '\t\t\tP: "Path", "KString", "XRefUrl", "", "%s"' % name,
        '\t\t}',
        '\t\tUseMipMap: 0',
        '\t\tFilename: "%s.png"' % name,
        '\t\tRelativeFilename: "%s.png"' % name,
        '\t\tContent: "%s"' % b64,
        '\t}',
    ]))

defs = 'Definitions:  {\n\tVersion: 100\n\tCount: 31\n\tObjectType: "GlobalSettings" {\n\t\tCount: 1\n\t}\n\tObjectType: "Model" {\n\t\tCount: 2\n\t}\n\tObjectType: "Geometry" {\n\t\tCount: 1\n\t}\n\tObjectType: "Material" {\n\t\tCount: 9\n\t}\n\tObjectType: "Texture" {\n\t\tCount: 9\n\t}\n\tObjectType: "Video" {\n\t\tCount: 9\n\t}\n}\n'

out = header + defs
out += 'Objects:  {\n' + '\n'.join(geo) + '\n' + model + '\n' + root_block + '\n' + '\n'.join(mats) + '\n}\n'
conns = ['Connections:  {', '\t;Model::room_colored, Model::group', '\tC: "OO",990002,70982201',
         '\t;Model::group, Model::RootNode', '\tC: "OO",70982201,0',
         '\t;Geometry::room_colored, Model::room_colored', '\tC: "OO",990001,990002']
for i, name in enumerate(MATNAMES):
    conns.append('\t;Material::%s, Model::room_colored' % name)
    conns.append('\tC: "OO",%d,990002' % (79900001 + i))
    conns.append('\t;Texture::%s, Material::%s' % (name, name))
    conns.append('\tC: "OP",%d,%d, "DiffuseColor"' % (74000001 + i, 79900001 + i))
    conns.append('\t;Video::%s, Texture::%s' % (name, name))
    conns.append('\tC: "OO",%d,%d' % (75800001 + i, 74000001 + i))
conns.append('}')
out += '\n'.join(conns) + '\n' + takes
open(BASE + '/Tools/gltf_fix/room_colored.fbx', 'w', encoding='utf-8').write(out)
print('wrote room_colored.fbx: verts', len(verts) // 3, 'polys', len(mats_idx))
