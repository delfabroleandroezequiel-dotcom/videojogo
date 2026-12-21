# Deco de interior para las Raíces (KIT=raices), 2026-12-20. Misma lógica que deco_cueva.py.
# Lo ejecuta vestir_sala.py (exec, comparte sus variables: txt, S, X0, Y0, C, NX, NY, roca, nombre, L, EXT_VIDA).
# Piezas de PixelLab en assets/sprites/deco/RaicesKit/ (estilo: las tiras de RaicesBordes), escala 1:1.
# Paleta de la zona (Afterimage §7.3): dominante azul-violeta frío, UN acento cálido = los hongos ámbar,
# que además son la luz de la zona (muchas luces chicas cálidas sobre zona fría, §7.4).
#   Piso  -> brotes fríos, hongos ámbar con PointLight2D cálida, y de vez en cuando restos de lobo (lore:
#            los lobos bajaron "muertos de miedo")
#   Techo -> raíces colgantes (el nudo de arriba se mete en el borde del techo)
import random, zlib
from PIL import Image as _Img

rng = random.Random(zlib.crc32(nombre.encode()))
DIR = "assets/sprites/deco/RaicesKit/"
PIEZAS = {"HongosAmbar": 5, "RaicesColgantes": 4, "Brotes": 4, "HuesosLobo": 2}
TAM = {f"{p}{k}": _Img.open(f"{DIR}{p}{k}.png").size for p, n in PIEZAS.items() for k in range(1, n + 1)}

obst = []
for m in re.finditer(r'\[node name="([^"]+)"[^\]]*parent="([^"]+)"[^\]]*\]\n((?:[^\[\n].*\n|\n)*)', txt):
    if m.group(2).split("/")[0] in ("Colisiones", "PlataformasOneWay", "Visible", "FondoMina", "Fondo"): continue
    p = re.search(r'position = Vector2\(([-\d.]+), ([-\d.]+)\)', m.group(3))
    if p: obst.append((float(p.group(1)), float(p.group(2))))
def libre(x, y, dx=56):
    return all(not (abs(ox - x) < dx and y - 160 < oy < y + 48) for ox, oy in obst)

pisos, techos = [], []
for j in range(NY):
    for i in range(NX):
        if not S(i, j): continue
        if all(not S(i, j - k) for k in (1, 2, 3)) and S(i - 1, j) and S(i + 1, j) and not S(i - 1, j - 1) and not S(i + 1, j - 1):
            pisos.append((X0 + i * C + C / 2, Y0 + j * C))
        if all(not S(i, j + k) for k in (1, 2, 3, 4)) and S(i - 1, j) and S(i + 1, j) and not S(i - 1, j + 1) and not S(i + 1, j + 1):
            techos.append((X0 + i * C + C / 2, Y0 + (j + 1) * C))
pisos = [(x, y) for x, y in pisos if not roca(x, y - 6)]
# nada de deco en el fondo del barro (PozaAcido): se vería hundida y gastaría las luces
barros = []
for m in re.finditer(r'\[node name="[^"]+" parent="Trampas" instance=ExtResource\("acido"\)\]\n((?:[^\[\n].*\n)*)', txt):
    b = m.group(1)
    px, py = map(float, re.search(r'position = Vector2\(([-\d.]+), ([-\d.]+)\)', b).groups())
    bw = float(re.search(r'Width = ([\d.]+)', b).group(1)); bd = float(re.search(r'Depth = ([\d.]+)', b).group(1))
    barros.append((px, py, bw, bd))
pisos = [(x, y) for x, y in pisos if not any(px - 16 <= x <= px + bw + 16 and py - 8 <= y <= py + bd + 48 for px, py, bw, bd in barros)]

