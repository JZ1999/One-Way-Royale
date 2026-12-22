"""Export the Ready Games voxel assets of One Way Royale to Unity (FBX + palette atlas).

Why: Alejandro approved the style guide v1 (2026-12-17) and asked to re-theme all game art.
Each asset = one mesh with UVs pointing into a small palette atlas, so the whole game uses ONE
material (ReadyPalette.mat, Standard shader + emission map) = minimal draw calls on mobile.
Sizes are fitted in Unity by OwrReadyArt.cs to the bounds of the art they replace, so here
assets stay in voxel build space (1 voxel = 0.1 m) with origin at bottom-center.

Usage: blender -b --factory-startup -P ready_game_assets.py -- <unity_art_dir> [--characters]
Writes <dir>/Models/*.fbx, <dir>/Textures/ready_palette.png and ready_palette_emission.png.
"""
import bpy, sys, os
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import ready_voxkit as K
from ready_gamer_skins import SKINS, PIVOTS, ready_gamer

OUT = sys.argv[sys.argv.index("--") + 1]
ONLY_CHARACTERS = "--characters" in sys.argv   # leaves the props and the atlas as they are
MODELS, TEX = os.path.join(OUT, "Models"), os.path.join(OUT, "Textures")
os.makedirs(MODELS, exist_ok=True); os.makedirs(TEX, exist_ok=True)

# ---------------------------------------------------------------- palette atlas
CELL, COLS = 4, 8                       # 4x4 px per color: UVs sit in the cell center, so no bleeding with mipmaps off
NAMES = sorted(K.PAL)
ROWS = (len(NAMES) + COLS - 1) // COLS
W, H = COLS * CELL, ROWS * CELL

def cell_uv(name):
    i = NAMES.index(name)
    cx, cy = i % COLS, i // COLS
    return ((cx + 0.5) * CELL / W, 1 - (cy + 0.5) * CELL / H)

def write_atlas():
    """Albedo atlas (sRGB palette) + emission atlas (emissive colors scaled by strength, black elsewhere)."""
    for fname, emissive in (("ready_palette.png", False), ("ready_palette_emission.png", True)):
        img = bpy.data.images.new(fname, W, H, alpha=False)
        px = [0.0] * (W * H * 4)
        for name in NAMES:
            r, g, b = (c / 255 for c in K.PAL[name])
            if emissive:
                k = min(1.0, K.EMISSIVE.get(name, 0.0))
                r, g, b = r * k, g * k, b * k
            i = NAMES.index(name); cx, cy = i % COLS, i // COLS
            for y in range(CELL):
                for x in range(CELL):
                    py = H - 1 - (cy * CELL + y)          # Blender image rows go bottom-up
                    o = (py * W + cx * CELL + x) * 4
                    px[o:o + 4] = [r, g, b, 1.0]
        img.pixels = px
        img.filepath_raw = os.path.join(TEX, fname); img.file_format = "PNG"; img.save()
        print("[ok]", fname)

# ---------------------------------------------------------------- mesh bake + export
def bake_and_export(name, pivots=None):
    """Join the built boxes into one mesh (or one per moving part when pivots are given) and export one FBX."""
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    if not meshes:
        raise RuntimeError(f"{name}: builder produced no meshes")
    if pivots is None:
        baked = [join_boxes(meshes, name)]
    else:
        # Grouped first: joining deletes objects, and reading a deleted one fails.
        groups = {part: [o for o in meshes if o["part"] == part] for part in pivots}
        baked = [join_boxes(groups[part], part, pivot) for part, pivot in pivots.items()]
    bpy.ops.object.select_all(action="DESELECT")
    for o in baked:
        o.select_set(True)
    # Unity convention: Y up, -Z forward mapping + baked transform = no root rotation on import.
    bpy.ops.export_scene.fbx(filepath=os.path.join(MODELS, name + ".fbx"), use_selection=True,
                             object_types={"MESH"}, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False, use_mesh_modifiers=True)
    print("[ok]", name, sum(len(o.data.polygons) for o in baked), "faces,", len(baked), "part(s)")

