"""Arcade Tall 6x11: an original bitmap font in the style of the early-90s arcade letters (#ARCADE-TALL-FONT1, 2026-12-18).

Leo, 2026-12-18, on the arcade INSERT COIN look he wanted: "esto estaba buscando. Algo asi! ... más fancy", then on the
result: "hermoso ... Esta fuente COPIALA A TODOS LOS DEMAS PROYECTOS". The letters of those arcade games belong to their
makers (and ripped sheets are not used), so this one is drawn from scratch in that spirit: tall condensed capitals, 6 x 11
with 2-pixel strokes, a 1-pixel dark outline all round, and the face shaded from white at the top to grey at the bottom.
Monospaced on 8 pixels. A-Z, the accented capitals of EN / ES / PT-BR / FR / DE / IT, 0-9 and ! ? . , : - ' / ¡ ¿ _.

The face is white-to-grey and the outline near black: the TMP shader "TextMeshPro/Bitmap Colored" multiplies the atlas by
the text colour, so the colour tints the face and keeps its shading. That shader has to be in the project: the script
finds it under Assets and uses its GUID.

Writes, into the folder that already holds "Arcade Tall 6x11 Bitmap.asset" (or, the first time, the folder given as the
argument, relative to the project, default Assets/Fonts):
  Arcade Tall 6x11 Sheet.png    the glyphs in one row, 10 x 20 tiles, in GLYPHS order (input, for editing / viewing)
  Arcade Tall 6x11 Atlas.png    the packed atlas the font samples (output)
  Arcade Tall 6x11 Bitmap.asset the TMP font asset (material sub-asset on the Bitmap Colored shader)
  .meta files only when missing, with the fixed GUIDs below, so a rebuild never breaks a reference.
In a game that does not use the font, Atlas and Bitmap are named "... Atlas (Not Used).png" / "... Bitmap (Not Used).asset"
(the Sheet keeps its name, like every other font); the script finds that name and keeps it (#ARCADE-TALL-NOTUSED1).

Run from the project root (needs Pillow):  python Tools/arcade_tall_font.py ["Assets/<fonts folder>"]
The same file in every project; nothing in it is per project.
"""
import os
import sys

from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))  # Tools/ sits in the project root
ASSETS = os.path.join(ROOT, "Assets")
NAME = "Arcade Tall 6x11"


SUFFIX = ""  # " (Not Used)" in a game that does not use the font (#ARCADE-TALL-NOTUSED1)


def find_fonts_folder():
    global SUFFIX
    for d, _, files in os.walk(ASSETS):
        for suffix in ("", " (Not Used)"):
            if NAME + " Bitmap" + suffix + ".asset" in files:
                SUFFIX = suffix
                return d
    rel = sys.argv[1] if len(sys.argv) > 1 else os.path.join("Assets", "Fonts")
    return os.path.join(ROOT, rel)


def find_shader_guid():
    for d, _, files in os.walk(ASSETS):
        for f in files:
            if f.endswith(".shader"):
                path = os.path.join(d, f)
                with open(path, encoding="utf-8", errors="ignore") as fh:
                    if fh.readline().strip().startswith('Shader "TextMeshPro/Bitmap Colored"'):
                        with open(path + ".meta", encoding="utf-8") as meta:
                            for line in meta:
                                if line.startswith("guid:"):
                                    return line.split()[1]
    sys.exit('No "TextMeshPro/Bitmap Colored" shader under Assets: copy TMP_Bitmap-Colored.shader (+ .meta) in first.')


FONTS = find_fonts_folder()
GUID_SHEET = "e9366ad3e90042b090e4071a858c7b66"
GUID_ATLAS = "75e52c5d7373499080d90a5bc769f7e4"
GUID_FONT = "ae1a5bee6f4646fb8f51c859106d12b5"
GUID_SHADER_BITMAP_COLORED = find_shader_guid()
GUID_TMP_FONT_ASSET_SCRIPT = "71c1514a6bd24e1e882cebbe1904ce04"
MATERIAL_FILE_ID = "-5718294316094418213"