L.append('[node name="DecoRaices" type="Node2D" parent="."]\nz_index = -1\n\n')
usados, luces, n, huesos = [], 0, 0, 0
con_luz = []
def lejos(x, y, d): return all(abs(x - ux) >= d or abs(y - uy) > 40 for ux, uy in usados)
orden = pisos[:]; rng.shuffle(orden)
for x, y in orden:
    if not (libre(x, y) and lejos(x, y, 96)): continue
    r = rng.random()
    tipo = "Brotes" if r < 0.5 else ("HongosAmbar" if r < 0.92 else "HuesosLobo")
    if tipo == "HuesosLobo" and huesos >= 2: tipo = "Brotes"
    # la sala está a oscuras: ningún piso a más de ~320 px de una luz (lección de la cueva esmeralda)
    if tipo != "HongosAmbar" and all((x - lx) ** 2 + (y - ly) ** 2 > 320 ** 2 for lx, ly in con_luz):
        tipo = "HongosAmbar"
    k = rng.randint(1, PIEZAS[tipo]); w, h = TAM[f"{tipo}{k}"]
    x += rng.randint(-8, 8); flip = rng.random() < 0.5; n += 1
    if tipo == "HuesosLobo": huesos += 1
    usados.append((x, y))
    L.append(f'[node name="{tipo}{n}" type="Sprite2D" parent="DecoRaices"]\nposition = Vector2({x:g}, {y + 4 - h / 2:g})\n'
             f'texture = ExtResource("tx_{tipo}{k}")\nflip_h = {"true" if flip else "false"}\n\n')
    if tipo == "HongosAmbar":
        luces += 1; con_luz.append((x, y))
        L.append(f'[node name="Luz" type="PointLight2D" parent="DecoRaices/{tipo}{n}"]\nposition = Vector2(0, {-h / 4:g})\n'
                 f'color = Color(1, 0.68, 0.36, 1)\nenergy = 0.8\ntexture = ExtResource("tx_luz")\ntexture_scale = 2.2\n\n')
orden = techos[:]; rng.shuffle(orden); colg = []
for x, y in orden:
    if any(abs(x - cx) < 128 for cx in colg) or rng.random() < 0.35: continue
    k = rng.randint(1, PIEZAS["RaicesColgantes"]); w, h = TAM[f"RaicesColgantes{k}"]; colg.append(x); n += 1
    L.append(f'[node name="RaicesColgantes{n}" type="Sprite2D" parent="DecoRaices"]\nposition = Vector2({x:g}, {y - 10 + h / 2:g})\n'
             f'texture = ExtResource("tx_RaicesColgantes{k}")\nflip_h = {"true" if rng.random() < 0.5 else "false"}\n\n')
# Fondo de escenario (Afterimage §7.1, plano 2): troncos de raíz gigantes detrás del juego, más oscuros
# y apagados que las plataformas. Uno cada ~360-560 px, en columnas con un hueco de aire de 10+ celdas;
# van del techo al fondo de ese hueco (las isletas los tapan, como en el bosque de raíces de Raices1).
L.append('[node name="EscenarioRaices" type="Node2D" parent="."]\nz_index = -15\nmodulate = Color(0.55, 0.52, 0.72, 1)\n\n')
troncos = 0
i = 2 + rng.randint(0, 6)
while i < NX - 2:
    mejor, ini, run = (0, 0), None, 0
    for j in range(NY):
        if not S(i, j):
            if ini is None: ini = j
            run += 1
            if run > mejor[0]: mejor = (run, ini)
        else:
            ini, run = None, 0
    alto, j0 = mejor
    if alto >= 10:
        troncos += 1; k = rng.randint(1, 2)
        y0 = Y0 + j0 * C - 16; h = alto * C + 32
        L.append(f'[node name="Tronco{troncos}" type="Sprite2D" parent="EscenarioRaices"]\ntexture_repeat = 2\n'
                 f'position = Vector2({X0 + i * C + C / 2:g}, {y0:g})\ncentered = false\noffset = Vector2(-32, 0)\n'
                 f'flip_h = {"true" if rng.random() < 0.5 else "false"}\ntexture = ExtResource("tx_TroncoRaiz{k}")\n'
                 f'region_enabled = true\nregion_rect = Rect2(0, {rng.randint(0, 127)}, 64, {h:g})\n\n')
        i += rng.randint(11, 17)
    else:
        i += 3
TAM["TroncoRaiz1"] = (64, 128); TAM["TroncoRaiz2"] = (64, 128)
EXT_VIDA = "".join(f'[ext_resource type="Texture2D" path="res://{DIR}{t}.png" id="tx_{t}"]\n' for t in TAM)
print("deco raíces:", len(usados), "en piso,", luces, "luces,", len(colg), "raíces colgantes,", huesos, "restos,", troncos, "troncos")
