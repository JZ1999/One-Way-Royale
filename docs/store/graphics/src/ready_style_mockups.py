"""Ready Games re-theme of One Way Royale: style-guide mockup renders (voxel 3D).

Approved by Alejandro 2026-12-17 (guía de estilo v1). Asset builders live in ready_voxkit.py.
Usage: blender -b --factory-startup -P ready_style_mockups.py -- <out_dir>
Outputs: gameplay.png (portrait in-game view), lineup.png (runners), props.png (coin, obstacles, decor).
"""
import bpy, sys, os, math
from mathutils import Vector
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from ready_voxkit import *  # noqa: F401,F403  (builders + palette)

OUT = sys.argv[sys.argv.index("--") + 1]
os.makedirs(OUT, exist_ok=True)

# ---------------------------------------------------------------- scene helpers
def setup(res, cam_loc, target, lens=50, ortho=None, bg=(0.02, 0.0, 0.07)):
    sc = bpy.context.scene
    engines = [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
    sc.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in engines else "BLENDER_EEVEE"
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.view_settings.view_transform = "Standard"
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam); sc.camera = cam
    cam.location = cam_loc
    cam.rotation_euler = (Vector(target) - Vector(cam_loc)).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = lens
    if ortho:
        cam.data.type = "ORTHO"; cam.data.ortho_scale = ortho
    def light(name, energy, rot, color=(1, 1, 1)):
        l = bpy.data.objects.new(name, bpy.data.lights.new(name, "SUN"))
        l.data.energy = energy; l.data.color = color
        l.rotation_euler = tuple(math.radians(a) for a in rot)
        sc.collection.objects.link(l)
    light("key", 3.0, (45, 15, 35))
    light("rim_pink", 1.4, (65, 0, 160), (1.0, 0.35, 0.65))
    light("rim_cyan", 1.0, (65, 0, 250), (0.3, 0.85, 1.0))
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    b = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
    b.inputs["Color"].default_value = bg + (1,); b.inputs["Strength"].default_value = 1.0

def render(name):
    bpy.context.scene.render.filepath = os.path.join(OUT, name)
    bpy.ops.render.render(write_still=True)
    print("[ok]", name)

# ---------------------------------------------------------------- mockup 1: gameplay (portrait, like the game camera)
reset()
ground(150, 600)
track(55, -16); track(55, 16)
leaves = ["lime", "pink", "cyan", "yellow", "green"]
k = 0
for side in (-1, 1):
    for i in range(22):
        x = side * (42 + (i % 2) * 12 + (i * 7 % 5))
        y = -30 + i * 20
        if i % 4 == 3:
            cabinet_decor((x * V, y * V, 0), 90 * -side, leaves[(k + 1) % 5])
        elif i % 2:
            palm((x * V, y * V, 0), leaves[k % 5], 1.5)
        else:
            tree((x * V, y * V, 0), leaves[k % 5], 1.5)
        k += 1
runner("cabi", (-16 * V, 20 * V, 0), 0, 1.0)
runner("casete", (16 * V, 50 * V, 0), 0, 1.0)
for i in range(4):
    coin((-16 * V, (45 + i * 9) * V, 4 * V))
crate((16 * V, 110 * V, 0)); barrier((-16 * V, 130 * V, 0)); lag_zone((16 * V, 160 * V, 0.0))
setup((720, 1280), (7.5, -2.5, 13), (0, 6.5, 0), 30)
render("gameplay.png")

# ---------------------------------------------------------------- mockup 2: runner lineup
reset()
bpy.context.scene.render.film_transparent = True  # lineup is reused as a cut-out in the menu mockup
group("floor"); box(-40, -20, -1, 40, 20, 0, "indigo", False)
for i, n in enumerate(list(RUNNERS)[:4]):
    runner(n, ((-15 + i * 10) * V, 0, 0), -20, 1.0)
setup((1600, 800), (0.6, -6.2, 1.6), (0, 0, 0.95), 50, bg=(0.02, 0.0, 0.07))
render("lineup.png")

# ---------------------------------------------------------------- mockup 3: props sheet
reset()
group("floor"); box(-60, -25, -1, 60, 25, 0, "indigo", False)
coin((-42 * V, 0, 4 * V)); crate((-25 * V, 0, 0)); barrier((-6 * V, 0, 0)); cone((10 * V, 0, 0))
lag_zone((24 * V, 0, 0)); palm((38 * V, 2 * V, 0), "lime"); tree((47 * V, 2 * V, 0), "pink"); cabinet_decor((56 * V, 2 * V, 0), -20, "cyan")
setup((1600, 700), (0.7, -12, 6), (0.7, 0, 0.6), 50, ortho=11.5)
render("props.png")
