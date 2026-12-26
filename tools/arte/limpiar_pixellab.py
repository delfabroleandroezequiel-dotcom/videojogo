"""Limpia hojas de PixelLab del protagonista: devuelve cada pixel a la paleta EXACTA del pack.

El recoloreado del juego (PaletteSwap) solo reconoce los colores exactos del pack, y PixelLab los
devuelve apenas corridos: esos pixeles quedan sin tenir (manchitas rojas y de piel). Elegir el color
mas parecido no alcanza, porque pelo y pantalon son marrones casi iguales. Por eso aca cada color se
elige por parecido + que colores suele tener al lado + a que altura del cuerpo va, todo aprendido de
las hojas originales del pack.

Uso:  python tools/arte/limpiar_pixellab.py entrada.png salida.png [--pies 96] [--nuevo 14]
  --pies N    baja/sube hasta 3 px cada cuadro para que la suela quede en la fila N
  --nuevo D   conserva los colores que estan a mas de D de la paleta (un arma u objeto nuevo)
Los pixeles que ya estan en la paleta no se tocan.
"""
import argparse, glob, os
import numpy as np
from PIL import Image

RAIZ = os.path.join(os.path.dirname(__file__), '..', '..')
PACK = os.path.join(RAIZ, 'assets/external/Chars/MainCharacter(FullPack)/MainCharacter(FullPack-v1)')
# Hojas de cuerpo entero sin destellos ni efectos: definen la paleta y lo que es normal.
MAESTRAS = ['Idle', 'Walk', 'Run', 'Crouch_Idle', 'Crouch_Walk', 'Crouch_GetDown', 'Crouch_GetUp',
            'Wounded_Idle', 'Wounded_Walk', 'Slide_Loop', 'Slide_End', 'Block_StaticPose']
ANCHO = 192
VECINOS = [(-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (-1, 1), (1, -1), (1, 1)]
FRANJAS = 10


def lab(rgb):
    c = np.asarray(rgb, float) / 255
    c = np.where(c > .04045, ((c + .055) / 1.055) ** 2.4, c / 12.92)
    xyz = c @ np.array([[.4124, .2126, .0193], [.3576, .7152, .1192], [.1805, .0722, .9505]]) / [.9505, 1, 1.089]
    f = np.where(xyz > .008856, np.cbrt(xyz), 7.787 * xyz + 16 / 116)
    return np.stack([116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1)


def cuadros(ruta):
    im = np.array(Image.open(ruta).convert('RGBA'))
    return [im[:, x:x + ANCHO] for x in range(0, im.shape[1] - ANCHO + 1, ANCHO)]


def franja(mask):
    """Altura relativa de cada fila dentro del cuerpo (0 = coronilla, FRANJAS-1 = suela)."""
    filas = np.where(mask.any(1))[0]
    y = np.arange(mask.shape[0])
    return np.clip((y - filas[0]) * FRANJAS // max(1, filas[-1] - filas[0] + 1), 0, FRANJAS - 1)


def correr(m, dy, dx, vacio):
    r = np.full_like(m, vacio)
    h, w = m.shape
    r[max(0, -dy):h - max(0, dy), max(0, -dx):w - max(0, dx)] = m[max(0, dy):h - max(0, -dy), max(0, dx):w - max(0, -dx)]
    return r


class Modelo:
    def __init__(self, hojas):
        cs = [c for h in hojas for c in cuadros(h) if c[..., 3].any()]
        todos = np.concatenate([c[c[..., 3] > 0][:, :3] for c in cs])
        col, n = np.unique(todos, axis=0, return_counts=True)
        self.pal = col[n > len(cs) // 4]            # fuera colores de un solo destello
        self.lab = lab(self.pal)
        self.idx = {tuple(c): i for i, c in enumerate(self.pal)}
        k = len(self.pal)
        junto = np.ones((k + 1, k)) * .5            # fila k = fondo transparente
        alto = np.ones((FRANJAS, k)) * .5
        for c in cs:
            m, mask = self.indices(c)
            fr = np.repeat(franja(mask)[:, None], ANCHO, 1)
            ok = m >= 0
            np.add.at(alto, (fr[ok], m[ok]), 1)
            base = np.where(mask, m, k)
            for d in VECINOS:
                v = correr(base, *d, k)
                q = ok & (v >= 0)
                np.add.at(junto, (v[q], m[q]), 1)
        self.junto = np.log(junto / junto.sum(1, keepdims=True))
        self.alto = np.log(alto / alto.sum(1, keepdims=True))

    def indices(self, c):
        mask = c[..., 3] > 0
        m = np.full(mask.shape, -1)
        for y, x in zip(*np.where(mask)):
            m[y, x] = self.idx.get(tuple(c[y, x, :3]), -1)
        return m, mask

    def limpiar(self, c, nuevo=None, peso=.35, sigma=4., vueltas=6):
        m, mask = self.indices(c)
        k = len(self.pal)
        ys, xs = np.where(mask & (m < 0))
        if len(ys) == 0:
            return c.copy(), 0, 0
        d = np.linalg.norm(lab(c[ys, xs, :3])[:, None] - self.lab[None], axis=-1)
        propio = d.min(1) > nuevo if nuevo is not None else np.zeros(len(ys), bool)
        color = d ** 2 / (2 * sigma ** 2)
        base = color - .5 * self.alto[franja(mask)[ys]]
        m[ys, xs] = np.where(propio, -2, d.argmin(1))
        for _ in range(vueltas):
            ctx = np.where(mask, m, k)
            costo = base.copy()
            for dy, dx in VECINOS:
                v = correr(ctx, dy, dx, k)[ys, xs]
                costo -= peso * np.where((v >= 0)[:, None], self.junto[np.maximum(v, 0)], 0)
            mejor = np.where(propio, -2, costo.argmin(1))
            if (mejor == m[ys, xs]).all():
                break
            m[ys, xs] = mejor
        r = c.copy()
        r[ys[~propio], xs[~propio], :3] = self.pal[m[ys[~propio], xs[~propio]]]
        return r, int((~propio).sum()), int(propio.sum())


def modelo(excepto=()):
    return Modelo([os.path.join(PACK, n + '.png') for n in MAESTRAS
                   if n not in excepto and os.path.exists(os.path.join(PACK, n + '.png'))])


def main():
    a = argparse.ArgumentParser()
    a.add_argument('entrada'); a.add_argument('salida')
    a.add_argument('--pies', type=int); a.add_argument('--nuevo', type=float)
    o = a.parse_args()
    if os.path.abspath(o.entrada) == os.path.abspath(o.salida):
        a.error('la salida no puede pisar la entrada')
    mo, res = modelo(), []
    for i, c in enumerate(cuadros(o.entrada)):
        r, n, nuevos = mo.limpiar(c, o.nuevo) if c[..., 3].any() else (c, 0, 0)
        mov = 0
        if o.pies and r[..., 3].any():
            mov = o.pies - 1 - np.where(r[..., 3].any(1))[0][-1]
            if abs(mov) <= 3:
                r = np.roll(r, mov, 0)
            else:
                mov = f'no movido (suela a {mov} px)'
        print(f'cuadro {i}: {n} pixeles devueltos a la paleta, {nuevos} de objeto nuevo, pies {mov}')
        res.append(r)
    Image.fromarray(np.concatenate(res, 1)).save(o.salida)


if __name__ == '__main__':
    main()
