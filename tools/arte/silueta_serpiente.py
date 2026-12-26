"""Serpiente de la carrera en silueta (2026-12-23, elegida por el autor: el arte original se veía "muy IA").
De cada cuadro original saca dos, en píxel grueso (la mitad de resolución, guardados al doble):
  Silueta/<cuadro>.png  el cuerpo casi negro, con la panza apenas insinuada
  Silueta/<cuadro>_brillo.png  ojo, dientes, baba y filo verde de adelante: se dibuja sin sombra
usar: python tools/arte/silueta_serpiente.py"""
import glob, os
import numpy as np
from PIL import Image
D = "assets/external/Chars/PixelLab/SerpienteCarrera/"
os.makedirs(D + "Silueta", exist_ok=True)

def rampa(L, lim, cols):
    return np.array(cols, np.uint8)[np.digitize(L, lim)]

def corre(m, dx, dy):  # como np.roll, pero sin dar la vuelta
    o = np.zeros_like(m); h, w = m.shape
    o[max(0, dy):h + min(0, dy), max(0, dx):w + min(0, dx)] = m[max(0, -dy):h + min(0, -dy), max(0, -dx):w + min(0, -dx)]
    return o

for f in sorted(glob.glob(D + "persigue_*.png") + glob.glob(D + "muerde_*.png")):
    a = np.array(Image.open(f).convert("RGBA").resize((128, 128), Image.BOX)).astype(float)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]; al = a[..., 3] > 120
    L = a[..., :3] @ [.3, .59, .11]; sat = a[..., :3].max(-1) - a[..., :3].min(-1)
    cuerpo = np.zeros((128, 128, 4), np.uint8); cuerpo[al] = (9, 9, 16, 255)
    cuerpo[al & (g - b > 38) & (L > 88)] = (20, 32, 26, 255)
    cuerpo[al & ~corre(al, 0, 1)] = (74, 58, 52, 255)
    br = np.zeros_like(cuerpo)
    borde = al & ~corre(al, -1, 0); borde[:, -1] = False
    filo = borde | (corre(borde, -1, 0) & al)
    br[filo] = (70, 130, 48, 255)
    dientes = al & (L > 95) & (sat < 62); dientes[:, :80] = False
    c = rampa(L, (85, 120, 165), [(44, 36, 40), (92, 78, 70), (150, 134, 112), (216, 204, 176)])
    br[dientes, :3] = c[dientes]; br[dientes, 3] = 255
    veneno = al & (g > 150) & (sat > 110)
    c = rampa(L, (130, 170, 205), [(60, 130, 30), (120, 210, 40), (190, 255, 80), (235, 255, 170)])
    br[veneno, :3] = c[veneno]; br[veneno, 3] = 255
    n = D + "Silueta/" + os.path.basename(f)[:-4]
    Image.fromarray(cuerpo).resize((256, 256), 0).save(n + ".png")
    Image.fromarray(br).resize((256, 256), 0).save(n + "_brillo.png")
    print(os.path.basename(f), "ojo/baba", int(veneno.sum()), "dientes", int(dientes.sum()))
