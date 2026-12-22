"""Ready Games voxel kit for One Way Royale: palette, voxel box builder and every asset builder.

Shared by ready_style_mockups.py (approved style guide renders, 2026-12-17) and
ready_game_assets.py (meshes exported to Unity). Change a design here and both stay in sync.
1 voxel = 0.1 m in build space; exports rescale to game size.
"""
import bpy, math

V = 0.1  # voxel size in meters

# Ready Games palette (store.readygamescr.com CSS + mascot art). Keep in sync with ready_mascot.py.
PAL = {
    "void": (0x05, 0x00, 0x33), "navy": (0x1B, 0x13, 0x63), "indigo": (0x31, 0x2A, 0x72),
    "lavender": (0x8D, 0x89, 0xB1), "lime": (0xAA, 0xFF, 0x00), "green": (0x3D, 0xDC, 0x84),
    "coral": (0xFF, 0x5A, 0x5F), "yellow": (0xFF, 0xDE, 0x4D), "red": (0xD4, 0x24, 0x26),
    "cyan": (0x15, 0xD8, 0xFF), "pink": (0xFF, 0x4F, 0xA8), "pink_lt": (0xFF, 0xA6, 0xD5),
    "blue": (0x1E, 0x5B, 0xE6), "white": (0xF7, 0xF7, 0xF7), "screen": (0x08, 0x06, 0x1A),
    "grey": (0xC4, 0xC8, 0xD4), "grey_dk": (0x6A, 0x6E, 0x80), "black": (0x10, 0x10, 0x18),
    "gold": (0xFF, 0xC8, 0x28), "gold_dk": (0xC8, 0x8C, 0x14), "skin": (0xF2, 0xB8, 0x8C),
    "skin_dk": (0xA8, 0x6B, 0x48), "trunk": (0x2A, 0x1E, 0x4A),
}
# Neon accents glow (strength); the rest is flat toy-plastic.
EMISSIVE = {"lime": 0.9, "pink_lt": 1.5, "cyan": 1.2, "gold": 0.35, "green": 0.6}

def srgb_to_lin(c):
    c = c / 255
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4

_mats = {}
def mat(name):
    """One material per palette color (one draw call per color in Unity too)."""
    if name in _mats:
        return _mats[name]
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    rgb = tuple(srgb_to_lin(v) for v in PAL[name]) + (1,)
    b.inputs["Base Color"].default_value = rgb
    b.inputs["Roughness"].default_value = 0.5
    if name in EMISSIVE:
        b.inputs["Emission Color"].default_value = rgb
        b.inputs["Emission Strength"].default_value = EMISSIVE[name]
    _mats[name] = m
    return m

_parent = [None]
PART = ["Body"]    # moving part the next boxes belong to (only characters use others: legs and hands)
BEVEL_SEGMENTS = [2]  # exports drop to 1 to save triangles on mobile
def box(x0, y0, z0, x1, y1, z1, color, bevel=True):
    """Axis-aligned box in voxel coords (x right, y back(+)/front(-), z up), parented to the current group."""
    bpy.ops.mesh.primitive_cube_add(size=1, location=((x0 + x1) / 2 * V, (y0 + y1) / 2 * V, (z0 + z1) / 2 * V))
    o = bpy.context.active_object
    o.scale = ((x1 - x0) * V, (y1 - y0) * V, (z1 - z0) * V)
    bpy.ops.object.transform_apply(scale=True)
    o.data.materials.append(mat(color))
    if bevel:  # tiny bevel = toy look instead of hard programmer cubes
        bv = o.modifiers.new("bevel", "BEVEL"); bv.width = 0.012; bv.segments = BEVEL_SEGMENTS[0]
    o.parent = _parent[0]; o["part"] = PART[0]
    return o

def group(name, loc=(0, 0, 0), rot_z=0, scale=1.0):
    """Empty used as a pivot; boxes created after this call are parented to it."""
    e = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(e)
    e.location = loc; e.rotation_euler = (0, 0, math.radians(rot_z)); e.scale = (scale,) * 3
    _parent[0] = e
    return e