ADVANCE = 8      # monospaced: 6-pixel face + its outline
FACE_W = 6
CAP = 11         # face rows above the baseline
ACCENT_TOP = 14  # accents: 2 rows, with 1 empty row over the capital
OUTLINE = (14, 12, 20, 255)


def shade(y):
    """Face grey by height (y = 0 on the baseline): white on top, a light band, grey at the bottom."""
    if y >= 7:
        return 255
    if y == 6:
        return 236
    if y >= 4:
        return 212
    if y >= 2:
        return 186
    return 158


# 6 x 11 faces (M and W 7 wide), X = face.
def g(*rows):
    return list(rows)


H2 = "XX..XX"
G = {
    "A": g(".XXXX.", "XXXXXX", H2, H2, H2, "XXXXXX", "XXXXXX", H2, H2, H2, H2),
    "B": g("XXXXX.", "XXXXXX", H2, H2, "XXXXX.", "XXXXX.", H2, H2, H2, "XXXXXX", "XXXXX."),
    "C": g(".XXXX.", "XXXXXX", H2, "XX....", "XX....", "XX....", "XX....", "XX....", H2, "XXXXXX", ".XXXX."),
    "D": g("XXXXX.", "XXXXXX", H2, H2, H2, H2, H2, H2, H2, "XXXXXX", "XXXXX."),
    "E": g("XXXXXX", "XXXXXX", "XX....", "XX....", "XXXXX.", "XXXXX.", "XX....", "XX....", "XX....", "XXXXXX", "XXXXXX"),
    "F": g("XXXXXX", "XXXXXX", "XX....", "XX....", "XXXXX.", "XXXXX.", "XX....", "XX....", "XX....", "XX....", "XX...."),
    "G": g(".XXXX.", "XXXXXX", H2, "XX....", "XX....", "XX.XXX", "XX.XXX", H2, H2, "XXXXXX", ".XXXX."),
    "H": g(H2, H2, H2, H2, "XXXXXX", "XXXXXX", H2, H2, H2, H2, H2),
    "I": g("XXXX", "XXXX", ".XX.", ".XX.", ".XX.", ".XX.", ".XX.", ".XX.", ".XX.", "XXXX", "XXXX"),
    "J": g("....XX", "....XX", "....XX", "....XX", "....XX", "....XX", "....XX", H2, H2, "XXXXXX", ".XXXX."),
    "K": g(H2, H2, "XX.XX.", "XX.XX.", "XXXX..", "XXXX..", "XX.XX.", "XX.XX.", H2, H2, H2),
    "L": g("XX....", "XX....", "XX....", "XX....", "XX....", "XX....", "XX....", "XX....", "XX....", "XXXXXX", "XXXXXX"),
    "M": g("XX...XX", "XXX.XXX", "XXXXXXX", "XX.X.XX", "XX.X.XX", "XX...XX", "XX...XX", "XX...XX", "XX...XX", "XX...XX", "XX...XX"),
    "N": g(H2, "XXX.XX", "XXX.XX", "XXXXXX", "XXXXXX", "XX.XXX", "XX.XXX", H2, H2, H2, H2),
    "O": g(".XXXX.", "XXXXXX", H2, H2, H2, H2, H2, H2, H2, "XXXXXX", ".XXXX."),
    "P": g("XXXXX.", "XXXXXX", H2, H2, "XXXXXX", "XXXXX.", "XX....", "XX....", "XX....", "XX....", "XX...."),
    "Q": g(".XXXX.", "XXXXXX", H2, H2, H2, H2, H2, "XX.XXX", "XX.XXX", "XXXXX.", ".XXXXX"),
    "R": g("XXXXX.", "XXXXXX", H2, H2, "XXXXXX", "XXXXX.", "XX.XX.", "XX.XX.", H2, H2, H2),
    "S": g(".XXXX.", "XXXXXX", H2, "XX....", "XXXXX.", ".XXXXX", "....XX", "....XX", H2, "XXXXXX", ".XXXX."),
    "T": g("XXXXXX", "XXXXXX", "..XX..", "..XX..", "..XX..", "..XX..", "..XX..", "..XX..", "..XX..", "..XX..", "..XX.."),
    "U": g(H2, H2, H2, H2, H2, H2, H2, H2, H2, "XXXXXX", ".XXXX."),
    "V": g(H2, H2, H2, H2, H2, H2, H2, H2, ".XXXX.", ".XXXX.", "..XX.."),
    "W": g("XX...XX", "XX...XX", "XX...XX", "XX...XX", "XX...XX", "XX...XX", "XX.X.XX", "XX.X.XX", "XXXXXXX", "XXX.XXX", "XX...XX"),
    "X": g(H2, H2, H2, ".XXXX.", "..XX..", "..XX..", "..XX..", ".XXXX.", H2, H2, H2),
    "Y": g(H2, H2, H2, H2, ".XXXX.", "..XX..", "..XX..", "..XX..", "..XX..", "..XX..", "..XX.."),
    "Z": g("XXXXXX", "XXXXXX", "....XX", "...XX.", "...XX.", "..XX..", ".XX...", ".XX...", "XX....", "XXXXXX", "XXXXXX"),
    "0": g(".XXXX.", "XXXXXX", H2, H2, "XX.XXX", "XXXXXX", "XXX.XX", H2, H2, "XXXXXX", ".XXXX."),
    "1": g("..XX..", ".XXX..", "XXXX..", "..XX..", "..XX..", "..XX..", "..XX..", "..XX..", "..XX..", "XXXXXX", "XXXXXX"),
    "2": g(".XXXX.", "XXXXXX", H2, "....XX", "...XXX", "..XXX.", ".XXX..", "XXX...", "XX....", "XXXXXX", "XXXXXX"),
    "3": g(".XXXX.", "XXXXXX", H2, "....XX", "..XXX.", "..XXXX", "....XX", "....XX", H2, "XXXXXX", ".XXXX."),
    "4": g("...XX.", "..XXX.", ".XXXX.", "XX.XX.", "XX.XX.", "XXXXXX", "XXXXXX", "...XX.", "...XX.", "...XX.", "...XX."),
    "5": g("XXXXXX", "XXXXXX", "XX....", "XX....", "XXXXX.", "XXXXXX", "....XX", "....XX", H2, "XXXXXX", ".XXXX."),
    "6": g(".XXXX.", "XXXXXX", H2, "XX....", "XXXXX.", "XXXXXX", H2, H2, H2, "XXXXXX", ".XXXX."),
    "7": g("XXXXXX", "XXXXXX", "....XX", "....XX", "...XX.", "...XX.", "..XX..", "..XX..", "..XX..", "..XX..", "..XX.."),
    "8": g(".XXXX.", "XXXXXX", H2, H2, ".XXXX.", "XXXXXX", H2, H2, H2, "XXXXXX", ".XXXX."),
    "9": g(".XXXX.", "XXXXXX", H2, H2, H2, "XXXXXX", ".XXXXX", "....XX", H2, "XXXXXX", ".XXXX."),
    "!": g("XX", "XX", "XX", "XX", "XX", "XX", "XX", "..", "..", "XX", "XX"),
    "?": g(".XXXX.", "XXXXXX", H2, "....XX", "...XX.", "..XX..", "..XX..", "......", "......", "..XX..", "..XX.."),
    ".": g("..", "..", "..", "..", "..", "..", "..", "..", "..", "XX", "XX"),
    ",": g("..", "..", "..", "..", "..", "..", "..", "..", "..", "XX", "XX", ".X"),
    ":": g("..", "..", "..", "XX", "XX", "..", "..", "..", "..", "XX", "XX"),
    "-": g("....", "....", "....", "....", "....", "XXXX", "XXXX", "....", "....", "....", "...."),
    "'": g("XX", "XX", ".X", "..", "..", "..", "..", "..", "..", "..", ".."),
    "/": g("....XX", "....XX", "...XX.", "...XX.", "..XX..", "..XX..", ".XX...", ".XX...", "XX....", "XX....", "XX...."),
    "_": g("......", "......", "......", "......", "......", "......", "......", "......", "......", "......", "XXXXXX"),
    "¡": g("XX", "XX", "..", "..", "XX", "XX", "XX", "XX", "XX", "XX", "XX"),
    "¿": g("..XX..", "..XX..", "......", "......", "..XX..", "..XX..", ".XX...", "XX....", H2, "XXXXXX", ".XXXX."),
}

