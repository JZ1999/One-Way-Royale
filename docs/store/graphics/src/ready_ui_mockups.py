"""Ready Games UI mockups for One Way Royale (HUD, main menu, style-guide board).

Composes 2D UI over the Blender renders from ready_style_mockups.py.
Fonts: Montserrat (Ready's web font) is not installed on this PC, so Segoe UI Bold stands in
for titles/buttons in the mockup; numbers use the game's existing pixel font (Pixelnauts).
Usage: python ready_ui_mockups.py <mockups_dir> <pixel_font.ttf>
"""
import sys, os
from PIL import Image, ImageDraw, ImageFont

D, PIXEL_TTF = sys.argv[1], sys.argv[2]
TITLE_TTF = "C:/Windows/Fonts/segoeuib.ttf"   # stand-in for Montserrat ExtraBold

C = {  # Ready Games palette
    "void": "#050033", "navy": "#1B1363", "indigo": "#312A72", "lavender": "#8D89B1",
    "lime": "#AAFF00", "green": "#3DDC84", "coral": "#FF5A5F", "yellow": "#FFDE4D",
    "red": "#D42426", "cyan": "#15D8FF", "pink": "#FF4FA8", "white": "#FFFFFF",
}

def font(path, size):
    return ImageFont.truetype(path, size)

def sparkle(d, cx, cy, r, color):
    """4-point Ready sparkle (concave star) as a polygon."""
    k = r * 0.22
    d.polygon([(cx, cy - r), (cx + k, cy - k), (cx + r, cy), (cx + k, cy + k),
               (cx, cy + r), (cx - k, cy + k), (cx - r, cy), (cx - k, cy - k)], fill=color)

def button(d, x, y, w, h, label, face, text="navy", size=40, pressed=False):
    """Arcade button: navy outline, hard 8px drop shadow (no blur), rounded 18px. Pressed = shadow gone, shifted down."""
    off = 0 if pressed else 8
    if not pressed:
        d.rounded_rectangle((x, y + 8, x + w, y + h + 8), 18, fill=C["indigo"], outline=C["void"], width=5)  # indigo so it reads on the void bg
    y2 = y + (8 - off)
    d.rounded_rectangle((x, y2, x + w, y2 + h), 18, fill=face, outline=C["void"], width=5)
    d.rounded_rectangle((x + 12, y2 + 9, x + w - 12, y2 + 17), 4, fill="#FFFFFF55")  # top gloss strip
    f = font(TITLE_TTF, size)
    tw = d.textlength(label, font=f)
    d.text((x + (w - tw) / 2, y2 + h / 2 - size * 0.62), label, font=f, fill=C[text])