# ---------------------------------------------------------------- runners
# Shared body: 8 wide x 4 deep, ~10 tall below the head. Running pose: one leg/arm forward.
def body(shirt, pants, shoes, skin, accent):
    box(-3, -1.5, 0, -0.5, 1.5, 1.2, shoes); box(0.5, -3.5, 0.4, 3, -0.5, 1.6, shoes)    # shoes (right foot forward)
    box(-2.8, -1, 1.2, -0.7, 1.2, 5, pants); box(0.7, -2.8, 1.6, 2.8, -0.6, 5, pants)    # legs
    box(-3.2, -1.6, 5, 3.2, 1.6, 10, shirt)                                               # torso
    box(-3.2, -1.7, 7.2, 3.2, -1.5, 7.8, accent, False)                                   # chest stripe
    box(-4.8, -3.2, 6.2, -3.2, -0.8, 9.6, shirt); box(-4.8, -3.6, 5.6, -3.2, -2.2, 6.6, skin)  # left arm fwd
    box(3.2, 0.6, 6.2, 4.8, 3, 9.6, shirt); box(3.2, 2.2, 5.6, 4.8, 3.6, 6.6, skin)            # right arm back

def head_cabinet():
    """'Cabi': mini Ready mascot head (marquee + screen face). Hero runner."""
    box(-4, -3, 10, 4, 3, 17, "navy")
    box(-3.2, -3.25, 11, 3.2, -2.9, 16, "screen", False)
    box(-2.8, -3.35, 13.6, -0.4, -3.1, 15, "lime", False); box(0.4, -3.35, 13.6, 2.8, -3.1, 15, "lime", False)
    box(-1.4, -3.35, 11.8, 1.6, -3.1, 12.3, "green", False)
    box(-4.4, -3.4, 17, 4.4, 3.4, 19, "pink"); box(-3.6, -3.6, 17.5, 3.6, -3.3, 18.5, "pink_lt", False)

def head_cassette():
    """'Casete': head is a tape cassette with two reels for eyes."""
    box(-4.5, -2, 10, 4.5, 2, 16, "cyan")
    box(-3.6, -2.2, 12, 3.6, -1.9, 15.2, "white", False)
    for cx in (-1.8, 1.8):
        box(cx - 1, -2.4, 12.8, cx + 1, -2.1, 14.8, "black", False); box(cx - 0.35, -2.5, 13.45, cx + 0.35, -2.3, 14.15, "yellow", False)
    box(-2.4, -2.2, 10.6, 2.4, -1.9, 11.6, "navy", False)
    box(-4.5, -2.1, 15.4, 4.5, 2.1, 16, "coral", False)

def head_crt():
    """'Tele': chunky CRT TV head; the screen shows a pixel smile."""
    box(-4.2, -2.6, 10, 4.2, 3.6, 17, "grey")
    box(-3.4, -2.9, 11, 2.2, -2.5, 16, "screen", False)
    box(-2.4, -3, 14, -1.4, -2.8, 15, "green", False); box(0.2, -3, 14, 1.2, -2.8, 15, "green", False)
    box(-2.4, -3, 12, 1.2, -2.8, 12.6, "green", False); box(-2.8, -3, 12.6, -2.2, -2.8, 13.2, "green", False); box(1, -3, 12.6, 1.6, -2.8, 13.2, "green", False)
    box(2.6, -2.8, 14.6, 3.6, -2.5, 15.6, "red", False); box(2.6, -2.8, 12.6, 3.6, -2.5, 13.6, "yellow", False)
    box(-2, 0, 17, -1.6, 0.4, 20, "black", False); box(1.6, 0, 17, 2, 0.4, 19.4, "black", False)   # antenna

def head_cart():
    """'Cartucho': generic game-cartridge head (original shape, no brand), grip ridges on top."""
    box(-3.8, -2, 10, 3.8, 2, 18, "red")
    box(-3, -2.2, 11, 3, -1.9, 15.5, "yellow", False)
    box(-2, -2.3, 13.2, -0.8, -2.1, 14.4, "navy", False); box(0.8, -2.3, 13.2, 2, -2.1, 14.4, "navy", False)
    box(-1, -2.3, 11.8, 1, -2.1, 12.2, "navy", False)
    for z in (16.2, 17.0):
        box(-3.8, -2.2, z, 3.8, 2.2, z + 0.4, "coral", False)

