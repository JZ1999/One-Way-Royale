"""Ready Games uGUI sprites for One Way Royale (9-sliced buttons, panels, input field, coin icon).

Same look as the approved style guide (ready_ui_mockups.py): void outline 5 px, hard 8 px drop
shadow (no blur), radius 18, gloss strip. Borders for 9-slicing are set in OwrReadyArt.cs (SpriteBorder).
Usage: python ready_ui_sprites.py <unity_ui_dir>
"""
import sys, os
from PIL import Image, ImageDraw

OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)
C = {"void": "#050033", "navy": "#1B1363", "indigo": "#312A72", "lavender": "#8D89B1", "lime": "#AAFF00",
     "cyan": "#15D8FF", "yellow": "#FFDE4D", "pink": "#FF4FA8", "coral": "#FF5A5F", "gold": "#FFC828"}

S = 2  # draw at 2x then downsample = smooth rounded corners
def save(im, name):
    im.resize((im.width // S, im.height // S), Image.LANCZOS).save(os.path.join(OUT, name))
    print("[ok]", name)

def button(face, name):
    """128x136: 128x128 face + 8 px hard shadow below (shadow = indigo so it reads on void backgrounds)."""
    w, h, sh = 128 * S, 128 * S, 8 * S
    im = Image.new("RGBA", (w, h + sh), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rounded_rectangle((0, sh, w - 1, h + sh - 1), 18 * S, fill=C["indigo"], outline=C["void"], width=5 * S)
    d.rounded_rectangle((0, 0, w - 1, h - 1), 18 * S, fill=C[face], outline=C["void"], width=5 * S)
    d.rounded_rectangle((14 * S, 10 * S, w - 14 * S, 17 * S), 4 * S, fill=(255, 255, 255, 110))
    save(im, name)

def panel(name, fill, outline, alpha=235):
    w = h = 128 * S
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    r, g, b = Image.new("RGB", (1, 1), C[fill]).getpixel((0, 0))
    d.rounded_rectangle((0, 0, w - 1, h - 1), 22 * S, fill=(r, g, b, alpha), outline=C[outline], width=4 * S)
    save(im, name)

def coin_icon(name):
    """15 px pixel coin with the Ready 4-point sparkle (thin 1 px arms + diamond core; replaces the bitcoin icon)."""
    px = 15; im = Image.new("RGBA", (px, px), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rectangle((1, 4, 13, 10), fill=C["gold"]); d.rectangle((4, 1, 10, 13), fill=C["gold"]); d.rectangle((2, 2, 12, 12), fill=C["gold"])
    d.line((7, 3, 7, 11), fill="#FFFFFF"); d.line((3, 7, 11, 7), fill="#FFFFFF")
    d.rectangle((6, 6, 8, 8), fill="#FFFFFF")
    im.resize((150, 150), Image.NEAREST).save(os.path.join(OUT, name)); print("[ok]", name)

def lag_icon(name):
    """15 px pixel hourglass for the LAG power-up (HUD debuff icon), same colors as the 3D model."""
    px = 15; im = Image.new("RGBA", (px, px), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rectangle((2, 0, 12, 1), fill=C["gold"]); d.rectangle((2, 13, 12, 14), fill=C["gold"])
    for y, (x0, x1) in enumerate(((3, 11), (4, 10), (5, 9), (6, 8), (7, 7), (6, 8), (5, 9), (4, 10), (3, 11)), start=2):
        d.line((x0 - 1, y, x0 - 1, y), fill="#FFFFFF"); d.line((x1 + 1, y, x1 + 1, y), fill="#FFFFFF")   # glass edge
        if y >= 7:
            d.line((x0, y, x1, y), fill=C["cyan"] if y >= 8 else "#FFFFFF")                          # sand fallen to the bottom
    d.point((7, 2), fill=C["cyan"]); d.point((7, 5), fill=C["cyan"])
    im.resize((150, 150), Image.NEAREST).save(os.path.join(OUT, name)); print("[ok]", name)

for face in ("lime", "cyan", "yellow", "pink", "indigo"):
    button(face, f"btn_{face}.png")
panel("panel.png", "navy", "lavender")
panel("field.png", "void", "cyan", 255)
coin_icon("icon_coin.png")
lag_icon("icon_lag.png")
