"""Ready Gamer skins: the Ready Games mascot (arcade-cabinet robot) as a full-body runner, in many themes.

Why: Alejandro (2026-12-17) wants lots of DIFFERENT characters, all being the Ready mascot in
themed versions (e.g. with a swim ring). Each skin is a complete character mesh, not an equippable
item: costume parts are baked into the same mesh. Built with ready_voxkit.box (1 voxel = 0.1 m,
front = -Y). Add a skin = add an entry to SKINS (colors + optional face + optional extras).
"""
from ready_voxkit import box, PART

BASE = {  # classic mascot colors (store.readygamescr.com art)
    "cab": "blue", "upper": "navy", "marquee": "pink", "strip": "pink_lt", "panel": "grey", "door": "yellow",
    "eyes": "lime", "mouth": "green", "glove": "white", "cuff": "navy", "leg": "navy", "shoe": "white", "stick": "red",
}

# ------------------------------------------------------------------ faces (drawn on the screen, y ~ -3.8)
def face_default(c):
    box(-4.2, -3.95, 16, -0.8, -3.7, 17.8, c["eyes"], False); box(0.8, -3.95, 16, 4.2, -3.7, 17.8, c["eyes"], False)
    box(-0.8, -3.95, 17.2, 0.8, -3.7, 17.6, c["mouth"], False)
    box(-2, -3.95, 14.3, 1.6, -3.7, 14.8, c["mouth"], False); box(1.6, -3.95, 14.8, 2.4, -3.7, 15.3, c["mouth"], False)

def face_round(c):
    """Big friendly pixel eyes (no shades)."""
    for cx in (-2.4, 2.4):
        box(cx - 1.2, -3.95, 15.6, cx + 1.2, -3.7, 18, c["eyes"], False); box(cx - 0.4, -4.05, 16.6, cx + 0.4, -3.8, 17.4, "white", False)
    box(-1.6, -3.95, 14.2, 1.6, -3.7, 14.7, c["mouth"], False)

def face_slit(c):
    """Ninja: thin angry eye slit."""
    box(-4.4, -3.95, 16.4, -0.6, -3.7, 17, c["eyes"], False); box(0.6, -3.95, 16.4, 4.4, -3.7, 17, c["eyes"], False)
    box(-4.4, -3.95, 17, -3.4, -3.7, 17.4, c["eyes"], False); box(3.4, -3.95, 17, 4.4, -3.7, 17.4, c["eyes"], False)

def face_patch(c):
    """Pirate: eye patch + grin."""
    box(-4.2, -3.95, 15.8, -0.8, -3.7, 18, "black", False); box(-6, -3.95, 18.2, 6, -3.7, 18.6, "black", False)
    box(1, -3.95, 16, 3.8, -3.7, 17.8, c["eyes"], False)
    box(-2.4, -3.95, 14.2, 2.4, -3.7, 14.7, c["mouth"], False); box(1.4, -4.0, 14.2, 2, -3.8, 14.7, "gold", False)

def face_x(c):
    """Zombie: X eyes + wobbly mouth."""
    for cx in (-2.5, 2.5):
        for dz in (0, 1, 2):
            box(cx - 1.4 + dz * 0.9, -3.95, 15.8 + dz * 0.7, cx - 0.6 + dz * 0.9, -3.7, 16.4 + dz * 0.7, c["eyes"], False)
            box(cx + 0.6 - dz * 0.9, -3.95, 15.8 + dz * 0.7, cx + 1.4 - dz * 0.9, -3.7, 16.4 + dz * 0.7, c["eyes"], False)
    for i, dz in enumerate((0, 0.4, 0, 0.4)):
        box(-2 + i, -3.95, 14 + dz, -1 + i, -3.7, 14.5 + dz, c["mouth"], False)

