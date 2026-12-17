"""OWR Play Store icon variants in the Ready Games theme (2026-12-17).

Uses the voxel Ready mascot renders (ready_mascot.py). No text: unreadable at 48 px.
Usage: python compose_ready_icons.py <renders_dir> <out_dir>
"""
import sys, os, math
from PIL import Image, ImageDraw, ImageFilter

R, OUT = sys.argv[1], sys.argv[2]
os.makedirs(OUT, exist_ok=True)
S = 1024  # work at 2x

# Ready Games palette (store.readygamescr.com).
NAVY, INDIGO, CARD = (5, 0, 51), (49, 42, 114), (27, 19, 99)
LIME, CORAL, YELLOW, CYAN, PINK = (170, 255, 0), (255, 90, 95), (255, 222, 77), (21, 216, 255), (255, 79, 168)

def radial(c_in, c_out, cy=0.45):
    img = Image.new("RGB", (S, S)); px = img.load()
    for y in range(S):
        for x in range(S):
            t = min(1, math.hypot(x - S / 2, y - S * cy) / (S * 0.72))
            px[x, y] = tuple(int(a + (b - a) * t) for a, b in zip(c_in, c_out))
    return img.convert("RGBA")

def cutout(name, height):
    im = Image.open(os.path.join(R, name)).convert("RGBA")
    im = im.crop(im.getbbox())
    return im.resize((int(im.width * height / im.height), height), Image.LANCZOS)

def glow_paste(bg, img, x, y, color, blur=28):
    """Neon outer glow (the site's lime/pink accents) + drop shadow behind the cutout."""
    a = img.split()[3]
    g = Image.new("RGBA", img.size, color + (0,)); g.putalpha(a)
    pad = blur * 3
    big = Image.new("RGBA", (img.width + pad * 2, img.height + pad * 2), (0, 0, 0, 0))
    big.alpha_composite(g, (pad, pad))
    big = big.filter(ImageFilter.GaussianBlur(blur))
    bg.alpha_composite(big, (x - pad, y - pad))
    bg.alpha_composite(img, (x, y))

def sparkles(d, pts, color, r=14):
    """Little 4-point stars, like the twinkles on the store page."""
    for (x, y, k) in pts:
        rr = r * k
        d.polygon([(x, y - rr * 2), (x + rr * 0.45, y - rr * 0.45), (x + rr * 2, y), (x + rr * 0.45, y + rr * 0.45),
                   (x, y + rr * 2), (x - rr * 0.45, y + rr * 0.45), (x - rr * 2, y), (x - rr * 0.45, y - rr * 0.45)], fill=color)

def overlay(bg, draw_fn):
    o = Image.new("RGBA", (S, S), (0, 0, 0, 0)); draw_fn(ImageDraw.Draw(o)); bg.alpha_composite(o)

def save(img, name):
    img.convert("RGB").resize((512, 512), Image.LANCZOS).save(os.path.join(OUT, name))  # RGB = opaque
    print("[ok]", name)

# A: "Badge" - mascot with crown inside a neon lime ring on deep navy.
bg = radial(INDIGO, NAVY)
overlay(bg, lambda d: (d.ellipse([92, 112, 932, 952], outline=LIME + (255,), width=26),
                       d.ellipse([132, 152, 892, 912], fill=CARD + (255,))))
m = cutout("mascot_front34.png", 760)
glow_paste(bg, m, 512 - m.width // 2 + 10, 150, PINK, 22)
overlay(bg, lambda d: sparkles(d, [(150, 150, 1.4), (880, 220, 1.0), (860, 860, 1.2), (170, 850, 0.8)], (255, 255, 255, 230)))
save(bg, "ready_A_badge.png")

# B: "Dash" - mascot racing down a one-way lime arrow track.
bg = radial(CARD, NAVY, cy=0.3)
def track(d):
    d.polygon([(420, 380), (604, 380), (1100, 1024), (-76, 1024)], fill=INDIGO + (255,))
    for i in range(5):  # lime chevrons on the road pointing forward (toward viewer = the way you run)
        t = i / 5; y = 430 + 590 * t ** 1.3; w = 40 + 260 * t ** 1.3
        d.polygon([(512 - w, y), (512, y + w * 0.45), (512 + w, y), (512 + w, y + w * 0.22),
                   (512, y + w * 0.67), (512 - w, y + w * 0.22)], fill=LIME + (200,))
    for i, c in enumerate([CORAL, YELLOW, CYAN]):  # speed lines
        y = 220 + i * 70
        d.rounded_rectangle([40 + i * 30, y, 300 + i * 30, y + 22], 11, fill=c + (255,))
        d.rounded_rectangle([724 - i * 30, y + 30, 984 - i * 30, y + 52], 11, fill=c + (255,))
overlay(bg, track)
m = cutout("mascot_run.png", 600)
glow_paste(bg, m, 512 - m.width // 2, 150, LIME, 20)
save(bg, "ready_B_dash.png")

# C: "Close-up" - big crowned screen-face filling the icon, pink/indigo stripes.
bg = Image.new("RGBA", (S, S), NAVY + (255,))
def stripes(d):
    for k in range(-6, 12):
        x = k * 150
        d.polygon([(x, 0), (x + 75, 0), (x - 925, S), (x - 1000, S)], fill=INDIGO + (255,))
overlay(bg, stripes)
m = cutout("mascot_front34.png", 1250)
glow_paste(bg, m, 512 - m.width // 2 + 20, 40, LIME, 26)
save(bg, "ready_C_closeup.png")

# Contact sheet with 48 px legibility check.
names = ["ready_A_badge.png", "ready_B_dash.png", "ready_C_closeup.png"]
sheet = Image.new("RGB", (3 * 532 + 20, 612), (245, 245, 245))
for i, n in enumerate(names):
    im = Image.open(os.path.join(OUT, n))
    sheet.paste(im, (20 + i * 532, 20)); sheet.paste(im.resize((48, 48), Image.LANCZOS), (20 + i * 532, 545))
sheet.save(os.path.join(OUT, "ready_variantes_sheet.png"))
print("[ok] sheet")
