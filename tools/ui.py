"""Genera los recursos visuales de la interfaz en assets/ui/ (PNG blancos con transparencia: el juego los tiñe).

- slot.png / ring.png / glow.png: casilla redondeada, su borde y su resplandor de selección.
- mannequin.png: silueta del personaje para el panel de equipo.
- si_<hueco>.png: icono de cada hueco de equipo (gorro, gafas, camiseta...).
- ic_*.png (iconos 40 px del HUD), hud_c_*.png (esquinas de tarjeta), bar_bg/bar_fill.png (barras).
- save.png (indicador de guardado) y mi_*.png (iconos del menú de partida).
Uso: python -I tools/ui.py
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "assets" / "ui"
K = 4  # supersampling


def new(w, h):
    return Image.new("RGBA", (w * K, h * K), (0, 0, 0, 0))


def save(img, name, size):
    img.resize(size, Image.LANCZOS).save(OUT / f"{name}.png", optimize=True)


def slot():
    s = 128
    img = new(s, s)
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([4 * K, 4 * K, (s - 4) * K, (s - 4) * K], radius=18 * K, fill=255)
    grad = Image.new("RGBA", img.size)
    gd = ImageDraw.Draw(grad)
    for y in range(img.size[1]):
        v = int(255 - 38 * y / img.size[1])
        gd.line([(0, y), (img.size[0], y)], fill=(v, v, v, 255))
    img.paste(grad, (0, 0), mask)
    save(img, "slot", (s, s))


def ring():
    s = 128
    img = new(s, s)
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([4 * K, 4 * K, (s - 4) * K, (s - 4) * K], radius=18 * K, outline=(255, 255, 255, 255), width=4 * K)
    save(img, "ring", (s, s))


def glow():
    s = 160
    img = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rounded_rectangle([30, 30, s - 30, s - 30], radius=26, fill=(255, 255, 255, 255))
    img = img.filter(ImageFilter.GaussianBlur(14))
    img.save(OUT / "glow.png", optimize=True)


def mannequin():
    w, h = 260, 560
    img = new(w, h)
    mask = Image.new("L", img.size, 0)
    d = ImageDraw.Draw(mask)
    c = w * K // 2
    d.ellipse([c - 44 * K, 8 * K, c + 44 * K, 104 * K], fill=255)                        # cabeza
    d.rounded_rectangle([c - 18 * K, 96 * K, c + 18 * K, 130 * K], radius=10 * K, fill=255)  # cuello
    d.rounded_rectangle([c - 100 * K, 122 * K, c + 100 * K, 330 * K], radius=46 * K, fill=255)  # torso
    d.rounded_rectangle([c - 134 * K, 132 * K, c - 92 * K, 360 * K], radius=21 * K, fill=255)   # brazo i
    d.rounded_rectangle([c + 92 * K, 132 * K, c + 134 * K, 360 * K], radius=21 * K, fill=255)   # brazo d
    d.rounded_rectangle([c - 84 * K, 300 * K, c - 6 * K, 540 * K], radius=30 * K, fill=255)     # pierna i
    d.rounded_rectangle([c + 6 * K, 300 * K, c + 84 * K, 540 * K], radius=30 * K, fill=255)     # pierna d
    grad = Image.new("RGBA", img.size)
    gd = ImageDraw.Draw(grad)
    for y in range(img.size[1]):
        v = int(255 - 70 * y / img.size[1])
        gd.line([(0, y), (img.size[0], y)], fill=(v, v, v, 255))
    img.paste(grad, (0, 0), mask)
    save(img, "mannequin", (w, h))


# ---- iconos de hueco (monocromos, 96 px) -------------------------------------------------
def icon(name, draw, s=96):
    img = new(s, s)
    d = ImageDraw.Draw(img)
    draw(d, lambda v: v * K)
    save(img, name, (s, s))


W = (255, 255, 255, 255)


def hat(d, u):
    d.pieslice([u(18), u(26), u(78), u(86)], 180, 360, fill=W)
    d.rounded_rectangle([u(10), u(54), u(86), u(66)], radius=u(6), fill=W)


def glasses(d, u):
    d.ellipse([u(10), u(34), u(44), u(64)], outline=W, width=u(5))
    d.ellipse([u(52), u(34), u(86), u(64)], outline=W, width=u(5))
    d.line([u(44), u(46), u(52), u(46)], fill=W, width=u(5))


def mask(d, u):
    d.rounded_rectangle([u(22), u(22), u(74), u(76)], radius=u(24), fill=W)
    d.ellipse([u(34), u(46), u(46), u(60)], fill=(0, 0, 0, 0))
    d.ellipse([u(50), u(46), u(62), u(60)], fill=(0, 0, 0, 0))


def top(d, u):
    d.polygon([(u(30), u(16)), (u(42), u(12)), (u(48), u(24)), (u(54), u(12)), (u(66), u(16)), (u(90), u(34)), (u(80), u(50)),
               (u(70), u(44)), (u(70), u(84)), (u(26), u(84)), (u(26), u(44)), (u(16), u(50)), (u(6), u(34))], fill=W)


def vest(d, u):
    d.polygon([(u(26), u(14)), (u(42), u(12)), (u(48), u(28)), (u(54), u(12)), (u(70), u(14)), (u(76), u(84)), (u(20), u(84))], fill=W)
    d.rounded_rectangle([u(28), u(56), u(46), u(74)], radius=u(3), fill=(0, 0, 0, 0))
    d.rounded_rectangle([u(50), u(56), u(68), u(74)], radius=u(3), fill=(0, 0, 0, 0))


def pants(d, u):
    d.polygon([(u(24), u(10)), (u(72), u(10)), (u(78), u(88)), (u(55), u(88)), (u(48), u(40)), (u(41), u(88)), (u(18), u(88))], fill=W)


def shoes(d, u):
    d.polygon([(u(14), u(30)), (u(40), u(30)), (u(44), u(56)), (u(84), u(62)), (u(84), u(78)), (u(14), u(78))], fill=W)


def backpack(d, u):
    d.rounded_rectangle([u(24), u(20), u(72), u(86)], radius=u(18), fill=W)
    d.rounded_rectangle([u(34), u(8), u(62), u(28)], radius=u(8), outline=W, width=u(5))
    d.rounded_rectangle([u(32), u(54), u(64), u(76)], radius=u(6), fill=(0, 0, 0, 0))


def watch(d, u):
    d.rounded_rectangle([u(34), u(6), u(62), u(90)], radius=u(8), fill=W)
    d.ellipse([u(22), u(28), u(74), u(68)], fill=(0, 0, 0, 0))
    d.ellipse([u(24), u(26), u(72), u(70)], outline=W, width=u(6))
    d.line([u(48), u(48), u(48), u(36)], fill=W, width=u(4))
    d.line([u(48), u(48), u(58), u(52)], fill=W, width=u(4))


def ears(d, u):
    d.ellipse([u(34), u(46), u(62), u(74)], outline=W, width=u(7))
    d.line([u(48), u(46), u(48), u(18)], fill=W, width=u(6))


def accessory(d, u):
    d.polygon([(u(48), u(10)), (u(80), u(40)), (u(48), u(86)), (u(16), u(40))], fill=W)


def gloves(d, u):
    d.rounded_rectangle([u(26), u(40), u(72), u(84)], radius=u(10), fill=W)
    for x in (28, 38, 48, 58):
        d.rounded_rectangle([u(x), u(14), u(x + 9), u(48)], radius=u(5), fill=W)


def gun(d, u):
    d.rounded_rectangle([u(8), u(30), u(88), u(48)], radius=u(5), fill=W)
    d.polygon([(u(22), u(46)), (u(46), u(46)), (u(40), u(84)), (u(24), u(84))], fill=W)


def melee(d, u):
    d.polygon([(u(16), u(80)), (u(24), u(88)), (u(80), u(32)), (u(72), u(24))], fill=W)
    d.polygon([(u(70), u(22)), (u(86), u(8)), (u(90), u(12)), (u(76), u(30))], fill=W)


def torch(d, u):
    d.rounded_rectangle([u(12), u(36), u(60), u(60)], radius=u(6), fill=W)
    d.polygon([(u(60), u(30)), (u(80), u(30)), (u(86), u(66)), (u(60), u(66))], fill=W)


def thrown(d, u):
    d.ellipse([u(24), u(30), u(72), u(84)], fill=W)
    d.rounded_rectangle([u(38), u(14), u(58), u(36)], radius=u(5), fill=W)
    d.line([u(58), u(18), u(78), u(12)], fill=W, width=u(5))


SLOT_ICONS = {
    "si_hat": hat, "si_glasses": glasses, "si_mask": mask, "si_top": top, "si_vest": vest, "si_pants": pants,
    "si_shoes": shoes, "si_backpack": backpack, "si_watch": watch, "si_ears": ears, "si_accessory": accessory,
    "si_gloves": gloves, "si_gun": gun, "si_melee": melee, "si_torch": torch, "si_thrown": thrown,
}


def save_icon(d, u):
    """Disquete: cuerpo con esquina cortada, ventana de metal arriba y etiqueta abajo (huecos transparentes)."""
    d.polygon([(u(14), u(14)), (u(70), u(14)), (u(82), u(26)), (u(82), u(82)), (u(14), u(82))], fill=W)
    d.rectangle([u(28), u(14), u(64), u(36)], fill=(0, 0, 0, 0))
    d.rectangle([u(54), u(18), u(60), u(32)], fill=W)
    d.rounded_rectangle([u(24), u(52), u(72), u(82)], radius=u(3), fill=(0, 0, 0, 0))
    d.rectangle([u(30), u(60), u(66), u(64)], fill=W)
    d.rectangle([u(30), u(70), u(60), u(74)], fill=W)


def play_icon(d, u):
    d.polygon([(u(26), u(16)), (u(78), u(48)), (u(26), u(80))], fill=W)


def load_icon(d, u):
    d.polygon([(u(48), u(66)), (u(24), u(40)), (u(40), u(40)), (u(40), u(14)), (u(56), u(14)), (u(56), u(40)), (u(72), u(40))], fill=W)
    d.rounded_rectangle([u(16), u(72), u(80), u(82)], radius=u(4), fill=W)


def person_icon(d, u):
    d.ellipse([u(32), u(12), u(64), u(44)], fill=W)
    d.rounded_rectangle([u(18), u(50), u(78), u(86)], radius=u(16), fill=W)


def new_icon(d, u):
    d.rounded_rectangle([u(40), u(14), u(56), u(82)], radius=u(5), fill=W)
    d.rounded_rectangle([u(14), u(40), u(82), u(56)], radius=u(5), fill=W)


def car_icon(d, u):
    d.rounded_rectangle([u(10), u(46), u(86), u(72)], radius=u(8), fill=W)
    d.polygon([(u(24), u(48)), (u(34), u(28)), (u(62), u(28)), (u(74), u(48))], fill=W)
    for cx in (28, 68):
        d.ellipse([u(cx - 9), u(62), u(cx + 9), u(80)], fill=(0, 0, 0, 0))
        d.ellipse([u(cx - 6), u(65), u(cx + 6), u(77)], fill=W)


def help_icon(d, u):
    d.arc([u(26), u(12), u(70), u(52)], 180, 400, fill=W, width=u(9))
    d.line([u(60), u(44), u(48), u(58), u(48), u(66)], fill=W, width=u(9))
    d.ellipse([u(42), u(74), u(56), u(88)], fill=W)


MENU_ICONS = {
    "save": save_icon, "mi_play": play_icon, "mi_load": load_icon, "mi_person": person_icon,
    "mi_new": new_icon, "mi_car": car_icon, "mi_help": help_icon,
}


# ---- HUD de supervivencia: iconos 40 px, esquinas de tarjeta y barras ---------------------
def drop_icon(d, u):
    d.ellipse([u(9), u(14), u(31), u(36)], fill=W)
    d.polygon([(u(20), u(3)), (u(10.5), u(21)), (u(29.5), u(21))], fill=W)
    d.ellipse([u(13), u(23), u(18), u(30)], fill=(0, 0, 0, 0))


def food_icon(d, u):
    d.ellipse([u(14), u(4), u(36), u(24)], fill=W)
    d.line([u(19), u(19), u(9), u(30)], fill=W, width=u(5))
    d.ellipse([u(3), u(27), u(11), u(35)], fill=W)
    d.ellipse([u(8), u(31), u(16), u(39)], fill=W)


def heart_icon(d, u):
    d.ellipse([u(5), u(6), u(21), u(22)], fill=W)
    d.ellipse([u(19), u(6), u(35), u(22)], fill=W)
    d.polygon([(u(6), u(17)), (u(34), u(17)), (u(20), u(36))], fill=W)


def weight_icon(d, u):
    d.arc([u(13), u(3), u(27), u(19)], 180, 360, fill=W, width=u(3))
    d.rounded_rectangle([u(7), u(12), u(33), u(37)], radius=u(7), fill=W)
    d.rounded_rectangle([u(14), u(24), u(26), u(30)], radius=u(2), fill=(0, 0, 0, 0))


def medicine_icon(d, u):
    d.rounded_rectangle([u(15), u(4), u(25), u(36)], radius=u(3), fill=W)
    d.rounded_rectangle([u(4), u(15), u(36), u(25)], radius=u(3), fill=W)


def fuel_icon(d, u):
    d.rounded_rectangle([u(6), u(10), u(30), u(37)], radius=u(4), fill=W)
    d.polygon([(u(20), u(10)), (u(34), u(4)), (u(34), u(10)), (u(26), u(14))], fill=W)
    d.rounded_rectangle([u(11), u(15), u(19), u(21)], radius=u(2), fill=(0, 0, 0, 0))
    d.rectangle([u(11), u(27), u(25), u(30)], fill=(0, 0, 0, 0))


def shield_icon(d, u):
    d.polygon([(u(20), u(3)), (u(34), u(8)), (u(34), u(21)), (u(20), u(37)), (u(6), u(21)), (u(6), u(8))], fill=W)
    d.polygon([(u(20), u(9)), (u(28), u(12)), (u(28), u(20)), (u(20), u(30))], fill=(0, 0, 0, 0))


def coin_icon(d, u):
    d.ellipse([u(4), u(4), u(36), u(36)], fill=W)
    d.ellipse([u(9), u(9), u(31), u(31)], fill=(0, 0, 0, 0))
    d.ellipse([u(13), u(13), u(27), u(27)], fill=W)


def gear_icon(d, u):
    import math
    for i in range(8):
        a = math.radians(i * 45)
        cx, cy = 20 + 13 * math.cos(a), 20 + 13 * math.sin(a)
        d.ellipse([u(cx - 3.5), u(cy - 3.5), u(cx + 3.5), u(cy + 3.5)], fill=W)
    d.ellipse([u(8), u(8), u(32), u(32)], fill=W)
    d.ellipse([u(15), u(15), u(25), u(25)], fill=(0, 0, 0, 0))


HUD_ICONS = {
    "ic_drop": drop_icon, "ic_food": food_icon, "ic_heart": heart_icon, "ic_weight": weight_icon,
    "ic_medicine": medicine_icon, "ic_fuel": fuel_icon, "ic_shield": shield_icon, "ic_coin": coin_icon,
    "ic_engine": gear_icon,
}


def hud_corners():
    """Cuatro esquinas redondeadas (radio 10) de las tarjetas del HUD: se rellenan con rectángulos."""
    r = 10
    img = new(r, r)
    ImageDraw.Draw(img).ellipse([0, 0, 2 * r * K - 1, 2 * r * K - 1], fill=(255, 255, 255, 255))
    for name, flips in {"tl": (), "tr": (Image.FLIP_LEFT_RIGHT,), "bl": (Image.FLIP_TOP_BOTTOM,),
                        "br": (Image.FLIP_LEFT_RIGHT, Image.FLIP_TOP_BOTTOM)}.items():
        c = img
        for f in flips:
            c = c.transpose(f)
        save(c, f"hud_c_{name}", (r, r))


def hud_bars():
    """Barra redondeada: fondo liso y relleno con un brillo suave arriba (se tiñe por código)."""
    w, h = 128, 12
    bg = new(w, h)
    ImageDraw.Draw(bg).rounded_rectangle([0, 0, w * K - 1, h * K - 1], radius=h * K // 2, fill=(255, 255, 255, 255))
    save(bg, "bar_bg", (w, h))
    fill = new(w, h)
    mask = Image.new("L", fill.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, w * K - 1, h * K - 1], radius=h * K // 2, fill=255)
    grad = Image.new("RGBA", fill.size)
    gd = ImageDraw.Draw(grad)
    for y in range(fill.size[1]):
        v = int(255 - 60 * y / fill.size[1])
        gd.line([(0, y), (fill.size[0], y)], fill=(v, v, v, 255))
    fill.paste(grad, (0, 0), mask)
    save(fill, "bar_fill", (w, h))


def hud_sheet():
    """Hoja de comprobación visual (solo con la variable UI_SHEET)."""
    import os
    path = os.environ.get("UI_SHEET")
    if not path:
        return
    sheet = Image.new("RGBA", (460, 130), (24, 28, 36, 255))
    for i, name in enumerate(HUD_ICONS):
        im = Image.open(OUT / f"{name}.png")
        tint = Image.new("RGBA", im.size, (217, 164, 65, 255))
        tint.putalpha(im.getchannel("A"))
        sheet.alpha_composite(tint, (10 + i * 48, 8))
    bg = Image.open(OUT / "bar_bg.png"); fl = Image.open(OUT / "bar_fill.png")
    for j, col in enumerate(((220, 70, 60), (110, 190, 120), (60, 150, 220))):
        t = Image.new("RGBA", bg.size, (0, 0, 0, 160)); t.putalpha(bg.getchannel("A").point(lambda a: a * 160 // 255))
        sheet.alpha_composite(t, (10, 60 + j * 20))
        f = fl.copy(); f = f.resize((int(128 * (0.4 + 0.25 * j)), 12))
        tf = Image.new("RGBA", f.size, col + (255,))
        tf.putalpha(f.getchannel("A")); 
        sheet.alpha_composite(tf, (10, 60 + j * 20))
    for i, n in enumerate(("tl", "tr", "bl", "br")):
        im = Image.open(OUT / f"hud_c_{n}.png")
        sheet.alpha_composite(im, (200 + i * 12, 70))
    sheet.resize((920, 260), Image.NEAREST).save(path)


def dpad(name, active):
    """Cruceta de 4 brazos; el brazo `active` (up/down/left/right) opaco, el resto alfa ~90."""
    s = 96
    img = new(s, s)
    d = ImageDraw.Draw(img)
    u = lambda v: v * K
    arms = {
        "up": [34, 6, 62, 40],
        "down": [34, 56, 62, 90],
        "left": [6, 34, 40, 62],
        "right": [56, 34, 90, 62],
    }
    for arm, box in arms.items():
        alpha = 255 if active is None or arm == active else 90
        d.rounded_rectangle([u(v) for v in box], radius=u(7), fill=(255, 255, 255, alpha))
    # centro de la cruz, siempre opaco en la variante sin resaltar y atenuado en las demás
    d.rounded_rectangle([u(34), u(34), u(62), u(62)], radius=u(4), fill=(255, 255, 255, 255 if active is None else 90))
    save(img, name, (s, s))


def stick(name):
    """Stick izquierdo pulsado (L3): círculo exterior con ranura y punto central."""
    s = 96
    img = new(s, s)
    d = ImageDraw.Draw(img)
    u = lambda v: v * K
    d.ellipse([u(10), u(10), u(86), u(86)], outline=(255, 255, 255, 255), width=int(u(7)))
    d.ellipse([u(30), u(30), u(66), u(66)], fill=(255, 255, 255, 255))
    d.ellipse([u(40), u(40), u(56), u(56)], fill=(0, 0, 0, 0))
    save(img, name, (s, s))


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    stick("stick_l")
    dpad("dpad", None)
    for direction in ("up", "down", "left", "right"):
        dpad(f"dpad_{direction}", direction)
    slot()
    ring()
    glow()
    mannequin()
    for name, fn in {**SLOT_ICONS, **MENU_ICONS}.items():
        icon(name, fn)
    for name, fn in HUD_ICONS.items():
        icon(name, fn, 40)
    hud_corners()
    hud_bars()
    hud_sheet()
    print(f"{len(list(OUT.glob('*.png')))} recursos en {OUT}")


if __name__ == "__main__":
    main()