def face_happy(c):
    """Closed happy eyes (^ ^) + open smile."""
    for cx in (-2.5, 2.5):
        box(cx - 1.4, -3.95, 16.4, cx - 0.4, -3.7, 17, c["eyes"], False); box(cx - 0.5, -3.95, 17, cx + 0.5, -3.7, 17.6, c["eyes"], False)
        box(cx + 0.4, -3.95, 16.4, cx + 1.4, -3.7, 17, c["eyes"], False)
    box(-2, -3.95, 14, 2, -3.7, 15, c["mouth"], False)

# ------------------------------------------------------------------ the full-body mascot runner
# Moving parts and where each one turns (voxels: hip, shoulder). RunnerAnimation.cs in Unity poses them,
# so the mesh itself stands straight: a running pose baked in here would be added to the animation.
PIVOTS = {"Body": (0, 0, 7), "LegLeft": (-2.6, 0, 4.6), "LegRight": (2.6, 0, 4.6),
          "HandLeft": (-8.6, 0, 14.6), "HandRight": (8.6, 0, 14.6)}

def limb(part, *boxes):
    PART[0] = part
    for b in boxes:
        box(*b)
    PART[0] = "Body"

def ready_gamer(c, face=face_default, extras=()):
    """~22 voxels tall: legs, lower cabinet with doors, control panel, screen face, marquee, white gloves."""
    # legs + shoes (leg goes up into the cabinet: no gap when it swings)
    for part, s in (("LegLeft", -1), ("LegRight", 1)):
        limb(part, (s * 2.6 - 1.4, -1.5, 1, s * 2.6 + 1.4, 1.5, 5.4, c["leg"]), (s * 2.6 - 1.8, -2.6, 0, s * 2.6 + 1.8, 1.6, 1.4, c["shoe"]))
    # lower cabinet + doors
    box(-6, -4, 4, 6, 4, 11, c["cab"])
    for cx in (-3, 3):
        box(cx - 2.5, -4.3, 5, cx + 2.5, -4, 10.2, c["door"], False)
        box(cx - 1.8, -4.45, 5.7, cx + 1.8, -4.2, 9.5, c["cab"], False)
        box(cx - 0.4, -4.6, 7, cx + 0.4, -4.35, 8.4, "white", False)
    # control panel, joystick, buttons
    box(-6.6, -6.6, 11, 6.6, 4, 12.6, c["panel"])
    box(-4.6, -5.6, 12.6, -3.8, -4.8, 14, "black", False); box(-5.3, -6.3, 14, -3.1, -4.1, 15.6, c["stick"])
    for i, col in enumerate(("yellow", "red", "cyan", "green")):
        box(-1.5 + i * 2, -6.2, 12.6, -0.3 + i * 2, -5, 13.1, col, False)
    # upper cabinet + screen face
    box(-6, -3.5, 12.6, 6, 4, 19.5, c["upper"])
    box(-5, -3.8, 13.4, 5, -3.4, 19, "screen", False)
    face(c)
    # marquee with light strip
    box(-6.5, -4, 19.5, 6.5, 4.5, 22, c["marquee"]); box(-5.5, -4.25, 20.1, 5.5, -3.95, 21.4, c["strip"], False)
    # gloves with cuffs, hanging at the sides
    for part, s in (("HandLeft", -1), ("HandRight", 1)):
        limb(part, (s * 8.6 - 1.5, -1.8, 8.2, s * 8.6 + 1.5, 1.8, 11.6, c["glove"]), (s * 8.6 - 1.2, -1.4, 11.6, s * 8.6 + 1.2, 1.4, 13.2, c["cuff"]))
    for e in extras:
        e(c)

# ------------------------------------------------------------------ costume parts (baked into the skin)
def swim_ring(c):
    """Inflatable swim ring around the waist, pink/white segments."""
    segs = [(-8, -6, -6, 6), (6, -6, 8, 6), (-6, -6, 6, -4.2), (-6, 4.2, 6, 6)]
    for i, (x0, y0, x1, y1) in enumerate(segs):
        box(x0, y0, 6, x1, y1, 8.4, "pink" if i % 2 == 0 else "white")
    box(-2, -6.2, 6.2, 2, -5.9, 8.2, "white", False); box(-8.2, -1.5, 6.2, -7.9, 1.5, 8.2, "pink_lt", False)

