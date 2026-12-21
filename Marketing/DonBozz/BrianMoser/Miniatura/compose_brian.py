"""Miniatura de Brian Moser: misma fórmula que Trinity/Chavo v2 (fondo desenfocado, antes en gris
-> flecha ROJA -> después a color, recortes con borde blanco). Izquierda: Rudy, el novio perfecto (gris).
Derecha: Brian sin máscara en el porche de Laura Moser (color). Fondo: la mesa envuelta en plástico.
Uso: py -3.12 compose_brian.py  (desde esta carpeta)"""
import os
HERE = os.path.dirname(os.path.abspath(__file__))
lib = os.path.join(HERE, "..", "..", "Chavo", "Miniatura", "v2", "herramientas", "compose_chavo.py")
src = open(lib, encoding="utf-8").read().split("R = V2 +")[0]
ns = {"__name__": "compose_lib", "sys": __import__("sys")}
ns["sys"].argv = ["x", HERE]
exec(src, ns)
H = 720
R = os.path.join(HERE, "recortes")
CU = os.path.join(HERE, "cuadros")
rudy = ns["gray"](ns["outlined"](os.path.join(R, "rudy_lab.png"), scale=1.0, outline=12, dark=4))
brian = ns["pop"](ns["outlined"](os.path.join(R, "brian_porche.png"), scale=1.0, outline=12, dark=4), sat=1.15, con=1.1)
RED = (225, 30, 30)
from PIL import Image, ImageFilter


def flecha(alto, angulo, borde=10, filo=4, color=(225, 30, 30)):
    """Flecha de pincel de Wikimedia Commons (CC0, ver flecha/FUENTE.txt) en rojo con borde blanco y filo oscuro."""
    a = Image.open(os.path.join(HERE, "flecha", "Curved_solid_arrow.png")).convert("RGBA").getchannel("A")
    a = a.crop(a.getbbox()).rotate(angulo, resample=Image.BICUBIC, expand=True)
    a = a.crop(a.getbbox())
    a = a.resize((round(a.width * alto / a.height), alto), Image.LANCZOS)
    pad = borde + filo + 4
    m = Image.new("L", (a.width + 2 * pad, a.height + 2 * pad), 0); m.paste(a, (pad, pad))
    blanco = m.filter(ImageFilter.MaxFilter(2 * borde + 1))
    out = Image.new("RGBA", m.size, (0, 0, 0, 0))
    if filo:
        out.paste((20, 20, 20, 255), (0, 0), blanco.filter(ImageFilter.MaxFilter(2 * filo + 1)))
    out.paste((255, 255, 255, 255), (0, 0), blanco)
    out.paste(color + (255,), (0, 0), m)
    return out


# C (2026-12-21): el usuario pidió la cara de Dexter visible -> fondo nítido y centrado, Rudy y Brian abiertos a los costados.
# Flecha bajada de internet en lugar de la dibujada a mano ("bajate alguna flecha menos cutre").
for name, bg, focus, zoom, blur, dark in (("C", "casa_1335.png", (0.0, 0.15), 1.05, 0.8, 0.9),):
    c = ns["bg_scene"](os.path.join(CU, bg), blur=blur, dark=dark, focus=focus, zoom=zoom).convert("RGBA")
    ns["place"](c, brian, height=780, x=600, bottom=H + 40)  # borde recto del pelo fuera del cuadro
    ns["place"](c, rudy, height=560, x=-110, bottom=H + 16)
    f = flecha(175, -62, borde=8, filo=0)
    c.alpha_composite(f, (c.width // 2 - f.width // 2 - 10, H - f.height - 12))
    c.convert("RGB").save(os.path.join(HERE, f"Miniatura_Brian_{name}.png"))
    c.convert("RGB").save(os.path.join(HERE, f"Miniatura_Brian_{name}.jpg"), quality=92)
    c.convert("RGB").resize((320, 180)).save(os.path.join(HERE, f"preview_{name}.png"))
print("ok")
