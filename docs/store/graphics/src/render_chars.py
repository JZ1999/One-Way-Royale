# Renders MMMM voxel characters from the game for Play Store icon variants.
# Usage: blender -b --factory-startup -P render_chars.py -- <fbx_dir> <out_dir>
import bpy, sys, os, math
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:]
FBX_DIR, OUT = argv[0], argv[1]
os.makedirs(OUT, exist_ok=True)

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def load_char(name, loc=(0, 0, 0), rot_z=0.0):
    """Import one character FBX, wire its palette texture (nearest filter keeps voxel look)."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(FBX_DIR, name + ".fbx"))
    objs = [o for o in bpy.data.objects if o not in before]
    tex = os.path.join(FBX_DIR, name + "_texture0.png")
    img = bpy.data.images.load(tex)
    mat = bpy.data.materials.new(name + "_m")
    mat.use_nodes = True
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = img; t.interpolation = "Closest"
    nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.8
    meshes = [o for o in objs if o.type == "MESH"]
    for o in meshes:
        o.data.materials.clear(); o.data.materials.append(mat)
        for poly in o.data.polygons: poly.use_smooth = False  # voxel look needs flat faces
    roots = [o for o in objs if o.parent is None]
    # Normalize: height 1.0, feet at z=0, centered.
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in meshes for c in o.bound_box]
    mn = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    mx = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    s = 1.0 / (mx.z - mn.z)
    empty = bpy.data.objects.new(name + "_root", None)
    bpy.context.scene.collection.objects.link(empty)
    for r in roots:
        r.parent = empty
    center = (mn + mx) / 2
    for r in roots:
        r.location -= Vector((center.x, center.y, mn.z))
    empty.scale = (s, s, s)
    empty.location = loc
    empty.rotation_euler = (0, 0, rot_z + math.pi)  # MMMM models face +Y; flip to face camera
    return empty, (mx - mn) * s

def setup(cam_loc, target, lens=50, ortho=None):
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in [i.identifier for i in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items] else "BLENDER_EEVEE"
    sc.render.resolution_x = sc.render.resolution_y = 1024
    sc.render.film_transparent = True
    sc.view_settings.view_transform = "Standard"
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    sc.collection.objects.link(cam); sc.camera = cam
    cam.location = cam_loc
    d = Vector(target) - Vector(cam_loc)
    cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    if ortho:
        cam.data.type = "ORTHO"; cam.data.ortho_scale = ortho
    else:
        cam.data.lens = lens
    sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun", "SUN"))
    sun.data.energy = 3.5; sun.rotation_euler = (math.radians(50), math.radians(10), math.radians(35))
    sc.collection.objects.link(sun)
    fill = bpy.data.objects.new("fill", bpy.data.lights.new("fill", "SUN"))
    fill.data.energy = 1.2; fill.rotation_euler = (math.radians(60), 0, math.radians(-140))
    sc.collection.objects.link(fill)
    w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
    bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs["Color"].default_value = (0.9, 0.92, 1, 1); bg.inputs["Strength"].default_value = 0.6

def render(path):
    bpy.context.scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    print("[ok]", path)

# A: hero close-up (3/4 view), head+torso.
reset()
load_char("chr_raver1", rot_z=math.radians(-20))
setup((1.2, -2.4, 1.6), (0, 0, 0.62), lens=70)
render(os.path.join(OUT, "hero.png"))

# B: three runners in a wedge, low camera, racing toward viewer.
reset()
load_char("chr_raver2", (0, 0, 0), math.radians(-10))
load_char("chr_sumo1", (-0.75, 0.9, 0), math.radians(-10))
load_char("chr_sports1", (0.75, 0.9, 0), math.radians(-10))
setup((0.6, -4.2, 1.2), (0, 0.4, 0.5), lens=50)
render(os.path.join(OUT, "trio.png"))

# C: full body single runner, front 3/4.
reset()
load_char("chr_sports1", rot_z=math.radians(-30))
setup((1.8, -3.2, 1.0), (0, 0, 0.5), lens=50)
render(os.path.join(OUT, "single.png"))