def snorkel(c):
    box(-5.6, -4.1, 15.4, 5.6, -3.85, 18.6, "cyan", False)           # mask frame
    box(5.6, -1, 16, 6.4, 0, 23.5, "yellow"); box(5.6, -1, 23.5, 7.4, 0, 24.3, "yellow")

def astronaut(c):
    """Space helmet: stepped white dome over the marquee, cyan visor ring around the screen, ear pods,
    antenna with a red light, chest control box and a big air tank on the back."""
    for i, (w, d) in enumerate(((7, 5.2), (6, 4.6), (4.6, 3.6), (2.8, 2.4))):      # dome, voxel-rounded
        box(-w, -d + 0.4, 22 + i * 1.3, w, d + 0.4, 23.3 + i * 1.3, "white")
    box(-0.4, 0, 27.2, 0.4, 0.8, 29.4, "grey", False); box(-0.9, -0.5, 29.4, 0.9, 1.3, 30.6, "red", False)
    for (x0, z0, x1, z1) in ((-5.6, 18.9, 5.6, 19.6), (-5.6, 12.9, 5.6, 13.5), (-5.6, 12.9, -5, 19.6), (5, 12.9, 5.6, 19.6)):
        box(x0, -4.15, z0, x1, -3.85, z1, "cyan", False)                          # visor ring
    for x0, x1 in ((-7.4, -6), (6, 7.4)):
        box(x0, -2, 14.5, x1, 2, 18.5, "white"); box(x0 + (0 if x0 < 0 else 0.6), -1, 15.5, x1 - (0.6 if x0 < 0 else 0), 1, 17.5, "cyan", False)
    box(-2.5, -4.6, 7.2, 2.5, -4.25, 9.6, "grey", False)                          # chest control box
    for i, col in enumerate(("red", "yellow", "green")):
        box(-1.9 + i * 1.4, -4.75, 8, -1.1 + i * 1.4, -4.55, 8.8, col, False)
    box(-4.5, 4, 5, 4.5, 7.5, 17, "grey"); box(-3.5, 7.5, 6, -0.5, 8.2, 16, "white"); box(0.5, 7.5, 6, 3.5, 8.2, 16, "white")
    box(-1, 7.5, 17, 1, 9, 18, "red")                                             # tank valve

def ninja_band(c):
    box(-6.6, -4.2, 18.6, 6.6, 4.7, 19.6, "red"); box(-2, 4.5, 17.4, -0.6, 7, 18.4, "red"); box(0.6, 4.5, 16.6, 2, 7.4, 17.6, "red")

def pirate_hat(c):
    box(-7.5, -5, 22, 7.5, 5.5, 23, "black"); box(-5, -3, 23, 5, 3.5, 26, "black")
    box(-1, -3.25, 23.8, 1, -3, 25.4, "white", False); box(5.8, -1, 15, 6.6, 0, 16, "gold", False)

def chef_hat(c):
    """Puffy toque (band + 3 puffs), curly moustache on the screen, red neckerchief on the panel."""
    box(-5.5, -4, 22, 5.5, 4.5, 24.2, "white"); box(-5.6, -4.1, 22.2, 5.6, 4.6, 22.8, "grey", False)
    box(-6.8, -5, 24.2, 6.8, 5.5, 27.5, "white")
    for x in (-4.2, 0, 4.2):
        box(x - 2.6, -4, 27.5, x + 2.6, 4.5, 29.6 if x == 0 else 28.8, "white")
    box(-2.6, -4.1, 15.1, 2.6, -3.8, 15.8, "black", False)                       # moustache (in front of the mouth)
    box(-3.4, -4.1, 15.8, -2.4, -3.8, 16.4, "black", False); box(2.4, -4.1, 15.8, 3.4, -3.8, 16.4, "black", False)
    box(-2.6, -6.9, 10.2, 2.6, -6.4, 11.2, "red", False); box(-1, -7.1, 8.6, 1, -6.6, 10.4, "red", False)

