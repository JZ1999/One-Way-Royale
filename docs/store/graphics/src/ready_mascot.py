"""Voxel-style 3D rebuild of the Ready Games mascot (arcade-cabinet robot) for OWR art.

Ready Games granted use of its mascot for Ready Dash, formerly One Way Royale (Alejandro, 2026-12-17).
Built from scratch as voxel-aligned boxes (1 voxel = 0.1 m) so it matches the game's blocky look.
Usage: blender -b --factory-startup -P ready_mascot.py -- <out_dir>
Renders: mascot_front34.png (hero 3/4), mascot_run.png (leaning forward, dash pose), and saves mascot.blend.
"""
import bpy, sys, os, math
from mathutils import Vector

OUT = sys.argv[sys.argv.index("--") + 1]
os.makedirs(OUT, exist_ok=True)
V = 0.1  # voxel size in meters

# Ready Games palette (sampled from store.readygamescr.com CSS + mascot art).
PAL = {
    "navy": (0x1B, 0x13, 0x63), "indigo": (0x31, 0x2A, 0x72), "screen": (0x08, 0x06, 0x1A),
    "pink": (0xFF, 0x4F, 0xA8), "pink_lt": (0xFF, 0xA6, 0xD5), "blue": (0x1E, 0x5B, 0xE6),
    "yellow": (0xFF, 0xDE, 0x4D), "grey": (0xC4, 0xC8, 0xD4), "grey_dk": (0x6A, 0x6E, 0x80),
    "white": (0xF7, 0xF7, 0xF7), "red": (0xE8, 0x2A, 0x2E), "green": (0x3D, 0xDC, 0x84),
    "lime": (0xAA, 0xFF, 0x00), "cyan": (0x15, 0xD8, 0xFF), "black": (0x10, 0x10, 0x18),
    "gold": (0xFF, 0xC8, 0x28), "gold_dk": (0xC8, 0x8C, 0x14),
}
EMISSIVE = {"lime": 0.6, "green": 0.8, "pink_lt": 1.5, "cyan": 1.5}

def srgb_to_lin(c):
    c = c / 255
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

_mats = {}
def mat(name):
    """One material per palette color; emissive ones glow like the neon accents on the site."""
    if name in _mats:
        return _mats[name]
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    rgb = tuple(srgb_to_lin(v) for v in PAL[name]) + (1,)
    b.inputs["Base Color"].default_value = rgb
    b.inputs["Roughness"].default_value = 0.45
    if name in EMISSIVE:
        b.inputs["Emission Color"].default_value = rgb
        b.inputs["Emission Strength"].default_value = EMISSIVE[name]
    _mats[name] = m
    return m

ROOT = None
def box(x0, y0, z0, x1, y1, z1, color, bevel=0.15):
    """Axis-aligned box in voxel coords (x: right, y: back(+)/front(-), z: up)."""
    sx, sy, sz = (x1 - x0) * V, (y1 - y0) * V, (z1 - z0) * V
    bpy.ops.mesh.primitive_cube_add(size=1, location=((x0 + x1) / 2 * V, (y0 + y1) / 2 * V, (z0 + z1) / 2 * V))
    o = bpy.context.active_object
    o.scale = (sx, sy, sz)
    bpy.ops.object.transform_apply(scale=True)
    o.data.materials.append(mat(color))
    if bevel:
        bv = o.modifiers.new("bevel", "BEVEL"); bv.width = bevel * V * 0.3; bv.segments = 2
    o.parent = ROOT
    return o

