# Arma las tiras de sprites y los SpriteFrames del Capataz y de Roberto (jefe de MinaN10)
# a partir de los cuadros sueltos de PixelLab en assets/external/Chars/PixelLab/JefesMina/.
#
# Cada animación viene en su propio lienzo (192, 208 o 256 px), así que se pega en un lienzo
# común con los PIES en el mismo punto (abajo y centrados en la pisada), medido sobre un cuadro
# de referencia de cada animación. Así no salta al pasar de una animación a otra.
#
# Uso:  py -3.12 tools/jefes/armar_capataz.py
import os
from PIL import Image

RAIZ = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ORIGEN = os.path.join(RAIZ, "assets/external/Chars/PixelLab/JefesMina")


def cuadros(carpeta):
    d = os.path.join(ORIGEN, carpeta)
    return [Image.open(os.path.join(d, f)).convert("RGBA") for f in sorted(os.listdir(d)) if f.endswith(".png")]


def pies(im):
    """(fila de abajo, centro x de la pisada) medidos en las 12 filas de abajo."""
    a = im.split()[3]
    bb = im.getbbox()
    xs = [x for y in range(bb[3] - 12, bb[3]) for x in range(im.width) if a.getpixel((x, y)) > 128]
    return bb[3], sum(xs) / len(xs)


# Ajuste del autor (2026-12-11, visto en el juego): lo sentado/acostado quedaba unos píxeles alto.
# (px hacia abajo, se_va_a_cero): con True baja px en el primer cuadro y 0 en el último, para que
# una animación que termina parada empalme con el idle sin saltar.
BAJAR = {
    ("Capataz", "comer"): (4, False),
    ("Capataz", "levantarse"): (4, False),
    ("Capataz", "grito"): (4, False),
    ("Roberto", "dormido"): (4, False),
    ("Roberto", "despertar"): (4, True),
}


def armar(nombre, lienzo, ancla, anims):
    """anims: lista de (anim, carpeta, cuadro_ref, recorte, fps, loop)."""
    destino = os.path.join(RAIZ, "assets/sprites", nombre.lower())
    os.makedirs(destino, exist_ok=True)
    W, H = lienzo
    tres_ext, tres_sub, tres_anims = [], [], []
    for i, (anim, carpeta, ref, recorte, fps, loop) in enumerate(anims):
        fs = cuadros(carpeta)
        if recorte:
            fs = fs[recorte[0]:recorte[1]]
        if isinstance(ref, tuple) and isinstance(ref[0], int):
            dx, dy = ref  # corrimiento fijo, medido a ojo
        else:
            ref_carpeta, ref_i = ref if isinstance(ref, tuple) else (carpeta, ref)
            fondo, cx = pies(cuadros(ref_carpeta)[ref_i])
            dx = round(ancla[0] - cx)
            dy = ancla[1] - fondo
        bajar, a_cero = BAJAR.get((nombre, anim), (0, False))
        tira = Image.new("RGBA", (W * len(fs), H), (0, 0, 0, 0))
        for k, f in enumerate(fs):
            extra = round(bajar * (1 - k / max(1, len(fs) - 1))) if a_cero else bajar
            celda = Image.new("RGBA", (W, H), (0, 0, 0, 0))
            celda.paste(f, (dx, dy + extra), f)
            tira.paste(celda, (k * W, 0))
        ruta = os.path.join(destino, f"{anim}.png")
        tira.save(ruta)
        ext_id = f"t_{anim}"
        tres_ext.append(f'[ext_resource type="Texture2D" path="res://assets/sprites/{nombre.lower()}/{anim}.png" id="{ext_id}"]')
        frames = []
        for k in range(len(fs)):
            sid = f"a_{anim}_{k}"
            tres_sub.append(f'[sub_resource type="AtlasTexture" id="{sid}"]\natlas = ExtResource("{ext_id}")\nregion = Rect2({k * W}, 0, {W}, {H})\n')
            frames.append(f'{{\n"duration": 1.0,\n"texture": SubResource("{sid}")\n}}')
        tres_anims.append('{\n"frames": [' + ", ".join(frames) + f'],\n"loop": {"true" if loop else "false"},\n"name": &"{anim}",\n"speed": {fps:.1f}\n}}')
        print(f"{nombre}/{anim}: {len(fs)} cuadros, corrimiento ({dx}, {dy})")
    tres = ('[gd_resource type="SpriteFrames" format=3]\n\n' + "\n".join(tres_ext) + "\n\n" + "\n".join(tres_sub)
            + "\n[resource]\nanimations = [" + ", ".join(tres_anims) + "]\n")
    with open(os.path.join(RAIZ, f"resources/sprites/{nombre}SpriteFrames.tres"), "w", encoding="utf-8", newline="\n") as fh:
        fh.write(tres)