def cowboy_hat(c):
    box(-8.5, -6, 22, 8.5, 6.5, 22.8, "gold"); box(-5, -3.5, 22.8, 5, 4, 26, "gold"); box(-5.1, -3.6, 23, 5.1, 4.1, 23.8, "coral")
    box(-1.5, -6.6, 11.6, 1.5, -6.3, 12.6, "coral", False)   # bandana knot on the panel

def firefighter(c):
    box(-7, -6, 22, 7, 5.5, 23, "yellow"); box(-5.5, -4, 23, 5.5, 4.5, 26, "yellow"); box(-1, -4.3, 23.5, 1, -4, 25.5, "red", False)

def king(c):
    for x in range(-5, 6):
        box(x - 0.5, -3, 22, x + 0.5, 3.5, 23.8, "gold", False)
    for x in (-5, 0, 5):
        box(x - 1, -1, 23.8, x + 1, 1.5, 26.5, "gold", False)
    box(-0.8, -3.3, 22.4, 0.8, -3, 23.4, "red", False)
    box(-6.5, 4, 4, 6.5, 5.5, 19.5, "red")                     # cape down the back

def ghost_sheet(c):
    box(-7, -4.6, 3, 7, 5, 23, "white")                         # sheet over everything but the face
    # Face sits on the sheet (in front of it), not on the hidden screen.
    for cx in (-2.4, 2.4):
        box(cx - 1.3, -4.85, 15.4, cx + 1.3, -4.55, 18.2, "black", False)
    box(-1.4, -4.85, 13.6, 1.4, -4.55, 14.6, "black", False)
    for x in (-6, -2, 2, 6):
        box(x - 1, -4.6, 2, x + 1, 5, 3, "white")

def hero_cape(c):
    box(-6.5, 4, 3, 6.5, 6, 21, "pink"); box(-5.4, -4.1, 16.8, 5.4, -3.85, 18.4, "pink", False)
    box(-1.5, -4.5, 6.5, 1.5, -4.2, 9.5, "yellow", False)      # chest emblem

def wizard_hat(c):
    box(-7.5, -5, 22, 7.5, 5.5, 23, "indigo")
    for i, w in enumerate((5, 4, 3, 2, 1.2)):
        box(-w + i * 0.4, -w * 0.7, 23 + i * 1.6, w + i * 0.4, w * 0.7 + 0.5, 24.6 + i * 1.6, "indigo")
    box(-2, -3.9, 24, -1, -3.6, 25, "yellow", False); box(1.4, -3.3, 26, 2.2, -3, 26.8, "yellow", False)
    box(-3, -4.4, 4, 3, -4.1, 11, "white", False)               # long white beard over the doors

def santa_hat(c):
    box(-7, -5, 22, 7, 5.5, 23.4, "white"); box(-5.5, -3.8, 23.4, 5.5, 4.2, 26, "red")
    box(-1, -2, 26, 4, 3, 28, "red"); box(4, -1, 26.5, 6, 1, 28.5, "white")

def football_cr(c):
    """Costa Rica jersey: red cabinet, white panel stripe, blue shorts, number 10."""
    box(-6.1, -4.35, 7, 6.1, 4.1, 8, "white", False)
    box(-1.6, -4.55, 8.4, -1, -4.3, 10.4, "white", False)
    for (x0, z0, x1, z1) in ((0, 8.4, 1.8, 8.8), (0, 10, 1.8, 10.4), (0, 8.4, 0.4, 10.4), (1.4, 8.4, 1.8, 10.4)):
        box(x0, -4.55, z0, x1, -4.3, z1, "white", False)
    limb("LegRight", (1.3, -5.4, 0, 3.9, -2.8, 2.6, "white"), (2, -5.55, 0.7, 3.2, -5.3, 1.9, "black", False))   # ball at the foot

