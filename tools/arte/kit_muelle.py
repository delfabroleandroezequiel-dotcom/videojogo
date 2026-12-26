"""Recorta y prepara las piezas Pro del muelle: Referencias/PixelLab/MuelleKit/Pro -> assets/sprites/deco/MuelleKit.
uso: py tools/arte/kit_muelle.py"""
import os
from PIL import Image, ImageOps
D, K = "Referencias/PixelLab/MuelleKit/Pro/", "assets/sprites/deco/MuelleKit/"
os.makedirs(K, exist_ok=True)
A = lambda n: Image.open(D + n + ".png").convert("RGBA")

# tira del piso: tramo central + su espejo, así repite sin costura
p = A("Piso_1").crop((10, 13, 114, 39)); t = Image.new("RGBA", (208, 26))
t.paste(p, (0, 0)); t.paste(ImageOps.mirror(p), (104, 0)); t.save(K + "Piso.png")
A("Pilotes_0").crop((0, 1, 128, 128)).save(K + "Pilotes.png")
A("Pilotes_0").crop((0, 1, 25, 128)).save(K + "Poste.png")
A("Escalera_0").save(K + "Escalera.png")
g = A("Grua_0"); px = g.load()            # sin la polea que cuelga: ahí va la carga que se mueve
for y in range(30, 122):
    for x in range(222, 256): px[x, y] = (0, 0, 0, 0)
g.save(K + "Grua.png")
for n in ("Barco_0", "Naufragio_0", "Faro_0", "Islote_0", "Bote_1", "Bote_3", "Carga_2", "Farol_0", "Secadero_0", "Secadero_3"):
    A(n).save(K + n.replace("_0", "") + ".png")
# lo que apoya en el piso va de frente, sin caras de arriba ni de costado (corrección del autor, 2026-12-22)
for n in ("Casa_0", "Galpon_0", "Puesto_1", "Puesto_3"): A("Frontal/" + n).save(K + n.replace("_0", "") + ".png")
a, b = A("Frontal/CosasA_0"), A("Frontal/CosasB_0")
for n, h, caja in (("Cajones", a, (4, 8, 86, 88)), ("Barril", a, (104, 24, 152, 88)), ("Barriles", a, (168, 24, 256, 88)), ("Bolsas", a, (4, 108, 82, 166)),
                   ("Balde", a, (106, 118, 150, 166)), ("Cajon", a, (190, 120, 236, 166)), ("Bolardo", b, (0, 10, 82, 78)), ("Canasto", b, (176, 10, 254, 78)),
                   ("Red", b, (0, 110, 86, 158)), ("Ancla", b, (102, 94, 178, 206)), ("Pescado", b, (176, 110, 254, 156))):
    q = h.crop(caja); q = q.crop(q.getbbox())
    if n.startswith("Barril"):            # sin tapa vista de arriba: se corta el óvalo y se cierra con el contorno
        q = q.crop((0, 5, q.width, q.height)); x = q.load()
        for c in range(q.width):
            if x[c, 0][3] > 0: x[c, 0] = (14, 11, 10, 255)
    q.save(K + n + ".png")
