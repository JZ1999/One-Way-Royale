"""Final OWR icon (variant A, chosen by Alejandro 2026-12-16): legacy 512 + Android adaptive layers.

Adaptive layers are 432x432; the launcher mask can crop everything outside the
central 264 px safe zone, so the crown + hero + ring all stay inside it.
Usage: python make_final_icon.py <renders_dir> <out_dir>
"""
import sys, os, shutil
from PIL import Image, ImageDraw

R, OUT = sys.argv[1], sys.argv[2]
HERE = os.path.dirname(os.path.abspath(__file__))
sys.argv = [sys.argv[0], R, os.path.join(OUT, "_tmp")]
# Reuse helpers from the variant composer (also regenerates variants in _tmp).
ns: dict = {"__name__": "compose"}  # helpers injected by exec
exec(open(os.path.join(HERE, "compose_icons.py")).read(), ns)
shutil.copy(os.path.join(OUT, "_tmp", "icon_A_corona.png"), os.path.join(OUT, "owr_icon_512.png"))
shutil.rmtree(os.path.join(OUT, "_tmp"))

S = 1728  # 4x of 432 for clean downscale
k = S / 432

# Background: same blue radial gradient as the legacy icon (full bleed, may be cropped).
ns["S"] = S
bg = ns["gradient"]((90, 170, 255), (20, 60, 160), radial=True)
bg.convert("RGB").resize((432, 432), Image.LANCZOS).save(os.path.join(OUT, "owr_adaptive_background.png"))

# Foreground: transparent, content inside the 264 px safe circle (radius 132).
fg = Image.new("RGBA", (S, S), (0, 0, 0, 0))
d = ImageDraw.Draw(fg)
c, r = S / 2, 128 * k
d.ellipse([c - r, c - r, c + r, c + r], fill=(255, 215, 80, 255))
r2 = r - 9 * k
d.ellipse([c - r2, c - r2, c + r2, c + r2], fill=(40, 110, 220, 255))
hero = ns["cutout"]("hero.png", int(170 * k))
ns["paste"](fg, hero, int(c + 3 * k), int(c + 118 * k))
ns["voxel_crown"](ImageDraw.Draw(fg), int(c - 12 * k), int(c - 100 * k), int(11 * k))
fg.resize((432, 432), Image.LANCZOS).save(os.path.join(OUT, "owr_adaptive_foreground.png"))

# Preview: both layers under a circle mask (what most launchers show).
prev = Image.alpha_composite(Image.open(os.path.join(OUT, "owr_adaptive_background.png")).convert("RGBA"),
                             Image.open(os.path.join(OUT, "owr_adaptive_foreground.png")))
m = Image.new("L", (432, 432), 0); ImageDraw.Draw(m).ellipse([84, 84, 348, 348], fill=255)
out = Image.new("RGBA", (432, 432), (240, 240, 240, 255)); out.paste(prev, (0, 0), m)
out.save(os.path.join(OUT, "preview_adaptive_circle.png"))
print("[ok] final icon")
