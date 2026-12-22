"""Contact sheet of every Ready Gamer skin (review render before exporting to Unity).
Usage: blender -b --factory-startup -P ready_skins_sheet.py -- <out_png>
"""
import bpy, sys, os, math
from mathutils import Vector
sys.path.append(os.path.dirname(os.path.abspath(__file__)))
import ready_voxkit as K
from ready_gamer_skins import SKINS, ready_gamer

args = sys.argv[sys.argv.index("--") + 1:]
OUT = args[0]
ONLY = args[1].split(",") if len(args) > 1 else None   # optional: review a few skins bigger
if ONLY:
    SKINS = {k: v for k, v in SKINS.items() if k in ONLY}
K.reset()
COLS = min(6, len(SKINS))
for i, (name, (c, face, extras)) in enumerate(SKINS.items()):
    K.group(name, ((i % COLS) * 2.4, 0, -(i // COLS) * 3.2), -25)  # rows stacked in Z so none hides another
    ready_gamer(c, face, extras)
sc = bpy.context.scene
engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
sc.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in engines else "BLENDER_EEVEE"
sc.render.resolution_x, sc.render.resolution_y = 1800, 1300
sc.view_settings.view_transform = "Standard"
rows = (len(SKINS) + COLS - 1) // COLS
center = Vector(((COLS - 1) * 1.2, 0, 1.2 - (rows - 1) * 1.6))
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = 16.5 if not ONLY else 3.2 * COLS
cam.location = center + Vector((0, -20, 4)); cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
for name, e, rot, col in (("key", 3, (45, 10, 30), (1, 1, 1)), ("pink", 1.2, (65, 0, 160), (1, .35, .65)), ("cyan", 1, (65, 0, 250), (.3, .85, 1))):
    l = bpy.data.objects.new(name, bpy.data.lights.new(name, "SUN")); l.data.energy = e; l.data.color = col
    l.rotation_euler = tuple(math.radians(a) for a in rot); sc.collection.objects.link(l)
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
b = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND"); b.inputs["Color"].default_value = (0.02, 0, 0.07, 1)
sc.render.filepath = OUT; bpy.ops.render.render(write_still=True); print("[ok]", OUT)