def head_joy():
    """'Joy': arcade-joystick head (red ball = head, eyes on the ball, black stick neck, grey base)."""
    box(-3.5, -3, 10, 3.5, 3, 11.5, "grey"); box(-0.8, -0.8, 11.5, 0.8, 0.8, 13, "black", False)
    box(-3.5, -3.5, 13, 3.5, 3.5, 19, "red")
    box(-2.2, -3.75, 15.6, -0.6, -3.45, 17.2, "white", False); box(0.6, -3.75, 15.6, 2.2, -3.45, 17.2, "white", False)
    box(-1.8, -3.85, 15.8, -1, -3.6, 16.6, "navy", False); box(1, -3.85, 15.8, 1.8, -3.6, 16.6, "navy", False)
    box(-2.5, -3.7, 17.8, -1, -3.4, 18.4, "pink_lt", False)  # shine pixel
    box(-2.8, -3.3, 10.4, -1.6, -3.05, 11.2, "yellow", False); box(1.6, -3.3, 10.4, 2.8, -3.05, 11.2, "cyan", False)

def head_floppy():
    """'Disquete': generic floppy-disk head (shutter + label face), no brand marks."""
    box(-4, -1.2, 10, 4, 1.2, 18, "blue")
    box(-2, -1.4, 15.2, 2.4, -1.1, 18, "grey", False); box(0.6, -1.5, 15.8, 1.6, -1.3, 17.4, "blue", False)
    box(-3.2, -1.4, 10.6, 3.2, -1.1, 14.4, "white", False)
    box(-2, -1.5, 12.6, -0.8, -1.3, 13.8, "navy", False); box(0.8, -1.5, 12.6, 2, -1.3, 13.8, "navy", False)
    box(-1, -1.5, 11.2, 1, -1.3, 11.7, "coral", False)

def head_radio():
    """'Radio': boombox head; the two speakers are the eyes, handle on top."""
    box(-5, -2, 10, 5, 2, 16, "pink")
    for cx in (-2.7, 2.7):
        box(cx - 1.8, -2.2, 11, cx + 1.8, -1.9, 14.6, "black", False); box(cx - 0.8, -2.35, 12, cx + 0.8, -2.1, 13.6, "lavender", False)
    box(-0.8, -2.2, 13.6, 0.8, -1.9, 15.4, "cyan", False)
    box(-3.5, -0.4, 16, -2.9, 0.4, 18, "grey", False); box(2.9, -0.4, 16, 3.5, 0.4, 18, "grey", False); box(-3.5, -0.4, 17.4, 3.5, 0.4, 18, "grey", False)

def head_king():
    """'Rey': Cabi wearing the gold Royale crown (top-tier unlock)."""
    head_cabinet()
    for x in range(-3, 4):
        box(x - 0.5, -2, 19, x + 0.5, 2, 20.5, "gold", False)
    for x in (-3, 0, 3):
        box(x - 0.8, -0.8, 20.5, x + 0.8, 0.8, 22.5, "gold", False)
    box(-0.6, -2.2, 19.3, 0.6, -2, 20.2, "red", False)

RUNNERS = {  # name: (head builder, shirt, pants, shoes, skin, accent)
    "cabi": (head_cabinet, "blue", "navy", "white", "white", "yellow"),
    "casete": (head_cassette, "coral", "indigo", "yellow", "skin", "cyan"),
    "tele": (head_crt, "indigo", "black", "lime", "skin_dk", "lime"),
    "cartucho": (head_cart, "yellow", "navy", "pink", "skin", "red"),
    "joy": (head_joy, "green", "indigo", "red", "skin_dk", "white"),
    "disquete": (head_floppy, "white", "blue", "coral", "skin", "blue"),
    "radio": (head_radio, "cyan", "navy", "pink", "skin_dk", "yellow"),
    "rey": (head_king, "gold", "navy", "red", "white", "pink"),
}

def runner(name, loc, rot_z=0, scale=1.0, colors=None):
    """colors: optional (shirt, pants, shoes, skin, accent) override for palette variants of a design."""
    head, shirt, pants, shoes, skin, accent = RUNNERS[name]
    if colors:
        shirt, pants, shoes, skin, accent = colors
    g = group("chr_" + name, loc, rot_z, scale)
    body(shirt, pants, shoes, skin, accent); head()
    return g

# ---------------------------------------------------------------- track, decor, pickups
def sparkle(y0, y1, color, s=1.0):
    """Ready's 4-point sparkle as tapered voxel bars (long thin arms + fat core), on the XZ plane."""
    for (hw, hh) in ((0.5, 3), (3, 0.5), (1, 1.6), (1.6, 1)):
        box(-hw * s, y0, -hh * s, hw * s, y1, hh * s, color, False)