ACCENTS = {
    "acute": ["...XX.", "..XX.."],
    "grave": [".XX...", "..XX.."],
    "circ": ["..XX..", ".XXXX."],
    "tilde": [".XX..X", "X..XX."],
    "uml": ["XX..XX", "XX..XX"],
}
COMPOSED = {
    "Á": ("A", "acute"), "À": ("A", "grave"), "Â": ("A", "circ"), "Ã": ("A", "tilde"), "Ä": ("A", "uml"),
    "É": ("E", "acute"), "È": ("E", "grave"), "Ê": ("E", "circ"), "Ë": ("E", "uml"),
    "Í": ("I", "acute"), "Ì": ("I", "grave"), "Î": ("I", "circ"), "Ï": ("I", "uml"),
    "Ó": ("O", "acute"), "Ò": ("O", "grave"), "Ô": ("O", "circ"), "Õ": ("O", "tilde"), "Ö": ("O", "uml"),
    "Ú": ("U", "acute"), "Ù": ("U", "grave"), "Û": ("U", "circ"), "Ü": ("U", "uml"),
    "Ñ": ("N", "tilde"),
}
CEDILLA = ["..XX..", ".XX..."]  # under the C, rows -1 / -2

GLYPHS = ("ABCDEFGHIJKLMNOPQRSTUVWXYZ" + "ÁÀÂÃÄÉÈÊËÍÌÎÏÓÒÔÕÖÚÙÛÜÑÇ" + "0123456789" + "!?.,:-'/¡¿_")