def dino(c):
    for i, z in enumerate((21, 18, 15, 12, 9, 6)):
        box(-1, 4, z, 1, 5.5 + (i % 2), z + 2, "lime")          # back spikes
    box(-1.5, 4, 2, 1.5, 9, 4, c["cab"]); box(-1, 9, 2, 1, 11, 3.2, c["cab"])  # tail

def aviator(c):
    box(-6.6, -4.2, 21.8, 6.6, 4.7, 23.6, "coral")
    for cx in (-2.5, 2.5):
        box(cx - 1.8, -4.2, 15.6, cx + 1.8, -3.9, 18.4, "gold", False); box(cx - 1.2, -4.3, 16.2, cx + 1.2, -4.0, 17.8, "cyan", False)
    box(-6.6, -6.8, 10.6, 6.6, -6.4, 11.4, "white", False); box(5, -6.8, 8, 7, -6.4, 11, "white", False)  # scarf

def detective(c):
    """Fedora + trench coat: two coat flaps cover the cabinet doors, gold buttons, belt, raised collar,
    and a bushy moustache on the screen."""
    box(-8, -6, 22, 8, 6.5, 22.8, "trunk"); box(-5.5, -3.5, 22.8, 5.5, 4, 25.8, "trunk"); box(-5.6, -3.6, 23, 5.6, 4.1, 23.9, "black")
    box(-1, -3.7, 25.2, 1, 4.2, 25.8, "trunk")                                    # fedora crease
    for x0, x1 in ((-6.3, -0.2), (0.2, 6.3)):
        box(x0, -4.7, 3.4, x1, 4.3, 11, "gold_dk")                               # coat flaps
    box(-6.4, -4.9, 6.8, 6.4, 4.4, 7.6, "trunk")                                  # belt
    box(-0.6, -5.05, 6.8, 0.6, -4.85, 7.6, "gold", False)
    for z in (9.2, 5):
        for x in (-1.2, 1.2):
            box(x - 0.4, -4.9, z, x + 0.4, -4.7, z + 0.8, "trunk", False)
    for s_ in (-1, 1):                                                          # collar flaps by the panel
        box(s_ * 6.8 - 1.2, -5, 10.4, s_ * 6.8 + 1.2, -2, 13.4, "gold_dk")
    box(-3, -4.1, 14.6, 3, -3.8, 15.4, "grey", False)                          # moustache (in front of the mouth)
    box(-3.6, -4.1, 14.2, -2.6, -3.8, 14.8, "grey", False); box(2.6, -4.1, 14.2, 3.6, -3.8, 14.8, "grey", False)

def pumpkin(c):
    box(-6.8, -4.6, 19.2, 6.8, 5, 23, "coral"); box(-1, -1, 23, 1, 1, 25, "green")
    for (x0, x1) in ((-5, -2), (2, 5)):
        box(x0, -4.8, 21, x1, -4.55, 22.2, "yellow", False)

def neon_lines(c):
    for z in (4.2, 10.8, 19.3):
        box(-6.2, -4.35, z, 6.2, 4.2, z + 0.3, "lime", False)

def headphones(c):
    box(-6.8, -1, 14, -6, 2, 19, "black"); box(6, -1, 14, 6.8, 2, 19, "black")
    box(-6.8, -0.6, 22, 6.8, 1.6, 23, "pink"); box(-6.8, -0.6, 19, -6, 1.6, 22, "pink"); box(6, -0.6, 19, 6.8, 1.6, 22, "pink")

def skin(**over):
    return {**BASE, **over}