def coin(loc):
    """Gold voxel coin with the 4-point Ready sparkle embossed (pickup)."""
    g = group("coin", loc, 25)
    for (x0, z0, x1, z1) in ((-2, -3, 2, 3), (-3, -2, 3, 2)):
        box(x0, -0.5, z0, x1, 0.5, z1, "gold")
    sparkle(-0.75, 0.75, "white", 0.7)
    return g

def palm(loc, leaf, scale=1.0):
    """Voxel palm (Costa Rica touch): leaning segmented trunk, 6 fronds stepping down, gold coconuts."""
    group("palm", loc, 0, scale)
    for i in range(8):
        box(-1 + i * 0.3, -1, i * 2, 1 + i * 0.3, 1, i * 2 + 2, "trunk" if i % 2 else "indigo")
    cx, cz = 2.4, 16
    box(cx - 1.5, -1.5, cz, cx + 1.5, 1.5, cz + 1.5, leaf)
    for ang in range(0, 360, 60):
        dx, dy = math.cos(math.radians(ang)), math.sin(math.radians(ang))
        for step in range(1, 4):  # each frond: 3 voxels outward, dropping 1 per step (pixel droop)
            x, y, z = cx + dx * step * 2.2, dy * step * 2.2, cz + 0.5 - step * 0.9
            box(x - 1.2, y - 1.2, z, x + 1.2, y + 1.2, z + 1, leaf)
    for (ox, oy) in ((0.8, 0.8), (-0.8, 0.6)):
        box(cx + ox - 0.6, oy - 0.6, cz - 1.4, cx + ox + 0.6, oy + 0.6, cz - 0.2, "gold")

def tree(loc, leaf, scale=1.0):
    """Neon voxel tree: stepped 3-tier pixel canopy (reads as a tree from the steep game camera)."""
    group("tree", loc, 0, scale)
    box(-1, -1, 0, 1, 1, 7, "trunk")
    box(-4, -4, 6, 4, 4, 9, leaf); box(-5, -3, 7, 5, 3, 8.5, leaf); box(-3, -5, 7, 3, 5, 8.5, leaf)
    box(-3, -3, 9, 3, 3, 11, leaf); box(-1.5, -1.5, 11, 1.5, 1.5, 12.5, leaf)
    box(-4.2, -2, 7, -3.8, 0, 8.5, "white", False); box(-3.2, -1.5, 9.5, -2.8, 0, 10.5, "white", False)

def cabinet_decor(loc, rot, top):
    """Small arcade cabinet by the road: the city of a retro store."""
    group("arcade", loc, rot)
    box(-3, -3, 0, 3, 3, 12, "navy"); box(-2.4, -3.3, 6, 2.4, -2.9, 10, "screen", False)
    box(-1.6, -3.4, 7.4, 1.6, -3.2, 9, top, False)
    box(-3, -5, 5, 3, 3, 6, "grey"); box(-3.4, -3.4, 12, 3.4, 3.4, 14, top)

def crate(loc):
    """Obstacle: Ready shipping crate (indigo with yellow frame and a sparkle)."""
    group("obs_crate", loc)
    box(-5, -5, 0, 5, 5, 10, "indigo")
    for (x0, z0, x1, z1) in ((-5.2, 0, 5.2, 1), (-5.2, 9, 5.2, 10), (-5.2, 0, -4.2, 10), (4.2, 0, 5.2, 10)):
        box(x0, -5.2, z0, x1, 5.2, z1, "yellow", False)
    e = group("crate_sparkle", (loc[0], loc[1], loc[2] + 5 * V)); e.parent = None
    sparkle(-5.4, -5.1, "lime", 1.2)

def barrier(loc):
    """Obstacle: striped barrier (coral / white) on navy feet."""
    group("obs_barrier", loc)
    for x in (-6, 5):
        box(x, -1, 0, x + 1, 1, 7, "navy")
    for i in range(6):
        box(-7 + i * 2.33, -0.6, 4, -4.67 + i * 2.33, 0.6, 7, "coral" if i % 2 == 0 else "white", False)

def cone(loc):
    """Obstacle: chunky stacked-voxel cone."""
    group("obs_cone", loc)
    box(-3, -3, 0, 3, 3, 1, "navy")
    for i, (w, c) in enumerate(((2.2, "coral"), (1.7, "white"), (1.3, "coral"), (0.8, "white"), (0.5, "coral"))):
        box(-w, -w, 1 + i * 1.4, w, w, 2.4 + i * 1.4, c, False)

