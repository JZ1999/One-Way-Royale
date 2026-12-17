"""Compose 3 Play Store icon variants (512x512, opaque) from Blender renders.

No text on purpose: Play icons are shown at 48 px where words are unreadable.
Usage: python -I compose_icons.py <renders_dir> <out_dir>
"""
import sys, os, math
from PIL import Image, ImageDraw, ImageFilter

R, OUT = sys.argv[1], sys.argv[2]
os.makedirs(OUT, exist_ok=True)
S = 1024  # work at 2x, downscale to 512 for clean edges

def gradient(c1, c2, radial=False):
    """Vertical or radial gradient background."""
    img = Image.new("RGB", (S, S))
    px = img.load()
    for y in range(S):
        for x in range(S):
            t = (math.hypot(x - S / 2, y - S * 0.42) / (S * 0.75)) if radial else y / S
            t = min(1, t)
            px[x, y] = tuple(int(a + (b - a) * t) for a, b in zip(c1, c2))
    return img.convert("RGBA")

def cutout(name, height):
    """Load a render, crop to its alpha box, scale to given height."""
    im = Image.open(os.path.join(R, name)).convert("RGBA")
    im = im.crop(im.getbbox())
    w = int(im.width * height / im.height)
    return im.resize((w, height), Image.LANCZOS)

def shadow(img, offset=(0, 18), blur=22, alpha=110):
    """Soft drop shadow so the character pops off the background."""
    a = img.split()[3].point(lambda v: v * alpha // 255)
    sh = Image.new("RGBA", img.size, (0, 0, 0, 0)); sh.putalpha(a)
    return sh.filter(ImageFilter.GaussianBlur(blur)), offset

def paste(bg, img, cx, bottom):
    sh, (ox, oy) = shadow(img)
    x, y = cx - img.width // 2, bottom - img.height
    bg.alpha_composite(sh, (x + ox, y + oy)); bg.alpha_composite(img, (x, y))

def voxel_crown(d, cx, top, cell):
    """Blocky gold crown that matches the voxel art (royale = last one standing)."""
    gold, dark, gem = (255, 205, 40), (200, 140, 20), (230, 40, 60)
    rows = ["X..X..X", "X..X..X", "XX.X.XX", "XXXXXXX", "XXXXXXX"]
    x0 = cx - len(rows[0]) * cell // 2
    for r, row in enumerate(rows):
        for c, ch in enumerate(row):
            if ch == "X":
                x, y = x0 + c * cell, top + r * cell
                d.rectangle([x, y, x + cell - 1, y + cell - 1], fill=gold)
                d.rectangle([x, y + cell * 3 // 4, x + cell - 1, y + cell - 1], fill=dark)
    gx = x0 + 3 * cell
    d.rectangle([gx, top + 3 * cell, gx + cell - 1, top + 4 * cell - 1], fill=gem)

def chevrons(d, cx, y, size, color, n=3):
    """Forward chevrons = 'one way'."""
    for i in range(n):
        yy = y - i * size * 0.55
        w = size
        d.polygon([(cx - w, yy), (cx, yy - w * 0.6), (cx + w, yy),
                   (cx + w, yy + w * 0.28), (cx, yy - w * 0.32), (cx - w, yy + w * 0.28)], fill=color)

def save(img, name):
    out = img.convert("RGB").resize((512, 512), Image.LANCZOS)  # RGB = opaque, as Play requires
    out.save(os.path.join(OUT, name))
    print("[ok]", name)

# A: hero + crown, brand blue/gold (keeps the colors of the current icon).
bg = gradient((90, 170, 255), (20, 60, 160), radial=True)
d = ImageDraw.Draw(bg)
d.ellipse([140, 170, 884, 914], fill=(255, 215, 80, 255))
d.ellipse([170, 200, 854, 884], fill=(40, 110, 220, 255))
hero = cutout("hero.png", 640)
paste(bg, hero, 520, 930)
voxel_crown(ImageDraw.Draw(bg), 455, 175, 42)
save(bg, "icon_A_corona.png")

# B: three runners on a one-way road, sunset palette.
bg = gradient((255, 150, 60), (150, 40, 140))
d = ImageDraw.Draw(bg)
d.polygon([(380, 420), (644, 420), (1024 + 200, 1024), (-200, 1024)], fill=(60, 55, 80, 255))
for i in range(6):  # dashed center line converging to horizon
    t0, t1 = i / 6, (i + 0.5) / 6
    y0, y1 = 420 + (604 * t0 ** 1.4), 420 + (604 * t1 ** 1.4)
    d.polygon([(508 - 4 - 30 * t0, y0), (516 + 4 + 30 * t0, y0), (516 + 4 + 30 * t1, y1), (508 - 4 - 30 * t1, y1)], fill=(255, 225, 90, 255))
chevrons(d, 512, 300, 120, (255, 240, 200, 255))
trio = cutout("trio.png", 560)
paste(bg, trio, 512, 960)
save(bg, "icon_B_carrera.png")

# C: single runner bursting through a big forward arrow, teal palette.
bg = gradient((40, 220, 190), (10, 90, 120), radial=True)
rays = Image.new("RGBA", (S, S), (0, 0, 0, 0)); rd = ImageDraw.Draw(rays)
for k in range(16):  # sun-ray burst, drawn on an overlay so alpha blends
    a0, a1 = k * math.tau / 16, (k + 0.5) * math.tau / 16
    rd.polygon([(512, 470), (512 + 900 * math.cos(a0), 470 + 900 * math.sin(a0)),
                (512 + 900 * math.cos(a1), 470 + 900 * math.sin(a1))], fill=(255, 255, 255, 45))
bg.alpha_composite(rays)
d = ImageDraw.Draw(bg)
# Big forward arrow tilted up-right behind the runner: reads as "one way" at 48 px.
arrow = Image.new("RGBA", (S, S), (0, 0, 0, 0)); ad = ImageDraw.Draw(arrow)
ad.polygon([(512, 40), (900, 400), (680, 400), (680, 980), (344, 980), (344, 400), (124, 400)], fill=(255, 210, 50, 255))
ad.polygon([(512, 40), (900, 400), (860, 400), (512, 80)], fill=(255, 240, 150, 255))
arrow = arrow.rotate(-28, resample=Image.BICUBIC, center=(512, 512))
bg.alpha_composite(arrow)
single = cutout("single.png", 620)
paste(bg, single, 512, 980)
save(bg, "icon_C_flecha.png")

# Contact sheet + 48 px legibility check.
names = ["icon_A_corona.png", "icon_B_carrera.png", "icon_C_flecha.png"]
sheet = Image.new("RGB", (3 * 532 + 20, 532 + 80), (245, 245, 245))
for i, n in enumerate(names):
    im = Image.open(os.path.join(OUT, n))
    sheet.paste(im, (20 + i * 532, 20))
    sheet.paste(im.resize((48, 48), Image.LANCZOS), (20 + i * 532, 545))
sheet.save(os.path.join(OUT, "variantes_sheet.png"))
print("[ok] sheet")