# name: (colors, face, extras)
SKINS = {
    "clasico":     (skin(), face_default, ()),
    "playa":       (skin(cab="cyan", upper="blue", marquee="yellow", strip="white", shoe="yellow"), face_round, (swim_ring, snorkel)),
    "astronauta":  (skin(cab="white", upper="grey", marquee="white", strip="cyan", door="coral", leg="white", cuff="coral", shoe="grey"), face_round, (astronaut,)),
    "ninja":       (skin(cab="black", upper="black", marquee="black", strip="red", door="indigo", leg="black", glove="black", cuff="red", shoe="black", eyes="red"), face_slit, (ninja_band,)),
    "pirata":      (skin(cab="trunk", upper="indigo", marquee="red", strip="white", door="gold", leg="black", shoe="black"), face_patch, (pirate_hat,)),
    "chef":        (skin(cab="white", upper="navy", marquee="grey", strip="coral", door="red", leg="black", cuff="red", shoe="black"), face_happy, (chef_hat,)),
    "vaquero":     (skin(cab="indigo", marquee="coral", door="gold", leg="blue", shoe="trunk", cuff="coral"), face_default, (cowboy_hat,)),
    "bombero":     (skin(cab="red", upper="red", marquee="yellow", strip="white", door="yellow", leg="black", shoe="black", glove="yellow"), face_round, (firefighter,)),
    "rey":         (skin(cab="gold", upper="indigo", marquee="red", door="white", cuff="red"), face_default, (king,)),
    "zombie":      (skin(cab="green", upper="trunk", marquee="grey_dk", strip="green", door="grey_dk", leg="indigo", glove="green", eyes="red", mouth="red"), face_x, ()),
    "fantasma":    (skin(eyes="black", mouth="black"), face_round, (ghost_sheet,)),
    "heroe":       (skin(cab="blue", upper="blue", marquee="red", strip="yellow", door="red", leg="red", shoe="red", cuff="yellow"), face_default, (hero_cape,)),
    "mago":        (skin(cab="indigo", upper="navy", marquee="indigo", strip="yellow", door="lavender", cuff="yellow"), face_happy, (wizard_hat,)),
    "navidad":     (skin(cab="red", upper="green", marquee="white", strip="red", door="white", leg="green", shoe="black", cuff="white"), face_happy, (santa_hat,)),
    "futbolista":  (skin(cab="red", upper="blue", marquee="white", strip="red", door="blue", leg="blue", shoe="black", cuff="red"), face_default, (football_cr,)),
    "dino":        (skin(cab="green", upper="green", marquee="lime", strip="yellow", door="lime", leg="green", glove="green", cuff="lime", shoe="green"), face_round, (dino,)),
    "dorado":      (skin(cab="gold", upper="gold_dk", marquee="gold", strip="white", door="white", leg="gold_dk", glove="gold", cuff="gold_dk", shoe="gold"), face_default, ()),
    "neon":        (skin(cab="void", upper="void", marquee="void", strip="lime", door="cyan", leg="void", glove="lime", cuff="pink", shoe="cyan", eyes="cyan", mouth="pink"), face_default, (neon_lines,)),
    "piloto":      (skin(cab="lavender", upper="indigo", marquee="coral", strip="white", door="gold", leg="trunk", shoe="trunk"), face_round, (aviator,)),
    "detective":   (skin(cab="gold_dk", upper="navy", marquee="trunk", strip="yellow", door="gold_dk", leg="black", shoe="black", glove="grey", cuff="trunk"), face_default, (detective,)),
    "calabaza":    (skin(cab="black", upper="indigo", marquee="coral", strip="yellow", door="coral", leg="black", glove="coral", eyes="yellow", mouth="yellow"), face_happy, (pumpkin,)),
    "dj":          (skin(cab="pink", upper="navy", marquee="cyan", strip="white", door="lime", leg="indigo", shoe="lime"), face_happy, (headphones,)),
}