# Capataz: lienzo 352x256, pies en (176, 250). La cinemática (comer, levantarse, grito) trae el
# cajón dibujado en el cuadro, que tapa la pisada: va con un corrimiento fijo (55, 62) que deja el
# casco de pie cerca del casco del idle y el cajón siempre en el mismo lugar (el cajón de la
# escena, Capataz/cajon.png, usa el mismo corrimiento).
armar("Capataz", (352, 256), (176, 250), [
    ("idle", "Capataz/idle", 0, None, 8, True),
    ("walk", "Capataz/walk", 0, None, 9, True),
    ("run", "Capataz/run", 0, None, 11, True),
    ("golpe", "Capataz/golpe", 0, None, 14, False),
    ("comer", "Capataz/comer_sentado", (55, 62), None, 8, True),
    ("levantarse", "Capataz/levantarse", (55, 62), None, 10, False),
    ("grito", "Capataz/grito", (55, 62), None, 10, False),
    # Fase 2 (2026-12-11): todo sale del mismo lienzo de 192 que el idle con armadura (las poses
    # clave se editaron sobre su cuadro 0), así que van con su mismo corrimiento.
    # PixelLab devuelve el cuadro de entrada como índice 0: en los ciclos se saltea.
    ("clavar", "Capataz/clavar", ("Capataz/idle", 0), None, 12, False),
    ("quitarse", "Capataz/quitarse", ("Capataz/idle", 0), None, 10, False),
    ("idle2", "Capataz/idle_punos", ("Capataz/idle", 0), (0, 8), 8, True),
    ("walk2", "Capataz/walk_punos", ("Capataz/idle", 0), (1, 9), 10, True),
    ("run2", "Capataz/run_punos", ("Capataz/idle", 0), (1, 9), 12, True),
    ("martillazo", "Capataz/martillazo", ("Capataz/idle", 0), None, 14, False),
    # El directo a la altura del pecho le pasaba por arriba a Delfrad: va el gancho bajo.
    ("gancho", "Capataz/gancho", ("Capataz/idle", 0), None, 14, False),
    # Concentrar para soltar el clon de sombra (2026-12-11): echa la cabeza atrás, puños a la
    # cadera, todo el cuerpo tenso. Los últimos cuadros se repiten mientras el clon está suelto.
    ("invocar", "Capataz/invocar", ("Capataz/idle", 0), None, 10, False),
])

# Lo que queda en la sala después de la transformación: el espadón clavado y la armadura tirada,
# con el corrimiento del idle (mismo lienzo y mismo lugar que en el último cuadro de "quitarse").
_fondo, _cx = pies(cuadros("Capataz/idle")[0])
for _nombre in ("espadon_clavado", "chatarra"):
    _im = Image.open(os.path.join(ORIGEN, f"Capataz/claves_armadura/{_nombre}.png")).convert("RGBA")
    _l = Image.new("RGBA", (352, 256), (0, 0, 0, 0))
    _l.paste(_im, (round(176 - _cx), 250 - _fondo), _im)
    _l.save(os.path.join(RAIZ, f"assets/sprites/capataz/{_nombre}.png"))

# El cajón suelto que queda en la sala: mismo corrimiento que la cinemática (y la misma bajada).
_caj = Image.open(os.path.join(ORIGEN, "Capataz/cajon.png")).convert("RGBA")
_lienzo = Image.new("RGBA", (352, 256), (0, 0, 0, 0))
_lienzo.paste(_caj, (55, 62 + BAJAR[("Capataz", "comer")][0]), _caj)
_lienzo.save(os.path.join(RAIZ, "assets/sprites/capataz/cajon.png"))

# Roberto: los dos vienen en 144x112 con el idle en el mismo lugar; dormido/despertar ya calzan.
armar("Roberto", (144, 112), (72, 108), [
    ("idle", "PerroCapataz/idle", 0, None, 8, True),
    ("walk", "PerroCapataz/walk", 0, None, 10, True),
    ("run", "PerroCapataz/run", 0, None, 13, True),
    ("dormido", "PerroCapataz/dormido", ("PerroCapataz/idle", 0), (0, 8), 6, True),
    ("despertar", "PerroCapataz/despertar", ("PerroCapataz/idle", 0), None, 10, False),
    # Enterrarse / salir con el agarre / morder y sacudir (2026-12-11). De "salir" van del 4 en
    # adelante: los cuadros 2-3 traen unas manchas blancas y negras que no sirven (sale desde abajo
    # de la tierra igual).
    ("escarbar", "PerroCapataz/escarbar", ("PerroCapataz/idle", 0), (1, 9), 14, True),
    ("salir", "PerroCapataz/salir", ("PerroCapataz/idle", 0), (4, 13), 12, False),
    ("morder", "PerroCapataz/morder", ("PerroCapataz/idle", 0), (1, 9), 14, True),
])
