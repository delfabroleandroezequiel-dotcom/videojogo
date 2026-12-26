# Deco de interior para salas de cueva verde (KIT=cueva), 2026-12-16. Primera: InteriorCueva1Esmeralda.
# Lo ejecuta vestir_sala.py (exec, comparte sus variables: txt, segs, S, X0, Y0, C, NX, NY, roca,
# nombre, L, EXT_VIDA). Piezas de PixelLab en assets/sprites/deco/CuevaKit/ (estilo: las tiras de
# CuevaBordes), a escala 1:1 como los bordes.
#   Piso  -> helechos, hongos que brillan y cristales verdes (estos dos con PointLight2D verde:
#            son la luz de la cueva, en vez de los faroles de la mina)
#   Techo -> raíces con musgo colgando (la tapa de roca de la pieza se mete en el borde del techo)
import random, zlib
from PIL import Image as _Img

rng = random.Random(zlib.crc32(nombre.encode()))
DIR = "assets/sprites/deco/CuevaKit/"
PIEZAS = {"HongosLuz": 4, "RaicesMusgo": 4, "CristalesVerdes": 3, "Helechos": 3}
TAM = {f"{p}{k}": _Img.open(f"{DIR}{p}{k}.png").size for p, n in PIEZAS.items() for k in range(1, n + 1)}

# obstáculos: todo lo de juego con posición (enemigos, cofres, fogata, salidas, jugador...)
obst = []
for m in re.finditer(r'\[node name="([^"]+)"[^\]]*parent="([^"]+)"[^\]]*\]\n((?:[^\[\n].*\n|\n)*)', txt):
    if m.group(2).split("/")[0] in ("Colisiones", "PlataformasOneWay", "Visible", "FondoMina", "Fondo",
                                     "CapaSiluetasCueva", "RocasFrenteCueva"): continue
    p = re.search(r'position = Vector2\(([-\d.]+), ([-\d.]+)\)', m.group(3))
    if p: obst.append((float(p.group(1)), float(p.group(2))))
def libre(x, y, dx=56):
    return all(not (abs(ox - x) < dx and y - 160 < oy < y + 48) for ox, oy in obst)

# pisos planos (con 3 celdas de aire arriba) y techos planos (con 4 de aire abajo), celda por celda
pisos, techos = [], []
for j in range(NY):
    for i in range(NX):
        if not S(i, j): continue
        if all(not S(i, j - k) for k in (1, 2, 3)) and S(i - 1, j) and S(i + 1, j) and not S(i - 1, j - 1) and not S(i + 1, j - 1):
            pisos.append((X0 + i * C + C / 2, Y0 + j * C))
        if all(not S(i, j + k) for k in (1, 2, 3, 4)) and S(i - 1, j) and S(i + 1, j) and not S(i - 1, j + 1) and not S(i + 1, j + 1):
            techos.append((X0 + i * C + C / 2, Y0 + (j + 1) * C))
# las rampas no son pisos: sus celdas no están en `solid`, pero por las dudas se salta lo que tenga roca encima
pisos = [(x, y) for x, y in pisos if not roca(x, y - 6)]

L.append('[node name="DecoCueva" type="Node2D" parent="."]\nz_index = -1\n\n')
usados, luces, n = [], 0, 0
con_luz = []
def lejos(x, y, d): return all(abs(x - ux) >= d or abs(y - uy) > 40 for ux, uy in usados)
orden = pisos[:]; rng.shuffle(orden)
for x, y in orden:
    if not (libre(x, y) and lejos(x, y, 96)): continue
    r = rng.random()
    tipo = "Helechos" if r < 0.45 else ("HongosLuz" if r < 0.8 else "CristalesVerdes")
    # la sala está a oscuras (CanvasModulate): ningún piso puede quedar a más de ~320 px de una luz,
    # si no, las repisas altas se ven negras (pasó en el nido de InteriorCueva4Esmeralda)
    if tipo == "Helechos" and all((x - lx) ** 2 + (y - ly) ** 2 > 320 ** 2 for lx, ly in con_luz):
        tipo = "HongosLuz"
    k = rng.randint(1, PIEZAS[tipo]); w, h = TAM[f"{tipo}{k}"]
    x += rng.randint(-8, 8); flip = rng.random() < 0.5; n += 1
    usados.append((x, y))
    L.append(f'[node name="{tipo}{n}" type="Sprite2D" parent="DecoCueva"]\nposition = Vector2({x:g}, {y + 5 - h / 2:g})\n'
             f'texture = ExtResource("tx_{tipo}{k}")\nflip_h = {"true" if flip else "false"}\n\n')
    if tipo != "Helechos":
        luces += 1; con_luz.append((x, y))
        col = "Color(0.78, 0.92, 0.72, 1)" if tipo == "HongosLuz" else "Color(0.68, 0.9, 0.8, 1)"
        L.append(f'[node name="Luz" type="PointLight2D" parent="DecoCueva/{tipo}{n}"]\nposition = Vector2(0, {-h / 4:g})\n'
                 f'color = {col}\nenergy = 0.53\ntexture = ExtResource("tx_luz")\ntexture_scale = 2.55\n\n')
orden = techos[:]; rng.shuffle(orden); colg = []
for x, y in orden:
    if any(abs(x - cx) < 128 for cx in colg) or rng.random() < 0.35: continue
    k = rng.randint(1, PIEZAS["RaicesMusgo"]); w, h = TAM[f"RaicesMusgo{k}"]; colg.append(x); n += 1
    L.append(f'[node name="RaicesMusgo{n}" type="Sprite2D" parent="DecoCueva"]\nposition = Vector2({x:g}, {y - 8 + h / 2:g})\n'
             f'texture = ExtResource("tx_RaicesMusgo{k}")\nflip_h = {"true" if rng.random() < 0.5 else "false"}\n\n')
EXT_VIDA = "".join(f'[ext_resource type="Texture2D" path="res://{DIR}{t}.png" id="tx_{t}"]\n' for t in TAM)
print("deco cueva:", len(usados), "en piso,", luces, "luces,", len(colg), "raíces")
