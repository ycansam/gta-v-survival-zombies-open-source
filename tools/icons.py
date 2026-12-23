"""Genera los iconos del inventario: assets/icons/<id>.png (objetos), wpn_<clase>.png (armas) y cat_<Categoría>.png.

Cada icono se dibuja a 512 px con relleno degradado, contorno y brillo, y se reduce a 128 px (suavizado).
Uso: python -I tools/icons.py   (con --sheet imprime también assets/icons/_hoja.png para revisarlos)
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "assets" / "icons"
S, FINAL = 512, 128
INK = (22, 24, 28)

STEEL = ((190, 196, 205), (110, 118, 130))
DARK = ((78, 84, 94), (36, 40, 46))
BLACK = ((60, 62, 68), (24, 26, 30))
RED = ((226, 70, 60), (150, 32, 30))
ORANGE = ((248, 160, 56), (196, 98, 22))
YELLOW = ((250, 220, 90), (214, 160, 30))
GREEN = ((104, 168, 84), (52, 104, 46))
OLIVE = ((128, 136, 76), (78, 86, 40))
BLUE = ((96, 168, 232), (42, 96, 170))
PURPLE = ((170, 110, 220), (104, 56, 156))
WHITE = ((250, 250, 250), (200, 204, 212))
BROWN = ((176, 124, 76), (112, 70, 36))
TAN = ((214, 188, 140), (160, 130, 84))
BRASS = ((238, 196, 96), (176, 126, 36))
PINK = ((236, 168, 168), (196, 110, 110))


def canvas():
    return Image.new("RGBA", (S, S), (0, 0, 0, 0))


def gradient(top, bottom):
    g = Image.new("RGBA", (S, S))
    d = ImageDraw.Draw(g)
    for y in range(S):
        t = y / (S - 1)
        d.line([(0, y), (S, y)], fill=tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)) + (255,))
    return g


def part(img, shape, colors, outline=11, shine=True):
    """Dibuja una pieza: contorno oscuro, degradado y un brillo suave arriba a la izquierda."""
    mask = Image.new("L", (S, S), 0)
    shape(ImageDraw.Draw(mask))
    if outline:
        edge = mask.filter(ImageFilter.MaxFilter(outline * 2 + 1))
        img.paste(Image.new("RGBA", (S, S), INK + (255,)), (0, 0), edge)
    img.paste(gradient(*colors), (0, 0), mask)
    if shine:
        light = Image.new("L", (S, S), 0)
        ld = ImageDraw.Draw(light)
        bbox = mask.getbbox()
        if bbox:
            x0, y0, x1, y1 = bbox
            ld.rounded_rectangle([x0 + (x1 - x0) * 0.1, y0 + (y1 - y0) * 0.08, x0 + (x1 - x0) * 0.42, y1 - (y1 - y0) * 0.1],
                                 radius=int((x1 - x0) * 0.18), fill=70)
        light = Image.composite(light, Image.new("L", (S, S), 0), mask)
        img.paste(Image.new("RGBA", (S, S), (255, 255, 255, 255)), (0, 0), light)


def rrect(box, r=30):
    return lambda d: d.rounded_rectangle(box, radius=r, fill=255)


def poly(points):
    return lambda d: d.polygon(points, fill=255)


def ell(box):
    return lambda d: d.ellipse(box, fill=255)


def line(points, width):
    return lambda d: d.line(points, fill=255, width=width, joint="curve")


def finish(img, name):
    img.resize((FINAL, FINAL), Image.LANCZOS).save(OUT / f"{name}.png", optimize=True)


# ---------------------------------------------------------------- comida y bebida
def food_can(i):
    part(i, rrect((130, 110, 382, 440), 26), STEEL)
    part(i, rrect((130, 200, 382, 340), 6), ORANGE, 0, False)
    part(i, ell((130, 82, 382, 152)), ((230, 234, 240), (150, 156, 166)))
    part(i, rrect((196, 244, 316, 296), 16), WHITE, 0, False)


def food_bar(i):
    part(i, poly([(70, 190), (130, 150), (440, 170), (440, 340), (130, 360), (70, 320)]), ORANGE)
    part(i, rrect((170, 215, 400, 295), 14), YELLOW, 0, False)
    part(i, poly([(70, 190), (130, 150), (130, 360), (70, 320)]), ((255, 200, 120), (210, 130, 50)), 0, False)


def food_meal(i):
    part(i, rrect((92, 130, 420, 390), 36), OLIVE)
    part(i, rrect((140, 190, 372, 330), 14), TAN, 0, False)
    part(i, rrect((170, 215, 342, 245), 8), BROWN, 0, False)
    part(i, rrect((170, 272, 300, 300), 8), BROWN, 0, False)


def water_bottle(i):
    part(i, rrect((200, 60, 312, 130), 16), ((120, 190, 120), (60, 130, 60)))
    part(i, rrect((156, 120, 356, 450), 70), ((170, 215, 245), (90, 150, 210)))
    part(i, rrect((172, 250, 340, 436), 56), BLUE, 0, False)
    part(i, rrect((172, 190, 340, 262), 16), WHITE, 0, False)


def soda(i):
    part(i, rrect((140, 90, 372, 430), 40), RED)
    part(i, ell((140, 70, 372, 130)), ((220, 224, 230), (140, 146, 156)))
    part(i, poly([(140, 250), (230, 210), (300, 270), (372, 220), (372, 290), (300, 340), (230, 280), (140, 320)]), WHITE, 0, False)


# ---------------------------------------------------------------- medicina
def bandage(i):
    part(i, ell((120, 150, 392, 400)), WHITE)
    part(i, ell((196, 228, 316, 322)), ((220, 200, 170), (170, 140, 100)), 0, False)
    part(i, poly([(340, 330), (440, 410), (400, 440), (310, 370)]), WHITE)
    part(i, poly([(230, 120), (262, 120), (262, 160), (230, 160)]), RED, 0, False)


def painkillers(i):
    part(i, rrect((150, 160, 362, 440), 34), ORANGE)
    part(i, rrect((140, 90, 372, 190), 26), WHITE)
    part(i, rrect((170, 250, 342, 380), 14), WHITE, 0, False)
    part(i, rrect((226, 270, 286, 360), 6), RED, 0, False)
    part(i, rrect((196, 300, 316, 330), 6), RED, 0, False)


def medkit(i):
    part(i, rrect((60, 150, 452, 430), 44), WHITE)
    part(i, rrect((170, 90, 342, 170), 30), ((120, 126, 138), (70, 74, 84)))
    part(i, rrect((226, 210, 286, 370), 8), RED, 0, False)
    part(i, rrect((176, 262, 336, 322), 8), RED, 0, False)


def antibiotics(i):
    part(i, rrect((90, 100, 422, 412), 34), ((200, 206, 218), (150, 158, 172)))
    for cx, cy, col in ((186, 200, PURPLE), (326, 200, PURPLE), (186, 312, BLUE), (326, 312, BLUE)):
        part(i, rrect((cx - 52, cy - 36, cx + 52, cy + 36), 36), col, 7)


# ---------------------------------------------------------------- combustible, herramientas, materiales
def fuel_can(i):
    part(i, poly([(120, 150), (390, 150), (420, 190), (420, 440), (100, 440), (100, 180)]), RED)
    part(i, rrect((130, 90, 250, 160), 18), ((255, 255, 255), (200, 204, 212)), 9)
    part(i, poly([(280, 150), (410, 80), (440, 120), (330, 170)]), YELLOW)
    part(i, line([(150, 250), (370, 380)], 20), ((100, 20, 20), (100, 20, 20)), 0, False)
    part(i, line([(370, 250), (150, 380)], 20), ((100, 20, 20), (100, 20, 20)), 0, False)


def tools(i):
    part(i, rrect((50, 190, 462, 440), 34), RED)
    part(i, rrect((170, 120, 342, 210), 40), STEEL)
    part(i, rrect((50, 290, 462, 330), 4), ((120, 30, 30), (90, 20, 20)), 0, False)
    part(i, rrect((226, 275, 286, 345), 12), STEEL, 7)


def scrap(i):
    part(i, poly([(70, 410), (110, 280), (230, 250), (270, 400)]), STEEL)
    part(i, poly([(200, 330), (300, 170), (400, 210), (390, 380)]), ((150, 120, 100), (96, 72, 56)))
    part(i, poly([(270, 410), (330, 300), (440, 330), (450, 420)]), DARK)
    part(i, ell((190, 120, 290, 220)), STEEL)
    part(i, ell((222, 152, 258, 188)), ((30, 32, 36), (30, 32, 36)), 0, False)


def planks(i):
    for y, col in ((100, BROWN), (205, TAN), (310, BROWN)):
        part(i, poly([(60, y + 12), (452, y), (452, y + 88), (60, y + 100)]), col)
    for y in (140, 245, 350):
        part(i, ell((90, y - 12, 118, y + 16)), ((200, 200, 210), (120, 120, 130)), 5, False)


def car_parts(i):
    part(i, rrect((70, 270, 330, 430), 24), DARK)
    part(i, ell((200, 90, 440, 330)), STEEL)
    part(i, ell((270, 160, 370, 260)), ((40, 44, 50), (40, 44, 50)), 0, False)
    for a in range(0, 360, 45):
        pass
    part(i, rrect((80, 210, 150, 290), 12), BRASS, 7)


def engine_part(i):
    part(i, rrect((170, 220, 342, 440), 22), STEEL)
    part(i, rrect((150, 150, 362, 236), 20), DARK)
    part(i, rrect((230, 60, 282, 170), 12), ((230, 120, 60), (170, 70, 30)))
    for y in (300, 350, 400):
        part(i, rrect((160, y - 8, 352, y + 8), 4), ((90, 96, 106), (60, 64, 72)), 0, False)


def circuits(i):
    part(i, rrect((70, 90, 442, 422), 28), GREEN)
    for pts in (((120, 150), (230, 150), (230, 260), (330, 260)), ((120, 360), (260, 360), (260, 300))):
        part(i, line(list(pts), 14), ((250, 220, 120), (230, 180, 60)), 0, False)
    part(i, rrect((290, 130, 400, 220), 12), ((50, 54, 62), (24, 26, 30)), 6, False)
    part(i, rrect((130, 280, 200, 330), 10), ((50, 54, 62), (24, 26, 30)), 6, False)
    part(i, ell((330, 330, 390, 390)), BRASS, 7, False)


def spark_plugs(i):
    for x in (110, 230, 350):
        part(i, rrect((x, 250, x + 56, 420), 8), ((240, 240, 244), (190, 194, 204)))
        part(i, rrect((x - 10, 200, x + 66, 260), 10), STEEL)
        part(i, rrect((x + 18, 100, x + 38, 210), 6), ((90, 96, 106), (60, 64, 72)), 6, False)


def oil_filter(i):
    part(i, rrect((140, 120, 372, 420), 30), ORANGE)
    part(i, rrect((120, 90, 392, 150), 18), STEEL)
    part(i, rrect((150, 250, 362, 330), 6), WHITE, 0, False)
    part(i, rrect((180, 270, 332, 290), 4), DARK, 0, False)


def engine_oil(i):
    part(i, rrect((130, 140, 382, 440), 36), ((60, 64, 72), (26, 28, 34)))
    part(i, rrect((190, 70, 322, 160), 20), YELLOW)
    part(i, rrect((160, 230, 352, 370), 12), YELLOW, 0, False)
    part(i, ell((236, 258, 276, 330)), ((40, 42, 48), (40, 42, 48)), 0, False)


def fan_belt(i):
    part(i, ell((70, 130, 442, 400)), ((70, 74, 82), (30, 32, 38)))
    part(i, ell((140, 190, 372, 340)), ((0, 0, 0), (0, 0, 0)), 0, False)
    part(i, ell((90, 150, 180, 240)), STEEL, 7, False)
    part(i, ell((340, 290, 420, 370)), STEEL, 7, False)


def car_battery(i):
    part(i, rrect((60, 170, 452, 430), 24), ((70, 78, 96), (34, 40, 54)))
    part(i, rrect((100, 120, 180, 190), 8), RED)
    part(i, rrect((332, 120, 412, 190), 8), STEEL)
    part(i, poly([(280, 230), (220, 320), (258, 320), (232, 400), (310, 290), (270, 290)]), YELLOW, 7, False)


def tyre(i):
    part(i, ell((60, 60, 452, 452)), ((54, 56, 62), (22, 24, 28)))
    part(i, ell((170, 170, 342, 342)), STEEL)
    part(i, ell((226, 226, 286, 286)), DARK, 6, False)
    for ang in (0, 72, 144, 216, 288):
        import math
        a = math.radians(ang)
        part(i, ell((256 + 50 * math.cos(a) - 12, 256 + 50 * math.sin(a) - 12, 256 + 50 * math.cos(a) + 12, 256 + 50 * math.sin(a) + 12)), WHITE, 0, False)


def wires(i):
    part(i, line([(70, 380), (170, 160), (260, 340), (350, 140), (440, 300)], 34), RED)
    part(i, line([(70, 440), (200, 260), (290, 420), (440, 200)], 28), BLUE)
    part(i, rrect((400, 250, 470, 330), 10), BRASS, 7, False)


def duct_tape(i):
    part(i, ell((70, 130, 442, 440)), ((150, 156, 166), (96, 102, 112)))
    part(i, ell((170, 220, 342, 350)), ((0, 0, 0), (0, 0, 0)), 0, False)
    part(i, poly([(330, 160), (470, 110), (470, 180), (340, 230)]), ((150, 156, 166), (96, 102, 112)))


def bolts(i):
    for cx, cy in ((150, 160), (330, 150), (240, 330)):
        part(i, poly([(cx - 70, cy), (cx - 35, cy - 60), (cx + 35, cy - 60), (cx + 70, cy), (cx + 35, cy + 60), (cx - 35, cy + 60)]), STEEL)
        part(i, ell((cx - 22, cy - 22, cx + 22, cy + 22)), DARK, 0, False)


def metal_sheet(i):
    part(i, poly([(70, 410), (130, 150), (440, 110), (400, 380)]), STEEL)
    part(i, poly([(130, 150), (440, 110), (430, 170), (145, 205)]), WHITE, 0, False)
    for x, y in ((170, 230), (380, 200), (350, 330)):
        part(i, ell((x - 16, y - 16, x + 16, y + 16)), DARK, 0, False)


def radio(i):
    part(i, line([(360, 120), (410, 30)], 14), STEEL, 6, False)
    part(i, rrect((70, 130, 442, 430), 40), ((92, 100, 82), (50, 56, 44)))
    part(i, ell((130, 200, 260, 330)), DARK)
    part(i, ell((170, 240, 220, 290)), STEEL, 6, False)
    for y in (210, 260, 310):
        part(i, rrect((300, y, 410, y + 28), 8), ((30, 32, 36), (30, 32, 36)), 0, False)
    part(i, rrect((300, 150, 410, 188), 8), ((150, 230, 120), (90, 170, 70)), 0, False)


def flashlight(i):
    part(i, poly([(310, 90), (440, 90), (410, 190), (330, 190)]), YELLOW)
    part(i, rrect((130, 170, 370, 250), 26), ((60, 66, 74), (30, 34, 40)))
    part(i, rrect((70, 190, 340, 380), 40) if False else rrect((60, 180, 330, 340), 40), BLACK)
    part(i, rrect((190, 220, 250, 300), 10), YELLOW, 0, False)
    part(i, poly([(330, 250), (480, 150), (480, 330)]), ((255, 245, 180), (255, 245, 180)), 0, False)


def lighter(i):
    part(i, rrect((160, 190, 352, 440), 28), STEEL)
    part(i, rrect((160, 190, 352, 260), 20), ((140, 146, 156), (90, 96, 106)))
    part(i, poly([(256, 40), (320, 130), (290, 190), (222, 190), (196, 130)]), ((255, 220, 90), (250, 110, 40)))
    part(i, poly([(256, 100), (286, 150), (270, 190), (240, 190), (226, 150)]), ((255, 250, 200), (255, 220, 100)), 0, False)


# ---------------------------------------------------------------- munición
def _bullet(i, x, top, width, bottom, tip, body, shell=False):
    part(i, rrect((x, top + 20, x + width, bottom), 10), body)
    if shell:
        part(i, rrect((x, top + 90, x + width, bottom), 10), ((230, 70, 60), (150, 30, 30)))
        part(i, rrect((x - 4, bottom - 40, x + width + 4, bottom), 8), BRASS, 7, False)
    else:
        part(i, poly([(x, top + 40), (x + width / 2, top - 10), (x + width, top + 40)]), tip)
        part(i, rrect((x - 4, bottom - 28, x + width + 4, bottom), 6), ((220, 190, 110), (170, 130, 50)), 7, False)


def ammo_pistol(i):
    for x in (100, 200, 300):
        _bullet(i, x, 190, 90, 420, ((210, 160, 90), (170, 110, 50)), BRASS)


def ammo_smg(i):
    for x in (80, 160, 240, 320):
        _bullet(i, x, 180, 70, 430, ((190, 196, 206), (120, 126, 138)), BRASS)


def ammo_shotgun(i):
    for x in (90, 200, 310):
        _bullet(i, x, 130, 100, 440, STEEL, BRASS, shell=True)


def ammo_rifle(i):
    for x in (110, 210, 310):
        _bullet(i, x, 80, 80, 440, ((200, 120, 60), (150, 70, 30)), BRASS)


def ammo_sniper(i):
    for x in (150, 280):
        _bullet(i, x, 50, 90, 450, ((250, 210, 100), (200, 140, 30)), ((200, 206, 216), (130, 138, 150)))


# ---------------------------------------------------------------- accesorios
def att_suppressor(i):
    part(i, rrect((40, 190, 470, 322), 40), BLACK)
    for x in (130, 220, 310, 390):
        part(i, rrect((x, 190, x + 12, 322), 2), ((90, 94, 104), (90, 94, 104)), 0, False)
    part(i, rrect((40, 215, 92, 297), 14), STEEL)


def att_scope(i):
    part(i, rrect((60, 190, 452, 290), 48), BLACK)
    part(i, ell((20, 160, 130, 320)), DARK)
    part(i, ell((382, 170, 492, 310)), DARK)
    part(i, ell((44, 184, 106, 296)), ((90, 170, 230), (30, 70, 130)), 0, False)
    part(i, rrect((210, 290, 300, 380), 10), DARK)


def att_holo(i):
    part(i, rrect((100, 330, 412, 410), 18), BLACK)
    part(i, rrect((110, 110, 402, 340), 34), ((70, 76, 86), (36, 40, 46)))
    part(i, rrect((150, 150, 362, 300), 22), ((160, 215, 245), (110, 170, 215)), 0, False)
    part(i, ell((236, 208, 276, 248)), RED, 0, False)


def att_grip(i):
    part(i, rrect((70, 90, 440, 170), 30), DARK)
    part(i, poly([(190, 160), (330, 160), (350, 440), (170, 440)]), ((90, 70, 50), (50, 36, 22)))
    for y in (230, 290, 350):
        part(i, rrect((196, y, 324, y + 14), 4), ((30, 22, 14), (30, 22, 14)), 0, False)


def att_light(i):
    part(i, rrect((60, 170, 340, 330), 34), BLACK)
    part(i, rrect((300, 150, 420, 350), 24), DARK)
    part(i, ell((366, 180, 428, 320)), ((255, 250, 200), (255, 230, 120)), 7)
    part(i, poly([(420, 230), (500, 150), (500, 350)]), ((255, 245, 180), (255, 245, 180)), 0, False)


def att_mag(i):
    part(i, poly([(150, 60), (330, 60), (400, 440), (210, 440)]), ((86, 92, 104), (40, 44, 52)))
    part(i, rrect((150, 60, 330, 110), 8), BRASS, 8)
    for y in (180, 260, 340):
        part(i, rrect((190, y, 360, y + 16), 5), ((24, 26, 30), (24, 26, 30)), 0, False)


# ---------------------------------------------------------------- ropa y mochilas
def garment(i):
    part(i, poly([(150, 90), (230, 70), (256, 120), (282, 70), (362, 90), (460, 190), (400, 250), (360, 215), (360, 440), (152, 440), (152, 215), (112, 250), (52, 190)]), ((120, 150, 200), (70, 96, 150)))


def cloth_jacket(i):
    part(i, poly([(140, 90), (225, 70), (256, 130), (287, 70), (372, 90), (470, 210), (410, 440), (352, 430), (352, 230), (256, 250), (160, 230), (160, 430), (102, 440), (42, 210)]), ((156, 112, 64), (96, 66, 34)))
    part(i, rrect((246, 130, 266, 440), 4), STEEL, 0, False)


def cloth_vest(i):
    part(i, poly([(130, 70), (220, 60), (256, 120), (292, 60), (382, 70), (410, 440), (102, 440)]), ((64, 82, 62), (34, 46, 34)))
    for x in (130, 266):
        part(i, rrect((x, 280, x + 116, 380), 12), ((90, 110, 84), (52, 68, 50)), 8, False)
    part(i, rrect((130, 190, 250, 250), 10), ((90, 110, 84), (52, 68, 50)), 8, False)


def _pack(i, w, h, colors, pockets):
    x0, y0 = 256 - w // 2, 512 - h - 50
    part(i, rrect((x0 + w * 0.25, y0 - 30, x0 + w * 0.75, y0 + 40), 40), ((90, 94, 100), (50, 54, 60)))
    part(i, rrect((x0, y0, x0 + w, y0 + h), 50), colors)
    for k in range(pockets):
        part(i, rrect((x0 + 24, y0 + h * 0.5 + k * 0 + 10, x0 + w - 24, y0 + h - 24), 22),
             ((colors[0][0] - 24, colors[0][1] - 24, colors[0][2] - 24), (colors[1][0] - 20, colors[1][1] - 20, colors[1][2] - 20)), 8, False)
    part(i, rrect((x0 + w * 0.2, y0 + 50, x0 + w * 0.8, y0 + 90), 14), BRASS, 7, False)


def bag_small(i): _pack(i, 250, 280, GREEN, 1)
def bag_medium(i): _pack(i, 310, 340, ((170, 120, 70), (108, 70, 34)), 1)
def bag_large(i): _pack(i, 380, 400, ((70, 76, 84), (30, 34, 40)), 1)


def keycard(i):
    part(i, rrect((60, 130, 452, 380), 36), ((250, 210, 90), (200, 140, 30)))
    part(i, rrect((60, 190, 452, 240), 2), ((40, 42, 48), (40, 42, 48)), 0, False)
    part(i, rrect((110, 280, 190, 350), 10), BRASS, 7, False)
    part(i, rrect((230, 290, 400, 320), 8), ((255, 240, 180), (255, 240, 180)), 0, False)


def mil_case(i):
    part(i, rrect((170, 70, 342, 150), 40), ((90, 94, 100), (50, 54, 60)))
    part(i, rrect((50, 130, 462, 430), 30), ((86, 100, 74), (44, 56, 40)))
    part(i, rrect((130, 270, 190, 340), 8), STEEL, 7, False)
    part(i, rrect((322, 270, 382, 340), 8), STEEL, 7, False)
    part(i, rrect((50, 130, 462, 160), 14), ((110, 126, 96), (80, 94, 70)), 0, False)


# ---------------------------------------------------------------- armas
def wpn_pistol(i):
    part(i, rrect((70, 150, 440, 250), 20), STEEL)
    part(i, poly([(120, 240), (240, 240), (210, 440), (110, 440)]), ((86, 66, 50), (44, 32, 22)))
    part(i, rrect((210, 250, 300, 280), 8), DARK, 7, False)
    part(i, rrect((380, 130, 430, 160), 6), DARK, 6, False)


def wpn_smg(i):
    part(i, rrect((40, 150, 450, 250), 22), DARK)
    part(i, rrect((420, 175, 500, 215), 6), BLACK)
    part(i, poly([(150, 245), (225, 245), (205, 440), (140, 440)]), ((90, 96, 108), (44, 48, 56)))
    part(i, poly([(70, 245), (130, 245), (120, 340), (80, 340)]), ((86, 66, 50), (44, 32, 22)))
    part(i, rrect((60, 110, 190, 160), 12), DARK, 7, False)


def wpn_rifle(i):
    part(i, rrect((20, 170, 470, 250), 16), ((84, 66, 48), (46, 34, 22)))
    part(i, rrect((180, 150, 490, 210), 12), DARK)
    part(i, poly([(250, 205), (330, 205), (312, 380), (240, 380)]), ((90, 96, 108), (44, 48, 56)))
    part(i, rrect((120, 120, 310, 160), 12), BLACK, 7, False)
    part(i, poly([(20, 190), (120, 160), (120, 270), (30, 300)]), ((84, 66, 48), (46, 34, 22)))


def wpn_mg(i):
    part(i, rrect((30, 160, 480, 240), 16), DARK)
    part(i, rrect((420, 180, 500, 220), 6), BLACK)
    part(i, rrect((200, 240, 360, 400), 24), ((96, 104, 70), (56, 62, 38)))
    part(i, poly([(40, 170), (130, 200), (130, 330), (50, 340)]), ((84, 66, 48), (46, 34, 22)))
    part(i, line([(430, 220), (470, 330)], 18), STEEL, 6, False)
    part(i, line([(430, 220), (390, 330)], 18), STEEL, 6, False)


def wpn_shotgun(i):
    part(i, rrect((140, 170, 490, 220), 14), STEEL)
    part(i, rrect((140, 225, 470, 255), 10), DARK)
    part(i, rrect((210, 215, 360, 275), 14), ((120, 82, 50), (70, 46, 26)))
    part(i, poly([(20, 190), (160, 170), (160, 270), (40, 330)]), ((120, 82, 50), (70, 46, 26)))
    part(i, rrect((190, 150, 260, 175), 8), DARK, 6, False)


def wpn_sniper(i):
    part(i, rrect((10, 200, 490, 250), 14), ((70, 74, 82), (34, 38, 44)))
    part(i, rrect((150, 130, 330, 180), 24), BLACK)
    part(i, rrect((400, 215, 500, 235), 6), BLACK)
    part(i, poly([(10, 215), (130, 195), (130, 330), (24, 330)]), ((84, 66, 48), (46, 34, 22)))
    part(i, poly([(220, 245), (280, 245), (270, 360), (220, 360)]), ((90, 96, 108), (44, 48, 56)))
    part(i, line([(430, 245), (400, 340)], 12), STEEL, 5, False)


def wpn_heavy(i):
    part(i, rrect((50, 170, 470, 280), 50), ((92, 110, 82), (52, 64, 46)))
    part(i, ell((20, 150, 130, 300)), DARK)
    part(i, ell((400, 150, 510, 300)), DARK)
    part(i, rrect((180, 270, 260, 420), 14), BLACK)
    part(i, rrect((290, 130, 380, 175), 10), STEEL, 7, False)


def wpn_melee(i):
    part(i, poly([(60, 440), (90, 470), (330, 230), (300, 200)]), ((140, 98, 60), (84, 56, 30)))
    part(i, poly([(300, 220), (340, 180), (450, 70), (480, 100), (370, 210), (330, 250)]), STEEL)
    part(i, line([(300, 200), (340, 240)], 40), ((70, 40, 20), (70, 40, 20)), 8, False)


# ---------------------------------------------------------------- objetos especiales
def gun_kit(i):
    part(i, rrect((90, 200, 422, 410), 30), OLIVE)
    part(i, rrect((190, 150, 322, 210), 22), DARK)
    part(i, line([(150, 360), (360, 250)], 26), STEEL, 8, False)
    part(i, ell((330, 225, 390, 285)), BRASS, 8, False)


def gun_parts(i):
    part(i, rrect((60, 150, 450, 230), 18), STEEL)
    part(i, poly([(120, 260), (240, 260), (200, 440), (100, 420)]), BLACK)
    part(i, ell((270, 270, 440, 440)), DARK)
    part(i, ell((325, 325, 385, 385)), STEEL, 8, False)


def gun_case(i):
    part(i, rrect((56, 150, 456, 400), 30), BLACK)
    part(i, rrect((196, 100, 316, 160), 20), DARK)
    part(i, poly([(130, 230), (370, 230), (370, 290), (250, 290), (225, 360), (150, 360), (170, 290), (130, 290)]), STEEL, 8, False)


def jewels(i):
    part(i, poly([(256, 450), (60, 210), (140, 100), (372, 100), (452, 210)]), ((150, 230, 245), (50, 140, 200)))
    part(i, poly([(150, 210), (362, 210), (256, 400)]), ((215, 250, 255), (120, 200, 235)), 0, False)


def watch(i):
    part(i, rrect((186, 40, 326, 470), 40), BROWN)
    part(i, ell((106, 106, 406, 406)), BRASS)
    part(i, ell((146, 146, 366, 366)), WHITE, 8, False)
    part(i, line([(256, 256), (256, 176)], 20), BLACK, 0, False)
    part(i, line([(256, 256), (320, 286)], 20), BLACK, 0, False)


def figurine(i):
    part(i, rrect((140, 400, 372, 466), 16), DARK)
    part(i, poly([(200, 400), (230, 220), (282, 220), (312, 400)]), BRASS)
    part(i, ell((200, 80, 312, 200)), BRASS)
    part(i, poly([(230, 240), (110, 170), (130, 140), (256, 200), (382, 140), (402, 170), (282, 240)]), BRASS, 8)


def photo(i):
    part(i, rrect((70, 110, 442, 402), 14), WHITE)
    part(i, rrect((100, 140, 412, 350), 6), BLUE, 8, False)
    part(i, poly([(100, 350), (210, 230), (290, 310), (340, 260), (412, 350)]), GREEN, 0, False)
    part(i, ell((320, 165, 375, 220)), YELLOW, 0, False)


def briefcase(i):
    part(i, rrect((186, 80, 326, 190), 36), DARK)
    part(i, rrect((66, 150, 446, 420), 40), BROWN)
    part(i, rrect((66, 250, 446, 285), 6), ((90, 56, 28), (70, 40, 20)), 0, False)
    part(i, rrect((226, 232, 286, 304), 12), BRASS, 8, False)


def _key(i, head, shaft):
    part(i, ell((50, 150, 260, 360)), head)
    part(i, ell((115, 215, 195, 295)), DARK, 8, False)
    part(i, rrect((240, 225, 470, 285), 16), shaft)
    part(i, rrect((370, 270, 405, 350), 8), shaft, 8)
    part(i, rrect((430, 270, 465, 325), 8), shaft, 8)


def car_key(i):
    part(i, rrect((60, 150, 280, 362), 60), BLACK)
    part(i, ell((110, 210, 180, 280)), RED, 8, False)
    part(i, rrect((265, 228, 465, 284), 14), STEEL)
    part(i, rrect((390, 270, 440, 310), 8), STEEL, 8)


def safe_key(i):
    _key(i, BRASS, BRASS)


def key_site(i):
    _key(i, RED, STEEL)


def map_stash(i):
    part(i, poly([(60, 130), (190, 90), (322, 130), (452, 90), (452, 390), (322, 430), (190, 390), (60, 430)]), TAN)
    part(i, line([(190, 100), (190, 385)], 10), BROWN, 0, False)
    part(i, line([(322, 135), (322, 420)], 10), BROWN, 0, False)
    part(i, line([(350, 190), (420, 270)], 30), RED, 0, False)
    part(i, line([(420, 190), (350, 270)], 30), RED, 0, False)


def note(i):
    part(i, poly([(110, 56), (340, 56), (410, 130), (410, 460), (110, 460)]), WHITE)
    part(i, poly([(340, 56), (340, 130), (410, 130)]), STEEL, 8, False)
    for y in (180, 240, 300, 360):
        part(i, rrect((150, y, 370, y + 22), 8), DARK, 0, False)


def unique_medal(i):
    part(i, poly([(150, 40), (240, 40), (290, 220), (220, 240)]), RED)
    part(i, poly([(362, 40), (272, 40), (222, 220), (292, 240)]), BLUE)
    part(i, ell((146, 210, 366, 430)), BRASS)
    part(i, poly([(256, 250), (278, 306), (338, 308), (290, 344), (308, 402), (256, 368), (204, 402), (222, 344), (174, 308), (234, 306)]), YELLOW, 8, False)


def unique_violin(i):
    part(i, rrect((238, 30, 274, 220), 10), BLACK)
    part(i, ell((150, 170, 362, 330)), BROWN)
    part(i, ell((120, 260, 392, 480)), BROWN)
    part(i, rrect((244, 120, 268, 420), 6), BLACK, 0, False)
    part(i, rrect((200, 370, 312, 394), 6), TAN, 6, False)


def unique_compass(i):
    part(i, ell((216, 30, 296, 110)), BRASS)
    part(i, ell((66, 80, 446, 460)), BRASS)
    part(i, ell((106, 120, 406, 420)), WHITE, 8, False)
    part(i, poly([(256, 150), (300, 270), (212, 270)]), RED, 8, False)
    part(i, poly([(256, 390), (300, 270), (212, 270)]), DARK, 8, False)


def _mag(i, height, band):
    part(i, poly([(160, 70), (320, 70), (380, 70 + height), (215, 70 + height)]), ((86, 92, 104), (40, 44, 52)))
    part(i, rrect((160, 70, 320, 124), 8), BRASS, 8)
    part(i, rrect((215, 60 + height, 395, 96 + height), 8), band, 8)


def mag_pistol(i):
    _mag(i, 270, DARK)


def mag_smg(i):
    _mag(i, 330, ORANGE)


def mag_rifle(i):
    _mag(i, 370, OLIVE)


# ---------------------------------------------------------------- categorías (si falta el icono propio)
def cat_generic(color_pair, shape):
    def draw(i):
        part(i, shape, color_pair)
    return draw


ICONS = {
    "food_can": food_can, "food_bar": food_bar, "food_meal": food_meal, "water_bottle": water_bottle, "soda": soda,
    "bandage": bandage, "painkillers": painkillers, "medkit": medkit, "antibiotics": antibiotics,
    "fuel_can": fuel_can, "tools": tools, "scrap": scrap, "planks": planks, "car_parts": car_parts,
    "engine_part": engine_part, "spark_plugs": spark_plugs, "oil_filter": oil_filter, "engine_oil": engine_oil,
    "fan_belt": fan_belt, "car_battery": car_battery, "tyre": tyre, "wires": wires, "duct_tape": duct_tape,
    "bolts": bolts, "metal_sheet": metal_sheet, "circuits": circuits, "radio": radio, "flashlight": flashlight, "lighter": lighter,
    "ammo_pistol": ammo_pistol, "ammo_smg": ammo_smg, "ammo_shotgun": ammo_shotgun, "ammo_rifle": ammo_rifle,
    "ammo_sniper": ammo_sniper, "att_suppressor": att_suppressor, "att_scope": att_scope, "att_holo": att_holo,
    "att_grip": att_grip, "att_light": att_light, "att_mag": att_mag, "garment": garment, "cloth_jacket": cloth_jacket,
    "cloth_vest": cloth_vest, "bag_small": bag_small, "bag_medium": bag_medium, "bag_large": bag_large,
    "keycard": keycard, "mil_case": mil_case,
    "gun_kit": gun_kit, "gun_parts": gun_parts, "gun_case": gun_case, "jewels": jewels, "watch": watch,
    "figurine": figurine, "photo": photo, "briefcase": briefcase, "car_key": car_key, "safe_key": safe_key,
    "key_site": key_site, "map_stash": map_stash, "note": note, "unique_medal": unique_medal,
    "unique_violin": unique_violin, "unique_compass": unique_compass, "mag_pistol": mag_pistol,
    "mag_smg": mag_smg, "mag_rifle": mag_rifle,
    "wpn_pistol": wpn_pistol, "wpn_smg": wpn_smg, "wpn_rifle": wpn_rifle, "wpn_mg": wpn_mg,
    "wpn_shotgun": wpn_shotgun, "wpn_sniper": wpn_sniper, "wpn_heavy": wpn_heavy, "wpn_melee": wpn_melee,
    # Categorías: reutilizan un icono representativo.
    "cat_Weapon": wpn_pistol, "cat_Ammo": ammo_pistol, "cat_Attachment": att_scope, "cat_Clothing": cloth_jacket,
    "cat_Backpack": bag_medium, "cat_Medicine": medkit, "cat_Food": food_can, "cat_Drink": water_bottle,
    "cat_Fuel": fuel_can, "cat_Tool": tools, "cat_Building": planks, "cat_Scrap": scrap, "cat_Mechanical": engine_part,
    "cat_Electronic": circuits, "cat_Gear": flashlight, "cat_Special": mil_case,
}


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    made = []
    for name, fn in ICONS.items():
        img = canvas()
        fn(img)
        finish(img, name)
        made.append(name)
    print(f"{len(made)} iconos en {OUT}")
    if "--sheet" in sys.argv:
        cols = 9
        rows = (len(made) + cols - 1) // cols
        sheet = Image.new("RGBA", (cols * 140, rows * 140), (38, 40, 46, 255))
        for n, name in enumerate(made):
            icon = Image.open(OUT / f"{name}.png")
            sheet.alpha_composite(icon, ((n % cols) * 140 + 6, (n // cols) * 140 + 6))
        sheet.save(OUT.parent / "iconos-hoja.png")


if __name__ == "__main__":
    main()