def pill(d, x, y, w, h, fill=C["navy"], outline=C["lavender"]):
    d.rounded_rectangle((x, y, x + w, y + h), h // 2, fill=fill, outline=outline, width=4)

def coin_icon(d, cx, cy, r):
    d.rectangle((cx - r, cy - r * 0.66, cx + r, cy + r * 0.66), fill="#FFC828")
    d.rectangle((cx - r * 0.66, cy - r, cx + r * 0.66, cy + r), fill="#FFC828")
    sparkle(d, cx, cy, r * 0.7, "#FFFFFF")

# ------------------------------------------------ A: gameplay + HUD
def hud():
    im = Image.open(os.path.join(D, "gameplay.png")).convert("RGBA")
    ov = Image.new("RGBA", im.size, (0, 0, 0, 0)); d = ImageDraw.Draw(ov)
    W = im.width
    d.rectangle((0, 0, W, 150), fill=(5, 0, 51, 170))
    pix = font(PIXEL_TTF, 46)
    pill(d, 24, 40, 250, 74); coin_icon(d, 70, 77, 22); d.text((108, 52), "128", font=pix, fill=C["yellow"])
    pill(d, W - 274, 40, 250, 74); d.text((W - 248, 52), "1250m", font=pix, fill=C["lime"])
    # Rank badge (battle royale: players left)
    d.rounded_rectangle((W / 2 - 70, 30, W / 2 + 70, 124), 16, fill=C["pink"], outline=C["void"], width=5)
    d.text((W / 2 - 48, 38), "#3", font=font(PIXEL_TTF, 58), fill=C["white"])
    d.text((W / 2 - 40, 100), "of 8", font=font(TITLE_TTF, 18), fill=C["white"])
    # Debuff bar (old green bar)
    d.rounded_rectangle((24, 170, 330, 196), 13, fill=C["navy"], outline=C["void"], width=3)
    d.rounded_rectangle((28, 174, 210, 192), 9, fill=C["pink"])
    d.text((340, 166), "GLITCH!", font=font(TITLE_TTF, 26), fill=C["pink"])
    # Mute button
    d.rounded_rectangle((W - 96, 168, W - 24, 240), 16, fill=C["indigo"], outline=C["lavender"], width=4)
    d.polygon([(W - 80, 194), (W - 68, 194), (W - 52, 180), (W - 52, 228), (W - 68, 214), (W - 80, 214)], fill=C["white"])
    for (x, y, r) in ((60, 300, 14), (650, 420, 10), (520, 260, 8)):
        sparkle(d, x, y, r, "#FFFFFFCC")
    out = Image.alpha_composite(im, ov)
    out.save(os.path.join(D, "A_hud.png")); return out

# ------------------------------------------------ B: main menu
def menu():
    W, H = 720, 1280
    im = Image.new("RGBA", (W, H), C["void"]); d = ImageDraw.Draw(im)
    # Retro horizon grid (perspective lines) in indigo
    for i in range(-12, 13):
        d.line((W / 2 + i * 22, 760, W / 2 + i * 140, H), fill=C["indigo"], width=3)
    for j in range(9):
        y = 760 + (j ** 1.8) * 8
        d.line((0, y, W, y), fill=C["indigo"], width=3)
    lineup = Image.open(os.path.join(D, "lineup.png")).convert("RGBA")
    crop = lineup.crop((40, 0, 720, 800)).resize((520, 612))   # cabi + casete, featured runner
    im.alpha_composite(crop, (100, 300))
    # Logo lock-up: ONE WAY / ROYALE with Ready sparkles
    t1 = font(TITLE_TTF, 92); t2 = font(TITLE_TTF, 118)
    def shadow_text(txt, f, y, color):
        tw = d.textlength(txt, font=f); x = (W - tw) / 2
        d.text((x + 6, y + 6), txt, font=f, fill=C["pink"]); d.text((x, y), txt, font=f, fill=color)
    shadow_text("ONE WAY", t1, 70, C["white"]); shadow_text("ROYALE", t2, 160, C["lime"])
    sparkle(d, 610, 90, 26, C["yellow"]); sparkle(d, 95, 250, 18, C["cyan"]); sparkle(d, 640, 300, 12, C["white"])
    # Character selector arrows + name tag
    for (x, pts) in ((40, [(80, 560), (40, 600), (80, 640)]), (W - 40, [(W - 80, 560), (W - 40, 600), (W - 80, 640)])):
        d.polygon(pts, fill=C["yellow"], outline=C["void"])
    pill(d, W / 2 - 110, 905, 220, 56, fill=C["navy"], outline=C["pink"])
    f = font(TITLE_TTF, 30); tw = d.textlength("CABI", font=f); d.text((W / 2 - tw / 2, 914), "CABI", font=f, fill=C["white"])
    button(d, 110, 990, 500, 104, "JUGAR", C["lime"], size=50)
    button(d, 110, 1118, 240, 84, "ONLINE", C["cyan"], size=32)
    button(d, 370, 1118, 240, 84, "RANKING", C["yellow"], size=32)
    pill(d, W - 220, 24, 196, 60); coin_icon(d, W - 186, 54, 18); d.text((W - 156, 32), "2450", font=font(PIXEL_TTF, 40), fill=C["yellow"])
    d.text((24, 36), "by READY GAMES", font=font(TITLE_TTF, 22), fill=C["lavender"])
    im.save(os.path.join(D, "B_menu.png")); return im

# ------------------------------------------------ C: style-guide board
def board(a, b):
    W, H = 2400, 1500
    im = Image.new("RGBA", (W, H), C["void"]); d = ImageDraw.Draw(im)
    h1, h2, body = font(TITLE_TTF, 54), font(TITLE_TTF, 30), font(TITLE_TTF, 22)
    d.text((40, 30), "ONE WAY ROYALE x READY GAMES  ·  guía de estilo v1", font=h1, fill=C["white"])
    sparkle(d, 1530, 62, 24, C["lime"])
    im.alpha_composite(a.resize((450, 800)), (40, 130)); im.alpha_composite(b.resize((450, 800)), (510, 130))
    d.text((40, 945), "A · HUD en partida", font=h2, fill=C["lime"]); d.text((510, 945), "B · menú principal", font=h2, fill=C["lime"])
    x0 = 1000
    d.text((x0, 130), "Paleta", font=h2, fill=C["white"])
    roles = [("void", "fondo"), ("navy", "pista / paneles"), ("indigo", "bordes / grid"), ("lavender", "texto 2º"),
             ("lime", "acción principal"), ("cyan", "online / info"), ("yellow", "monedas"),
             ("pink", "Ready / debuff"), ("coral", "obstáculos"), ("green", "éxito / ojos")]
    for i, (k, r) in enumerate(roles):
        x, y = x0 + (i % 5) * 270, 180 + (i // 5) * 130
        d.rounded_rectangle((x, y, x + 80, y + 80), 12, fill=C[k], outline=C["lavender"], width=2)
        d.text((x + 92, y + 8), C[k], font=body, fill=C["white"]); d.text((x + 92, y + 40), r, font=body, fill=C["lavender"])
    d.text((x0, 450), "Tipografía", font=h2, fill=C["white"])
    d.text((x0, 495), "Montserrat ExtraBold · títulos y botones (MAYÚSCULAS)", font=body, fill=C["white"])
    d.text((x0, 530), "Pixelnauts (ya está en el juego) · números: monedas, metros, puesto", font=body, fill=C["white"])
    d.text((x0, 570), "1250m  128  #3", font=font(PIXEL_TTF, 44), fill=C["lime"])
    d.text((x0, 650), "Botones arcade", font=h2, fill=C["white"])
    button(d, x0, 700, 260, 84, "JUGAR", C["lime"], size=36)
    button(d, x0 + 290, 700, 260, 84, "JUGAR", C["lime"], size=36, pressed=True)
    button(d, x0 + 580, 700, 260, 84, "ONLINE", C["cyan"], size=34)
    d.text((x0, 810), "borde void 5px · sombra dura 8px sin blur · radio 18 · al tocar: baja 8px y pierde sombra", font=body, fill=C["lavender"])
    lu = Image.open(os.path.join(D, "lineup.png")).convert("RGBA").resize((700, 350))
    pr = Image.open(os.path.join(D, "props.png")).convert("RGBA").resize((700, 306))
    im.alpha_composite(lu, (x0, 880)); im.alpha_composite(pr, (x0 + 710, 880))
    d.text((x0, 1240), "C · corredores: Cabi · Casete · Tele · Cartucho", font=h2, fill=C["lime"])
    d.text((x0 + 710, 1200), "moneda · caja · valla · cono · glitch · palmera · árbol · arcade", font=body, fill=C["lime"])
    notes = ["Voxel 3D: 1 voxel = 0.1 m · corredor ~2 m (20 vox) · bisel mínimo (look juguete)",
             "1 material por color de paleta · neón emisivo solo en lima/cian/rosa claro",
             "Pixel solo en números e íconos de UI; destello blanco de 4 puntas como firma Ready"]
    for i, n in enumerate(notes):
        d.text((40, 1010 + i * 40), "· " + n, font=body, fill=C["white"])
    im.convert("RGB").save(os.path.join(D, "STYLE_GUIDE.png"))

board(hud(), menu())
print("[ok] A_hud.png B_menu.png STYLE_GUIDE.png")