def width_of(rows):
    return max(len(r) for r in rows)


def glyph_cells(ch):
    """Face pixels as {(x, yUp)}: yUp = 0 is the row on the baseline, CAP-1 the top capital row, negatives below."""
    cells = set()
    def put(rows, top, dx=0):  # top = yUp of the first row
        for r, line in enumerate(rows):
            for x, c in enumerate(line):
                if c == "X":
                    cells.add((x + dx, top - r))
    if ch in COMPOSED:
        base, acc = COMPOSED[ch]
        put(G[base], CAP - 1)
        put(ACCENTS[acc], ACCENT_TOP - 1, (width_of(G[base]) - FACE_W) // 2)  # centred over a narrow I
    elif ch == "Ç":
        put(G["C"], CAP - 1)
        put(CEDILLA, -1)
    else:
        put(G[ch], CAP - 1)
    return cells


def face_width(ch):
    base = "C" if ch == "Ç" else COMPOSED.get(ch, (ch,))[0]
    return width_of(G[base])


def render(ch):
    """RGBA image of the glyph (shaded face + outline), tight box, plus its bearing X / bearing Y (top, from the baseline)."""
    face = glyph_cells(ch)
    outline = {(x + dx, y + dy) for (x, y) in face for dx in (-1, 0, 1) for dy in (-1, 0, 1)} - face
    allc = face | outline
    minx = min(x for x, _ in allc); maxx = max(x for x, _ in allc)
    miny = min(y for _, y in allc); maxy = max(y for _, y in allc)
    w, h = maxx - minx + 1, maxy - miny + 1
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    for (x, y) in outline:
        img.putpixel((x - minx, maxy - y), OUTLINE)
    for (x, y) in face:
        v = 255 if y >= CAP else shade(y)
        img.putpixel((x - minx, maxy - y), (v, v, v, 255))
    centre = (FACE_W - face_width(ch)) // 2
    return img, minx + centre + 1, maxy + 1  # +1: the left outline sits in the 8-pixel cell, not before it


def tmp_hash(s):
    x = 0
    for c in s:
        x = (((x << 5) + x) ^ ord(c)) & 0xFFFFFFFF
    return x - (1 << 32) if x >= (1 << 31) else x


def write_if_missing(path, text):
    if not os.path.exists(path):
        with open(path, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)


TEXTURE_META = """fileFormatVersion: 2
guid: {guid}
TextureImporter:
  internalIDToNameTable: []
  externalObjects: {{}}
  serializedVersion: 12
  mipmaps:
    mipMapMode: 0
    enableMipMap: 0
    sRGBTexture: 1
    linearTexture: 0
    fadeOut: 0
    borderMipMap: 0
    mipMapsPreserveCoverage: 0
    alphaTestReferenceValue: 0.5
    mipMapFadeDistanceStart: 1
    mipMapFadeDistanceEnd: 3
  bumpmap:
    convertToNormalMap: 0
    externalNormalMap: 0
    heightScale: 0.25
    normalMapFilter: 0
    flipGreenChannel: 0
  isReadable: 0
  streamingMipmaps: 0
  streamingMipmapsPriority: 0
  vTOnly: 0
  ignoreMipmapLimit: 0
  grayScaleToAlpha: 0
  generateCubemap: 6
  cubemapConvolution: 0
  seamlessCubemap: 0
  textureFormat: 1
  maxTextureSize: 2048
  textureSettings:
    serializedVersion: 2
    filterMode: 0
    aniso: 1
    mipBias: 0
    wrapU: 1
    wrapV: 1
    wrapW: 1
  nPOTScale: 0
  lightmap: 0
  compressionQuality: 50
  spriteMode: 0
  spriteExtrude: 1
  spriteMeshType: 1
  alignment: 0
  spritePivot: {{x: 0.5, y: 0.5}}
  spritePixelsToUnits: 100
  spriteBorder: {{x: 0, y: 0, z: 0, w: 0}}
  spriteGenerateFallbackPhysicsShape: 1
  alphaUsage: 1
  alphaIsTransparency: 1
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
  platformSettings:
  - serializedVersion: 3
    buildTarget: DefaultTexturePlatform
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 3
    buildTarget: WebGL
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  - serializedVersion: 3
    buildTarget: Standalone
    maxTextureSize: 2048
    resizeAlgorithm: 0
    textureFormat: -1
    textureCompression: 0
    compressionQuality: 50
    crunchedCompression: 0
    allowsAlphaSplitting: 0
    overridden: 0
    ignorePlatformSupport: 0
    androidETC2FallbackOverride: 0
    forceMaximumCompressionQuality_BC6H_BC7: 0
  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID:
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {{}}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
"""

FONT_META = """fileFormatVersion: 2
guid: {guid}
NativeFormatImporter:
  externalObjects: {{}}
  mainObjectFileID: 11400000
  userData:
  assetBundleName:
  assetBundleVariant:
"""


def main():
    renders = {ch: render(ch) for ch in GLYPHS}

    # Sheet: one row of 10 x 20 tiles, baseline on tile row 15 (accents on top, cedilla / outline below).
    tile_w, tile_h, base_row = 10, 20, 15
    sheet = Image.new("RGBA", (tile_w * len(GLYPHS), tile_h), (0, 0, 0, 0))
    for i, ch in enumerate(GLYPHS):
        img, bx, by = renders[ch]
        sheet.paste(img, (i * tile_w + bx, base_row - by), img)
    sheet.save(os.path.join(FONTS, NAME + " Sheet.png"))

    # Atlas: glyphs packed in one row with 1 px padding; TMP rects count Y from the bottom.
    pad = 1
    atlas_w = sum(renders[ch][0].width + pad for ch in GLYPHS) + pad
    atlas_h = max(renders[ch][0].height for ch in GLYPHS) + 2 * pad
    atlas_w = 1 << (atlas_w - 1).bit_length()
    atlas_h = 1 << (atlas_h - 1).bit_length()
    atlas = Image.new("RGBA", (atlas_w, atlas_h), (0, 0, 0, 0))
    rects = {}
    x = pad
    for ch in GLYPHS:
        img = renders[ch][0]
        atlas.paste(img, (x, pad), img)
        rects[ch] = (x, atlas_h - pad - img.height, img.width, img.height)
        x += img.width + pad
    atlas.save(os.path.join(FONTS, NAME + " Atlas" + SUFFIX + ".png"))

    write_if_missing(os.path.join(FONTS, NAME + " Sheet.png.meta"), TEXTURE_META.format(guid=GUID_SHEET))
    write_if_missing(os.path.join(FONTS, NAME + " Atlas" + SUFFIX + ".png.meta"), TEXTURE_META.format(guid=GUID_ATLAS))
    write_if_missing(os.path.join(FONTS, NAME + " Bitmap" + SUFFIX + ".asset.meta"), FONT_META.format(guid=GUID_FONT))

    glyph_rows, char_rows = [], []
    def glyph(index, w, h, bx, by, adv, rx, ry):
        glyph_rows.append(
            f"  - m_Index: {index}\n    m_Metrics:\n      m_Width: {w}\n      m_Height: {h}\n"
            f"      m_HorizontalBearingX: {bx}\n      m_HorizontalBearingY: {by}\n      m_HorizontalAdvance: {adv}\n"
            f"    m_GlyphRect:\n      m_X: {rx}\n      m_Y: {ry}\n      m_Width: {w}\n      m_Height: {h}\n"
            f"    m_Scale: 1\n    m_AtlasIndex: 0\n    m_ClassDefinitionType: 0\n")
    def char(code, index):
        char_rows.append(f"  - m_ElementType: 1\n    m_Unicode: {code}\n    m_GlyphIndex: {index}\n    m_Scale: 1\n")
    glyph(0, 0, 0, 0, 0, ADVANCE, 0, 0)
    char(32, 0)
    for i, ch in enumerate(GLYPHS, start=1):
        img, bx, by = renders[ch]
        rx, ry, w, h = rects[ch]
        glyph(i, w, h, bx, by, ADVANCE, rx, ry)
        char(ord(ch), i)

    font_name = NAME + " Bitmap" + SUFFIX
    asset = f"""%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!21 &{MATERIAL_FILE_ID}
Material:
  serializedVersion: 8
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_Name: {NAME}
  m_Shader: {{fileID: 4800000, guid: {GUID_SHADER_BITMAP_COLORED}, type: 3}}
  m_Parent: {{fileID: 0}}
  m_ModifiedSerializedProperties: 0
  m_ValidKeywords: []
  m_InvalidKeywords: []
  m_LightmapFlags: 4
  m_EnableInstancingVariants: 0
  m_DoubleSidedGI: 0
  m_CustomRenderQueue: -1
  stringTagMap: {{}}
  disabledShaderPasses: []
  m_LockedProperties:
  m_SavedProperties:
    serializedVersion: 3
    m_TexEnvs:
    - _MainTex:
        m_Texture: {{fileID: 2800000, guid: {GUID_ATLAS}, type: 3}}
        m_Scale: {{x: 1, y: 1}}
        m_Offset: {{x: 0, y: 0}}
    m_Ints: []
    m_Floats:
    - _ColorMask: 15
    - _CullMode: 0
    - _MaskSoftnessX: 0
    - _MaskSoftnessY: 0
    - _Stencil: 0
    - _StencilComp: 8
    - _StencilOp: 0
    - _StencilReadMask: 255
    - _StencilWriteMask: 255
    - _VertexOffsetX: 0
    - _VertexOffsetY: 0
    m_Colors:
    - _ClipRect: {{r: -32767, g: -32767, b: 32767, a: 32767}}
    - _FaceColor: {{r: 1, g: 1, b: 1, a: 1}}
  m_BuildTextureStacks: []
  m_AllowLocking: 1
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 0}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {GUID_TMP_FONT_ASSET_SCRIPT}, type: 3}}
  m_Name: {font_name}
  m_EditorClassIdentifier:
  m_Version: 1.1.0
  m_FaceInfo:
    m_FaceIndex: 0
    m_FamilyName: {NAME}
    m_StyleName: Regular
    m_PointSize: 8
    m_Scale: 1
    m_UnitsPerEM: 0
    m_LineHeight: 16
    m_AscentLine: {CAP}
    m_CapLine: {CAP}
    m_MeanLine: 8
    m_Baseline: 0
    m_DescentLine: -2
    m_SuperscriptOffset: {CAP}
    m_SuperscriptSize: 0.5
    m_SubscriptOffset: -2
    m_SubscriptSize: 0.5
    m_UnderlineOffset: -3
    m_UnderlineThickness: 1
    m_StrikethroughOffset: 5
    m_StrikethroughThickness: 1
    m_TabWidth: {ADVANCE}
  hashCode: {tmp_hash(font_name)}
  material: {{fileID: {MATERIAL_FILE_ID}}}
  materialHashCode: {tmp_hash(NAME)}
  m_Material: {{fileID: {MATERIAL_FILE_ID}}}
  m_SourceFontFileGUID:
  m_CreationSettings:
    sourceFontFileName:
    sourceFontFileGUID:
    faceIndex: 0
    pointSizeSamplingMode: 0
    pointSize: 0
    padding: 0
    paddingMode: 0
    packingMode: 0
    atlasWidth: 0
    atlasHeight: 0
    characterSetSelectionMode: 0
    characterSequence:
    referencedFontAssetGUID:
    referencedTextAssetGUID:
    fontStyle: 0
    fontStyleModifier: 0
    renderMode: 0
    includeFontFeatures: 0
  m_SourceFontFile_EditorRef: {{fileID: 0}}
  m_SourceFontFile: {{fileID: 0}}
  m_SourceFontFilePath:
  m_AtlasPopulationMode: 0
  InternalDynamicOS: 0
  m_GlyphTable:
{''.join(glyph_rows)}  m_CharacterTable:
{''.join(char_rows)}  m_AtlasTextures:
  - {{fileID: 2800000, guid: {GUID_ATLAS}, type: 3}}
  m_AtlasTextureIndex: 0
  m_IsMultiAtlasTexturesEnabled: 0
  m_GetFontFeatures: 1
  m_ClearDynamicDataOnBuild: 0
  m_AtlasWidth: {atlas_w}
  m_AtlasHeight: {atlas_h}
  m_AtlasPadding: 0
  m_AtlasRenderMode: 4121
  m_UsedGlyphRects: []
  m_FreeGlyphRects: []
  m_FontFeatureTable:
    m_MultipleSubstitutionRecords: []
    m_LigatureSubstitutionRecords: []
    m_GlyphPairAdjustmentRecords: []
    m_MarkToBaseAdjustmentRecords: []
    m_MarkToMarkAdjustmentRecords: []
  m_ShouldReimportFontFeatures: 0
  m_FallbackFontAssetTable: []
  m_FontWeightTable:
""" + "".join("  - regularTypeface: {fileID: 0}\n    italicTypeface: {fileID: 0}\n" for _ in range(10)) + """  fontWeights: []
  normalStyle: 0
  normalSpacingOffset: 0
  boldStyle: 0.75
  boldSpacing: 7
  italicStyle: 35
  tabSize: 10
  m_fontInfo:
    Name:
    PointSize: 0
    Scale: 0
    CharacterCount: 0
    LineHeight: 0
    Baseline: 0
    Ascender: 0
    CapHeight: 0
    Descender: 0
    CenterLine: 0
    SuperscriptOffset: 0
    SubscriptOffset: 0
    SubSize: 0
    Underline: 0
    UnderlineThickness: 0
    strikethrough: 0
    strikethroughThickness: 0
    TabWidth: 0
    Padding: 0
    AtlasWidth: 0
    AtlasHeight: 0
  m_glyphInfoList: []
  m_KerningTable:
    kerningPairs: []
  fallbackFontAssets: []
  atlas: {fileID: 0}
"""
    with open(os.path.join(FONTS, font_name + ".asset"), "w", encoding="utf-8", newline="\n") as f:
        f.write(asset)
    print(f"{len(GLYPHS)} glyphs + space; atlas {atlas_w}x{atlas_h}; sheet {sheet.width}x{sheet.height}")


if __name__ == "__main__":
    sys.exit(main())
