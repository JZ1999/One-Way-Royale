"""Final OWR icon: Ready Games variant B "Dash" (chosen by Alejandro 2026-12-17).

Outputs legacy 512 + Android adaptive layers (432; launcher masks can crop outside the
central 264 px, so the mascot stays inside it and the track/speed lines live in the background).
Usage: python make_ready_final.py <renders_dir> <out_dir>
"""
import sys, os, shutil
from PIL import Image, ImageDraw

R, OUT = sys.argv[1], sys.argv[2]
HERE = os.path.dirname(os.path.abspath(__file__))
os.makedirs(OUT, exist_ok=True)
tmp = os.path.join(OUT, "_tmp")
sys.argv = [sys.argv[0], R, tmp]
ns: dict = {"__name__": "compose"}  # helpers injected by exec (also regenerates variants in _tmp)
exec(open(os.path.join(HERE, "compose_ready_icons.py")).read(), ns)
shutil.copy(os.path.join(tmp, "ready_B_dash.png"), os.path.join(OUT, "owr_icon_512.png"))
shutil.rmtree(tmp)

S = ns["S"]  # 1024 work size -> 432 output

# Background: same track + speed lines as variant B, no mascot (full bleed, may be cropped).
bg = ns["radial"](ns["CARD"], ns["NAVY"], cy=0.3)
ns["overlay"](bg, ns["track"])
bg.convert("RGB").resize((432, 432), Image.LANCZOS).save(os.path.join(OUT, "owr_adaptive_background.png"))

# Foreground: running mascot centered inside the 264/432 safe circle.
fg = Image.new("RGBA", (S, S), (0, 0, 0, 0))
m = ns["cutout"]("mascot_run.png", int(S * 0.56))
ns["glow_paste"](fg, m, S // 2 - m.width // 2, int(S * 0.21), ns["LIME"], 18)
fg.resize((432, 432), Image.LANCZOS).save(os.path.join(OUT, "owr_adaptive_foreground.png"))

# Preview under a circle mask (what most launchers show).
prev = Image.alpha_composite(Image.open(os.path.join(OUT, "owr_adaptive_background.png")).convert("RGBA"),
                             Image.open(os.path.join(OUT, "owr_adaptive_foreground.png")))
mask = Image.new("L", (432, 432), 0); ImageDraw.Draw(mask).ellipse([72, 72, 360, 360], fill=255)
out = Image.new("RGBA", (432, 432), (240, 240, 240, 255)); out.paste(prev, (0, 0), mask)
out.save(os.path.join(OUT, "preview_adaptive_circle.png"))
print("[ok] ready final icon")
