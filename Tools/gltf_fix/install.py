import os, re, json, shutil, random

BASE = 'D:/Unit/gameNTO'
OBJ = BASE + '/Assets/obj'
MATNAMES = ['room_atlas', 'room_panel', 'room_trim', 'prop_shelf', 'prop_sofa', 'prop_pillar', 'prop_ya', 'prop_yb', 'prop_yc']
EMB = ['UNMATCHED_meow_0', 'UNMATCHED_meow_1', 'UNMATCHED_meow_2', 'UNMATCHED_b_0', 'UNMATCHED_solo_0', 'UNMATCHED_cfk_0', 'UNMATCHED_yotti_0', 'UNMATCHED_yotti_1', 'UNMATCHED_yotti_2']
TEXDIR = BASE + '/Tools/gltf_fix/tex/'

GUIDS_FILE = BASE + '/Tools/gltf_fix/guids.json'
if os.path.exists(GUIDS_FILE):
    guids = json.load(open(GUIDS_FILE))
else:
    rnd = random.Random(20261121)
    guids = {}
    for n in MATNAMES:
        guids[n + '.png'] = ''.join(rnd.choice('0123456789abcdef') for _ in range(32))
        guids[n + '.mat'] = ''.join(rnd.choice('0123456789abcdef') for _ in range(32))
    json.dump(guids, open(GUIDS_FILE, 'w'))

# 1. FBX
shutil.copy(BASE + '/Tools/gltf_fix/room_colored.fbx', OBJ + '/kolodeckakoyta.fbx')

# 2. textures + meta
TEX_META = """fileFormatVersion: 2
guid: %s
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {}
  serializedVersion: 13
  mipmaps:
    mipMapMode: 0
    enableMipMap: 1
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    anisoFilter: 0
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 1
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {x: 0.5, y: 0.5}
  spritePixelsToUnits: 100
  spriteBorder: {x: 0, y: 0, z: 0, w: 0}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 0
  spriteTessellationDetail: -1
  textureType: 0
  textureShape: 1
  singleChannelComponent: 0
  flipbookRows: 1
  flipbookColumns: 1
  maxTextureSizeSet: 0
  compressionQualitySet: 0
  textureFormatSet: 0
  ignorePngGamma: 0
  applyGammaDecoding: 0
  swizzle: 50462976
  cookieLightType: 0
  platformSettings: []
  textureFormatHistory: []
  imageContentsHash:
    serializedVersion: 2
    Hash: 00000000000000000000000000000000
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolutionSteps: 7
  cubemapConvolutionExponent: 1.5
  maxAnisotropy: 1
  anisotropyLevel: 1
  compressionQuality: 50
  allowsAudioReactive: 0
  assetBundleName:
  assetBundleVariant:
"""
for i, name in enumerate(MATNAMES):
    png = name + '.png'
    shutil.copy(TEXDIR + EMB[i], OBJ + '/' + png)
    open(OBJ + '/' + png + '.meta', 'w').write(TEX_META % guids[png])

# 3. materials + meta (template from texture.mat)
tmpl = open(OBJ + '/texture.mat', encoding='utf-8').read()
mat_meta = """fileFormatVersion: 2
guid: %s
NativeFormatImporter:
  externalObjects: {}
  mainObjectFileID: 2100000
  userData: 
  assetBundleName: 
  assetBundleVariant: 
"""
for name in MATNAMES:
    m = tmpl.replace('m_Name: texture', 'm_Name: ' + name)
    m = m.replace("""    - _BaseMap:
        m_Texture: {fileID: 0}""", """    - _BaseMap:
        m_Texture: {fileID: 2800000, guid: %s, type: 3}""" % guids[name + '.png'])
    m = m.replace("""    - _MainTex:
        m_Texture: {fileID: 0}""", """    - _MainTex:
        m_Texture: {fileID: 2800000, guid: %s, type: 3}""" % guids[name + '.png'])
    open(OBJ + '/' + name + '.mat', 'w').write(m)
    open(OBJ + '/' + name + '.mat.meta', 'w').write(mat_meta % guids[name + '.mat'])

# 4. fbx.meta remap
meta = open(OBJ + '/kolodeckakoyta.fbx.meta', encoding='utf-8').read()
entries = ''.join("""  - first:
      type: UnityEngine:Material
      assembly: UnityEngine.CoreModule
      name: %s
    second: {fileID: 2100000, guid: %s, type: 2}
""" % (name, guids[name + '.mat']) for name in MATNAMES)
lines = meta.splitlines(keepends=True)
out = []
i = 0
replaced = False
while i < len(lines):
    if lines[i].strip() == 'externalObjects:' and not replaced:
        out.append(lines[i])
        out.append(entries)
        i += 1
        while i < len(lines) and not lines[i].startswith('  materials:'):
            i += 1
        replaced = True
        continue
    out.append(lines[i])
    i += 1
meta = ''.join(out)
open(OBJ + '/kolodeckakoyta.fbx.meta', 'w', encoding='utf-8').write(meta)
print('installed: fbx + 9 png + 9 mat + remap')
print('remap block present:', meta.count('name: room_') + meta.count('name: prop_'))