def lag_zone(loc):
    """Power-up 'LAG' (replaces the old Mud debuff, same gameplay: slows the rival who runs over it).
    Redesigned from scratch (Alejandro, 2026-12-17): a glitched pixel patch on the track, caution border,
    and a floating hourglass so 'you will slow down' reads at a glance. 22x22 voxels footprint."""
    group("powerup_lag", loc)
    # Glitch floor: deterministic pixel noise in cool colors (cyan glows, so the patch pops on the navy track).
    cols = ["cyan", "indigo", "lavender", "navy", "cyan", "indigo", "pink_lt"]
    for ix in range(-5, 5):
        for iy in range(-5, 5):
            c = cols[(ix * 7 + iy * 13 + ix * iy) % len(cols)]
            box(ix * 2, iy * 2, 0, ix * 2 + 2, iy * 2 + 2, 0.4 if c != "cyan" else 0.6, c, False)
    # Scanline stripes across the patch (CRT interference).
    for iy in (-7, -1, 5):
        box(-10, iy, 0.6, 10, iy + 0.5, 0.8, "white", False)
    # Caution border: yellow/black blocks.
    for i in range(-11, 11):
        c = "yellow" if i % 2 == 0 else "black"
        box(i, -11, 0, i + 1, -10, 1, c, False); box(i, 10, 0, i + 1, 11, 1, c, False)
        box(-11, i, 0, -10, i + 1, 1, c, False); box(10, i, 0, 11, i + 1, 1, c, False)
    # Floating hourglass hologram, low and small: in game the patch is ~4 m wide, so a big sign would hide the lane.
    k, z0 = 0.6, 2.5          # k = hourglass scale vs. the patch voxels
    def hb(x0, y0, za, x1, y1, zb, c, bev=True):
        box(x0 * k, y0 * k, z0 + za * k, x1 * k, y1 * k, z0 + zb * k, c, bev)
    hb(-4, -4, 0, 4, 4, 1.2, "gold"); hb(-4, -4, 10.8, 4, 4, 12, "gold")
    for (x, y) in ((-3.6, -3.6), (2.8, -3.6), (-3.6, 2.8), (2.8, 2.8)):
        hb(x, y, 1.2, x + 0.8, y + 0.8, 10.8, "gold_dk", False)
    for i, w in enumerate((2.6, 2.0, 1.4, 0.8, 0.5)):                              # bottom bulb: sand piled up
        hb(-w, -w, 1.2 + i * 0.9, w, w, 2.1 + i * 0.9, "cyan" if i < 3 else "lavender", False)
    for i, w in enumerate((0.5, 0.8, 1.4, 2.0, 2.6)):                              # top bulb: almost empty
        hb(-w, -w, 6.3 + i * 0.9, w, w, 7.2 + i * 0.9, "lavender" if i < 4 else "cyan", False)
    hb(-0.25, -0.25, 5.2, 0.25, 0.25, 6.3, "cyan", False)                          # falling grain

def track(length_tiles, x_center):
    """One lane strip: navy tiles with lavender joints and glowing lime curbs."""
    group("track", (x_center * V, 0, 0))
    for i in range(length_tiles):
        y = i * 10
        box(-9.6, y + 0.2, -1, 9.6, y + 9.8, 0, "navy", False)
        box(-9.6, y + 9.8, -1, 9.6, y + 10.2, -0.05, "lavender", False)
    box(-10.4, 0, -1, -9.6, length_tiles * 10, 0.3, "lime", False)
    box(9.6, 0, -1, 10.4, length_tiles * 10, 0.3, "lime", False)

def ground(w, d, y0=-40):
    """Dark void ground with an indigo checker = retro grid floor."""
    group("ground")
    box(-w, y0, -1.5, w, d, -1, "void", False)
    for gx in range(-w, w, 20):
        for gy in range(y0, d, 20):
            if (gx // 20 + gy // 20) % 2 == 0:
                box(gx, gy, -1.05, gx + 20, gy + 20, -0.95, "indigo", False)


def reset():
    """Empty scene and clear builder state (call before building each scene/asset)."""
    bpy.ops.wm.read_factory_settings(use_empty=True)
    _mats.clear(); _parent[0] = None
