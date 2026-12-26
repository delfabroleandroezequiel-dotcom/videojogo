"""Miniatura de Hank (Don Bozz #8): fórmula de Brian C. Izquierda: Hank con el libro (gris) -> flecha roja -> derecha: Hank en el
desierto, 4:06 de fnr2SaMMGPk (color). Fondo: A Walter nítido (4:45), B la mesa del desierto con Walter recortado."""
import os, sys
ARGS = list(sys.argv)
H0 = os.path.dirname(os.path.abspath(__file__)); DB = os.path.join(H0, "..", "..")
src = open(os.path.join(DB, "Chavo/Miniatura/v2/herramientas/compose_chavo.py"), encoding="utf-8").read().split("R = V2 +")[0]
ns = {"__name__": "lib"}; sys.argv = ["x", H0]; exec(src, ns)
s2 = open(os.path.join(DB, "BrianMoser/Miniatura/compose_brian.py"), encoding="utf-8").read()
fl = "from PIL import Image, ImageFilter\n" + s2[s2.index("def flecha"):s2.index("# C (2026")]
n2 = {"os": os, "HERE": os.path.join(DB, "BrianMoser/Miniatura")}; exec(fl, n2)
from PIL import Image
R = os.path.join(H0, "recortes"); CU = os.path.join(H0, "cuadros")
O = lambda f, sc, **k: ns["outlined"](os.path.join(R, f), scale=sc, outline=12, dark=4, **k)
libro = ns["gray"](O("hank_libro_r.png", 1.9), 1.25)
desierto = ns["pop"](O("hank_246.png", 0.74), sat=1.12, con=1.12)
walter = ns["pop"](O("walter_desierto.png", 1.6), sat=1.1, con=1.05)
def base(bg, **k): return ns["bg_scene"](os.path.join(CU, bg), **k).convert("RGBA")
def fin(c, n, fx=478, fy=560, alto=140):
    f = n2["flecha"](alto, -62, borde=8, filo=0); c.alpha_composite(f, (fx, fy))
    c = c.convert("RGB"); c.save(os.path.join(H0, f"Miniatura_Hank_{n}.png")); c.save(os.path.join(H0, f"Miniatura_Hank_{n}.jpg"), quality=92); return c
def pon(c, im, x, y):
    t = Image.new("RGBA", c.size); t.paste(im, (x, y)); c.alpha_composite(t)
WAL = ARGS[1] if len(ARGS) > 1 else "c285.png"
def capa(c, x=700):
    # recorte propio: la cara empieza ~490 px adentro del cuadro original; se saca la franja vacía
    d = desierto.crop(desierto.getbbox()); pon(c, d, x, -18)
out = []
c = base(WAL, blur=0.8, dark=0.95, focus=(1.0, 0.22), zoom=1.4); capa(c); ns["place"](c, libro, height=400, x=-60, bottom=732); out.append(fin(c, "A"))
c = base("c294.png", blur=3, dark=0.9, focus=(0.6, 0.0), zoom=1.2); ns["place"](c, walter, height=660, x=50, bottom=752); capa(c); ns["place"](c, libro, height=360, x=-60, bottom=732); out.append(fin(c, "B", 440, 575, 130))
S = Image.new("RGB", (1290, 730), (24, 24, 24))
for i, im in enumerate(out):
    S.paste(im.resize((640, 360), Image.LANCZOS), (i % 2 * 650, i // 2 * 370)); S.paste(im.resize((168, 94), Image.LANCZOS), (i * 190 + 660, 400))
w = Image.open(os.path.join(CU, WAL)).convert("RGB"); w.thumbnail((400, 225)); S.paste(w, (660, 500))
S.save(os.path.join(H0, "cuadros/_rev.png"))
