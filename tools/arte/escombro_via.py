"""EscombroVia.png: el escombro que se salta en la carrera de vagoneta (2026-12-23). Apila pedazos de
Escombros.png en un montículo del alto real de la zona de daño, más claro y con filo cálido, para que
no se confunda con nada. usar: python tools/arte/escombro_via.py"""
from PIL import Image, ImageEnhance
K = "assets/sprites/deco/MinaKit/"
e = Image.open(K + "Escombros.png").convert("RGBA")
W, H = 84, 56
im = Image.new("RGBA", (W, H))
def pon(x0, x1, x, sube, espejo=False):
    p = e.crop((x0, 12, x1, 41))
    if espejo: p = p.transpose(Image.FLIP_LEFT_RIGHT)
    im.alpha_composite(p, (x, H - 2 - 29 - sube))
pon(138, 165, 29, 23)                       # la roca grande, arriba
pon(48, 73, 16, 14); pon(174, 202, 42, 13)  # tablas que asoman a los costados
pon(100, 142, 21, 10)                       # relleno del medio
pon(28, 68, 2, 0); pon(188, 228, 42, 0)     # la base, con las puntas que se afinan
pon(138, 165, 30, 0)
px = im.load()
for x in range(W):  # los huecos de adentro se tapan con sombra
    ys = [y for y in range(H) if px[x, y][3] > 128]
    if ys:
        for y in range(min(ys), H - 2):
            if px[x, y][3] <= 128: px[x, y] = (14, 13, 18, 255)
rgb = ImageEnhance.Brightness(im.convert("RGB")).enhance(1.55)
rgb.putalpha(im.getchannel("A").point(lambda a: 255 if a > 128 else 0))
im = rgb; px = im.load(); out = im.copy(); o = out.load()
for x in range(W):
    for y in range(H - 2):
        if px[x, y][3] == 0 and any(0 <= x+a < W and 0 <= y+b < H and px[x+a, y+b][3] for a, b in ((1,0),(-1,0),(0,1))):
            o[x, y] = (232, 152, 74, 255)
out.save(K + "EscombroVia.png"); print(out.getbbox())
