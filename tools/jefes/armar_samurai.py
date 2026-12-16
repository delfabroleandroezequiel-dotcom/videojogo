# Arma las tiras y el SpriteFrames del líder samurái (jefe de MinaN13) a partir de los cuadros
# sueltos de PixelLab en assets/external/Chars/PixelLab/JefesMina/LiderBandidos/.
#
# Lienzo común de 132x132 con los PIES en (66, 126). Los ataques (2026-12-15) se generaron sobre
# el idle pegado en un lienzo de 132 (así PixelLab cobra 1 generación hasta 28 cuadros y la katana
# tiene lugar), con su cuadro 0 = ese idle. idle/walk/run/jump vienen del lienzo viejo de 96.
#
# Corrimientos por cuadro:
#  * "raiz": la hoja dibuja al personaje avanzando (el iai se corre 28 px). Desde ese cuadro se
#    resta el avance dibujado; el avance real lo hace el código moviendo el cuerpo.
#  * "aire": cuadros en el aire (caída, salto). Se bajan para que el borde de abajo quede en el
#    piso: la altura la pone el código, si no el salto dibujado se suma al real.
#
# Uso:  py -3.12 tools/jefes/armar_samurai.py
import os
from PIL import Image

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ORIGEN = os.path.join(RAIZ, "assets/external/Chars/PixelLab/JefesMina/LiderBandidos")
NOMBRE = "LiderSamurai"
W, H = 132, 132
ANCLA = (66, 126)


def cuadros(carpeta):
    d = os.path.join(ORIGEN, carpeta)
    return [Image.open(os.path.join(d, f)).convert("RGBA") for f in sorted(os.listdir(d))
            if f.startswith("frame") and f.endswith(".png")]


def pies(im):
    """(fila de abajo, centro x de la pisada) medidos en las 8 filas de abajo."""
    a = im.split()[3]
    bb = im.getbbox()
    xs = [x for y in range(bb[3] - 8, bb[3]) for x in range(im.width) if a.getpixel((x, y)) > 128]
    return bb[3], sum(xs) / len(xs)


# (anim, carpeta, recorte, fps, loop, {cuadro: "raiz"/"aire"})
ANIMS = [
    ("idle", "idle", None, 8, True, {}),
    ("walk", "walk", None, 10, True, {}),
    ("run", "run", None, 12, True, {}),
    ("jump", "jump", None, 12, False, {k: "aire" for k in range(2, 11)}),
    # Ataques: el índice 0 es el idle de entrada (sirve de primer cuadro del amague).
    ("tajo_alto", "tajo_alto", None, 12, False, {}),
    ("rafaga_baja", "rafaga_baja", None, 14, False, {}),
    ("iai", "iai", None, 14, False, {k: "raiz" for k in range(8, 13)}),
    ("talisman", "talisman", None, 10, False, {}),
    ("caida", "caida", None, 14, False, {**{k: "aire" for k in range(3, 10)}, **{k: "raiz" for k in range(10, 17)}}),
    ("tajo_ascendente", "tajo_ascendente", None, 14, False, {}),
    ("herido", "herido", None, 12, False, {}),
    ("muerte", "muerte", None, 10, False, {}),
    # Fase 2 (2026-12-16): cae de rodilla apoyado en la katana (0-4) y jadea (5-16, en bucle por código).
    ("cansado", "cansado", None, 8, False, {}),
]


def main():
    destino = os.path.join(RAIZ, "assets/sprites", NOMBRE.lower())
    os.makedirs(destino, exist_ok=True)
    ext, sub, anims = [], [], []
    for anim, carpeta, recorte, fps, loop, especiales in ANIMS:
        fs = cuadros(carpeta)
        if recorte:
            fs = fs[recorte[0]:recorte[1]]
        fondo0, cx0 = pies(fs[0])
        dx0 = round(ANCLA[0] - cx0)
        dy0 = ANCLA[1] - fondo0
        tira = Image.new("RGBA", (W * len(fs), H), (0, 0, 0, 0))
        for k, f in enumerate(fs):
            dx, dy = dx0, dy0
            modo = especiales.get(k)
            if modo == "raiz":
                fondo, cx = pies(f)
                dx = round(ANCLA[0] - cx)
                dy = ANCLA[1] - fondo
            elif modo == "aire":
                bb = f.getbbox()
                dy = ANCLA[1] - bb[3]
            celda = Image.new("RGBA", (W, H), (0, 0, 0, 0))
            celda.paste(f, (dx, dy), f)
            tira.paste(celda, (k * W, 0))
        tira.save(os.path.join(destino, f"{anim}.png"))
        eid = f"t_{anim}"
        ext.append(f'[ext_resource type="Texture2D" path="res://assets/sprites/{NOMBRE.lower()}/{anim}.png" id="{eid}"]')
        frames = []
        for k in range(len(fs)):
            sid = f"a_{anim}_{k}"
            sub.append(f'[sub_resource type="AtlasTexture" id="{sid}"]\natlas = ExtResource("{eid}")\nregion = Rect2({k * W}, 0, {W}, {H})\n')
            frames.append(f'{{\n"duration": 1.0,\n"texture": SubResource("{sid}")\n}}')
        anims.append('{\n"frames": [' + ", ".join(frames) + f'],\n"loop": {"true" if loop else "false"},\n"name": &"{anim}",\n"speed": {fps:.1f}\n}}')
        print(f"{anim}: {len(fs)} cuadros, corrimiento ({dx0}, {dy0})")
    tres = ('[gd_resource type="SpriteFrames" format=3]\n\n' + "\n".join(ext) + "\n\n" + "\n".join(sub)
            + "\n[resource]\nanimations = [" + ", ".join(anims) + "]\n")
    with open(os.path.join(RAIZ, f"resources/sprites/{NOMBRE}SpriteFrames.tres"), "w", encoding="utf-8", newline="\n") as fh:
        fh.write(tres)


if __name__ == "__main__":
    main()