def build_mascot():
    """Cabinet 16w x 10d x 24h voxels, centered on x, front face at y=-5."""
    # Lower cabinet + base plinth.
    box(-7, -5, 1, 7, 5, 10, "blue")
    box(-7.5, -5.5, 0, 7.5, 5.5, 1, "navy")
    # Doors: yellow frames with blue inset, white handles.
    for cx in (-3.5, 3.5):
        box(cx - 3, -5.3, 2, cx + 3, -5, 9, "yellow", 0)
        box(cx - 2.2, -5.45, 2.8, cx + 2.2, -5.2, 8.2, "blue", 0)
        box(cx - 0.5 if cx < 0 else cx - 0.5, -5.6, 4.5, cx + 0.5, -5.3, 6.5, "white", 0)
    # Control panel (protrudes to the front).
    box(-8, -8, 10, 8, 5, 12, "grey")
    box(-8, -8.2, 9.6, 8, -7.8, 10, "grey_dk", 0)
    # Joystick: black stick + red ball.
    box(-6, -7, 12, -5, -6, 14, "black", 0)
    box(-6.8, -7.8, 14, -4.2, -5.2, 16, "red")
    # Arcade buttons: two rows, the colors from the mascot art.
    row1 = ["yellow", "red", "blue", "green"]
    row2 = ["yellow", "red", "blue", "green"]
    for i, c in enumerate(row1):
        box(-2.5 + i * 2.4, -7.3, 12, -1.1 + i * 2.4, -6.1, 12.6, c, 0)
    for i, c in enumerate(row2):
        box(-1.5 + i * 2.4, -5.6, 12, -0.1 + i * 2.4, -4.4, 12.6, c, 0)
    # Upper cabinet (navy) with the screen face.
    box(-7, -4, 12, 7, 5, 21, "navy")
    box(-6, -4.3, 13, 6, -3.9, 20.2, "screen", 0)
    # Face: big green shades + bridge, and a smirk.
    box(-5.2, -4.45, 16.4, -0.8, -4.2, 18.8, "lime", 0)
    box(0.8, -4.45, 16.4, 5.2, -4.2, 18.8, "lime", 0)
    box(-0.8, -4.45, 18.0, 0.8, -4.2, 18.6, "green", 0)
    box(-2.5, -4.45, 14.2, 2.0, -4.2, 14.8, "green", 0)
    box(2.0, -4.45, 14.8, 3.0, -4.2, 15.4, "green", 0)
    # Marquee: pink top with glowing light strip.
    box(-7.5, -5, 21, 7.5, 5, 24, "pink")
    box(-6.5, -5.3, 21.8, 6.5, -5, 23.2, "pink_lt", 0)
    # Side stickers (retro-store vibe, original shapes).
    box(7, -2, 3, 7.3, 1, 6, "red", 0)
    box(7, 2, 6, 7.3, 4, 8, "cyan", 0)
    # Gloves: chunky white cartoon hands resting on the panel edges, with cuffs.
    for s in (-1, 1):
        box(s * 8.5 - 2, -7.5, 10.5, s * 8.5 + 2, -3.5, 14, "white")
        box(s * 8.5 - 1.5, -3.5, 11, s * 8.5 + 1.5, -1.5, 13.5, "white")
        box(s * 8.5 - 2.2, -1.5, 10.8, s * 8.5 + 2.2, 0, 13.8, "navy")
        box(s * 8.5 - 2.2 * s - 0.6, -6.5, 14, s * 8.5 - 2.2 * s + 0.6, -5.0, 15.2, "white")  # thumb

def build_crown():
    """Gold voxel crown sitting on the marquee: 'Royale' = last one standing."""
    for x in range(-5, 6, 1):
        box(x - 0.5, -3, 24, x + 0.5, 3, 26, "gold", 0.05)
    for x in (-5, 0, 5):
        box(x - 1, -1, 26, x + 1, 1, 29, "gold", 0.05)
    box(-0.8, -3.3, 24.4, 0.8, -3, 25.6, "red", 0)
    box(-5, -3.2, 24.2, 5, -3, 24.6, "gold_dk", 0)

def setup_scene(cam_loc, target, lens):
    sc = bpy.context.scene
    engines = [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    sc.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in engines else "BLENDER_EEVEE"
    sc.render.resolution_x = sc.render.resolution_y = 1024
    sc.render.film_transparent = True
    sc.view_settings.view_transform = "Standard"
    try:
        sc.eevee.use_bloom = True  # older EEVEE only; harmless if missing
    except AttributeError:
        pass
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam); sc.camera = cam
    cam.location = cam_loc
    cam.rotation_euler = (Vector(target) - Vector(cam_loc)).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = lens
    def light(name, energy, rot, color=(1, 1, 1)):
        l = bpy.data.objects.new(name, bpy.data.lights.new(name, "SUN"))
        l.data.energy = energy; l.data.color = color
        l.rotation_euler = tuple(math.radians(a) for a in rot)
        sc.collection.objects.link(l)
    light("key", 3.2, (50, 10, 30))
    light("rim_lime", 2.0, (70, 0, 200), (0.67, 1.0, 0.2))     # neon rim like the site's lime accents
    light("rim_pink", 1.6, (65, 0, 150), (1.0, 0.35, 0.65))
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs["Color"].default_value = (0.55, 0.5, 0.9, 1); bg.inputs["Strength"].default_value = 0.5

def render(name):
    bpy.context.scene.render.filepath = os.path.join(OUT, name)
    bpy.ops.render.render(write_still=True)
    print("[ok]", name)

bpy.ops.wm.read_factory_settings(use_empty=True)
ROOT = bpy.data.objects.new("ReadyMascot", None)
bpy.context.scene.collection.objects.link(ROOT)
build_mascot()
# build_crown()  # removed 2026-12-17: Alejandro wants the icon without the crown (function kept in case it comes back)
setup_scene((2.4, -4.6, 2.4), (0, 0, 1.45), 50)
render("mascot_front34.png")
# Dash pose: lean forward toward the camera side, like it is racing down the one-way track.
ROOT.rotation_euler = (math.radians(12), 0, math.radians(-15))  # +X tilt = top toward the camera (front is -Y)
render("mascot_run.png")
ROOT.rotation_euler = (0, 0, 0)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "mascot.blend"))
print("[ok] saved blend")