def join_boxes(meshes, name, pivot=None):
    """One mesh with UVs on the palette cells. Its origin moves to the pivot (voxels) so Unity can turn it there."""
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    for o in meshes:  # bake bevel modifiers before joining
        bpy.context.view_layer.objects.active = o
        for m in list(o.modifiers):
            bpy.ops.object.modifier_apply(modifier=m.name)
    bpy.context.view_layer.objects.active = meshes[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    bpy.ops.object.transform_apply(location=pivot is not None, rotation=True, scale=True)
    if pivot is not None:
        bpy.context.scene.cursor.location = [p * K.V for p in pivot]
        bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    me = obj.data
    uv = me.uv_layers.new(name="UVMap") if not me.uv_layers else me.uv_layers[0]
    for poly in me.polygons:
        col = me.materials[poly.material_index].name.split(".")[0]
        u, v = cell_uv(col)
        for li in poly.loop_indices:
            uv.data[li].uv = (u, v)
    atlas = bpy.data.materials.get("ReadyPalette") or bpy.data.materials.new("ReadyPalette")
    me.materials.clear(); me.materials.append(atlas)
    obj.name = me.name = name
    return obj

def build(name, fn, pivots=None):
    K.reset(); K.BEVEL_SEGMENTS[0] = 1
    K.group(name)
    fn()
    bake_and_export(name, pivots)

# ---------------------------------------------------------------- runners: prefab name -> Ready Gamer skin
# The 21 selectable characters keep their prefab names (PlayerPrefs + Photon load them by name);
# only the mesh changes. All of them are themed skins of the Ready mascot (Alejandro, 2026-12-17:
# many different characters, each a full skin, not items). chr_costume1 = default unlocked = classic.
# Spare skin not mapped yet: "detective" (use it when a slot is added).
VARIANTS = {
    "chr_costume1": "clasico", "chr_sumo2": "playa", "chr_army1a": "astronauta", "chr_sumo1": "ninja",
    "chr_suit4": "pirata", "chr_suit1": "chef", "chr_ponytail2": "vaquero", "chr_naked5": "bombero",
    "chr_naked3": "rey", "chr_bananaman": "zombie", "chr_beardo1": "fantasma", "chr_lady3": "heroe",
    "chr_beardo3": "mago", "chr_beardo4": "navidad", "chr_bedroll1": "futbolista", "chr_bedroll2": "dino",
    "chr_bridget": "dorado", "chr_bro": "neon", "chr_brookie": "piloto", "chr_butcher": "calabaza",
    "chr_chef": "dj",
}

# Decor / hazards / pickups: mesh name -> builder (all at origin, bottom-center).
LEAVES = ["lime", "pink", "cyan", "yellow", "green"]
PROPS = {
    "ready_coin": lambda: K.coin((0, 0, 3 * K.V)),
    "ready_crate": lambda: K.crate((0, 0, 0)),
    "ready_barrier": lambda: K.barrier((0, 0, 0)),
    "ready_cone": lambda: K.cone((0, 0, 0)),
    "ready_lag": lambda: K.lag_zone((0, 0, 0)),
    "ready_arcade_cyan": lambda: K.cabinet_decor((0, 0, 0), 0, "cyan"),
    "ready_arcade_lime": lambda: K.cabinet_decor((0, 0, 0), 0, "lime"),
    "ready_arcade_pink": lambda: K.cabinet_decor((0, 0, 0), 0, "pink_lt"),
}
for leaf in LEAVES:
    PROPS["ready_tree_" + leaf] = (lambda l: lambda: K.tree((0, 0, 0), l))(leaf)
    PROPS["ready_palm_" + leaf] = (lambda l: lambda: K.palm((0, 0, 0), l))(leaf)

if not ONLY_CHARACTERS:
    write_atlas()
failed = []
for prefab, skin_name in VARIANTS.items():
    try:
        c, face, extras = SKINS[skin_name]
        build("ready_" + prefab, lambda c=c, f=face, e=extras: ready_gamer(c, f, e), PIVOTS)
    except Exception as e:  # keep going so one bad asset doesn't hide the others; reported below
        failed.append(prefab); print("FAILED", prefab, e)
for name, fn in ({} if ONLY_CHARACTERS else PROPS).items():
    try:
        build(name, fn)
    except Exception as e:
        failed.append(name); print("FAILED", name, e)
if failed:
    print("FAILED assets:", failed); sys.exit(1)
print("[ok] all assets exported")
