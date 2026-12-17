# Vida e utileria de interior para las salas de la Mina nueva (2026-12-09).
# Lo ejecuta vestir_sala.py (exec, comparte sus variables: txt, segs, S, X0, Y0, C, NX, NY,
# marcos, faroles, techo_sobre, piso_bajo, roca, nombre, L). Agrega nodos a L y deja en
# EXT_VIDA los ext_resource que hacen falta. VIDA=0 lo apaga.
#   Utileria  -> props de PixelLab apoyados en el piso (barriles, sacos, herramientas...)
#   Vida      -> cautivos (picando, sentados, cargando), salamandras, escarabajos, murcielagos
#                dormidos, gotas, telaranas en rincones y polillas en algunos faroles
import random, zlib
from PIL import Image as _Img

rng = random.Random(zlib.crc32(nombre.encode()))
KIT = "assets/sprites/deco/MinaKit/"
PROPS = ["Barriles", "SacosMineral", "Herramientas", "RielesRotos", "CartelCalavera", "RestosMinero", "CristalesAmbar"]
TAM = {p: _Img.open(KIT + p + ".png").size for p in PROPS + ["Polea"]}

# ---- obstaculos: todo lo de juego que tenga posicion (palancas, cofres, enemigos, trampas...) ----
obst = []
for m in re.finditer(r'\[node name="([^"]+)"[^\]]*parent="([^"]+)"[^\]]*\]\n((?:[^\[\n].*\n|\n)*)', txt):
    nom, parent, body = m.group(1), m.group(2), m.group(3)
    if parent.split("/")[0] in ("Colisiones", "PlataformasOneWay", "Visible", "FondoMina", "Fondo"): continue
    p = re.search(r'position = Vector2\(([-\d.]+), ([-\d.]+)\)', body)
    if not p: continue
    x, y = float(p.group(1)), float(p.group(2))
    # Objetos/Trampas/Enemigos estan en (0,0), asi que la posicion de sus hijos sirve tal cual.
    obst.append((x, y, nom))
# Pozas (acido/lava): nada de utileria ni vida en su fondo ni en las paredes del foso.
pozas = []
for m in re.finditer(r'\[node name="([^"]+)"[^\]]*\]\n((?:[^\[\n].*\n|\n)*)', txt):
    if not re.search(r'Acido|Poza|Lago|Lava', m.group(1)): continue
    p = re.search(r'position = Vector2\(([-\d.]+), ([-\d.]+)\)', m.group(2)); wd = re.search(r'\bWidth = ([-\d.]+)', m.group(2))
    if p and wd:
        px, py = float(p.group(1)), float(p.group(2))
        pozas.append((px - 64, px + float(wd.group(1)) + 64, py))
def en_poza(x, y): return any(a <= x <= b and y > py - 64 for a, b, py in pozas)

def libre(x, y, dx=80, arriba=200, abajo=48):
    if en_poza(x, y): return False
    return all(not (abs(ox - x) < dx and y - arriba < oy < y + abajo) for ox, oy, _ in obst)

postes = [px for (x0, x1, top, yy) in marcos for px in (x0 + 32, x1 - 32)]
def lejos_postes(x, d=30): return all(abs(x - p) > d for p in postes)

pisos_v = sorted([s for s in segs if s[0] == "suelo" and s[1][1] == s[2][1]], key=lambda s: (s[1][1], s[1][0]))
usados = []  # (x, y) de lo ya puesto en el piso
def separado(x, y, d=150): return all(not (abs(ux - x) < d and abs(uy - y) < 8) for ux, uy in usados)

def cel(x, y): return int((x - X0) // C), int((y - Y0) // C)

EXT = {}
def ext(rid, tipo, path): EXT[rid] = f'[ext_resource type="{tipo}" path="{path}" id="{rid}"]\n'

vida_nodos = []
L.append('[node name="Utileria" type="Node2D" parent="."]\nz_index = -1\nmodulate = Color(0.8, 0.8, 0.86, 1)\n\n')
L.append('[node name="Vida" type="Node2D" parent="."]\nz_index = -1\n\n')

# ---- cautivos contra la pared: uno picando la roca, otro sentado con la espalda en la pared ----
extremos = []  # (x_pie, y_piso, pared_a_la_derecha)
for _, p, q in pisos_v:
    xa, xb, y = p[0], q[0], p[1]
    if xb - xa < 160: continue
    i, j = cel(xb + 1, y - 1)
    if S(i, j) and S(i, j - 1) and S(i, j - 2): extremos.append((xb, y, True))
    i, j = cel(xa - 1, y - 1)
    if S(i, j) and S(i, j - 1) and S(i, j - 2): extremos.append((xa, y, False))
rng.shuffle(extremos)
cautivos = 0
# CAUTIVOS=0: sin cautivos (salas fuera de la mina, como la de Capulino, donde el cautivo es él)
CON_CAUTIVOS = os.environ.get("CAUTIVOS", "1") != "0"
for tipo in (("CautivoPico", "CautivoSentado") if CON_CAUTIVOS else ()):
    for k, (xw, y, der) in enumerate(extremos):
        dx = 24 if tipo == "CautivoPico" else 30
        x = xw - dx if der else xw + dx
        if not (libre(x, y) and lejos_postes(x) and separado(x, y, 120) and techo_sobre(x, y) <= y - 96): continue
        # el que pica mira a la pared; el sentado le da la espalda
        mira_der = der if tipo == "CautivoPico" else not der
        ext("sc_" + tipo, "PackedScene", f"res://scenes/world/Rehusables/{tipo}.tscn")
        cautivos += 1
        L.append(f'[node name="{tipo}" parent="Vida" instance=ExtResource("sc_{tipo}")]\nposition = Vector2({x:g}, {y + 1:g})\n'
                 f'modulate = Color(0.86, 0.84, 0.86, 1)\nflip_h = {"false" if mira_der else "true"}\n\n')
        usados.append((x, y)); extremos.pop(k); break

# ---- props en el piso ----
largo_piso = sum(q[0] - p[0] for _, p, q in pisos_v)
cupo = max(3, int(largo_piso / 380))
slots = []
for _, p, q in pisos_v:
    xa, xb, y = p[0], q[0], p[1]
    if xb - xa < 96: continue
    x = xa + 40
    while x <= xb - 40:
        if techo_sobre(x, y) <= y - 112: slots.append((x, y))
        x += 32
rng.shuffle(slots)
orden = PROPS[:]; rng.shuffle(orden)
puestos = 0
for x, y in slots:
    if puestos >= cupo: break
    prop = orden[puestos % len(orden)]
    w, h = TAM[prop]
    if not (libre(x, y, 70 + w / 2) and lejos_postes(x, 28 + w / 2) and separado(x, y, 110 + w / 2)): continue
    puestos += 1; usados.append((x, y))
    ext("tx_" + prop, "Texture2D", f"res://{KIT}{prop}.png")
    flip = rng.random() < 0.5 and prop not in ("CartelCalavera",)
    L.append(f'[node name="{prop}{puestos}" type="Sprite2D" parent="Utileria"]\nposition = Vector2({x:g}, {y + 4 - h / 2:g})\n'
             f'texture = ExtResource("tx_{prop}")\nflip_h = {"true" if flip else "false"}\n\n')
    if prop == "CristalesAmbar":
        L.append(f'[node name="Brillo" type="PointLight2D" parent="Utileria/{prop}{puestos}"]\ncolor = Color(1, 0.62, 0.25, 1)\n'
                 f'energy = 0.55\ntexture = ExtResource("tx_luz")\ntexture_scale = 1.1\n\n')

# ---- polea colgada en la pared mas alta y libre ----
paredes = []
for kind, p, q in segs:
    if kind != "pared": continue
    x = p[0]; ya, yb = min(p[1], q[1]), max(p[1], q[1])
    roca_izq = p[1] < q[1]  # se recorre hacia abajo -> roca a la izquierda (lado "der" del bloque)
    if yb - ya < 224: continue
    paredes.append((yb - ya, x, ya, yb, roca_izq))
for largo, x, ya, yb, roca_izq in sorted(paredes, reverse=True):
    top = yb - 236
    xp = x + 2 if roca_izq else x - 2
    if not libre(xp, yb, 90, 260, 20): continue
    w, h = TAM["Polea"]
    ext("tx_Polea", "Texture2D", f"res://{KIT}Polea.png")
    L.append(f'[node name="Polea" type="Sprite2D" parent="Utileria"]\nposition = Vector2({(xp + w / 2) if roca_izq else (xp - w / 2):g}, {top + h / 2:g})\n'
             f'texture = ExtResource("tx_Polea")\nflip_h = {"false" if roca_izq else "true"}\n\n')
    break

# ---- bichos que caminan ----
bichos = []
for tipo, cada in (("Salamandra", 1700), ("Escarabajo", 1500)):
    n = max(1, int(largo_piso / cada))
    for x, y in slots:
        if n == 0: break
        if not (libre(x, y, 60) and separado(x, y, 60)): continue
        ext("sc_" + tipo, "PackedScene", f"res://scenes/world/Rehusables/{tipo}.tscn")
        bichos.append(tipo); n -= 1; usados.append((x, y))
        L.append(f'[node name="{tipo}{len(bichos)}" parent="Vida" instance=ExtResource("sc_{tipo}")]\nposition = Vector2({x:g}, {y - 1:g})\nmodulate = Color(0.72, 0.7, 0.72, 1)\n\n')

# ---- cautiva cargando un saco, en un piso largo ----
if cautivos < 2 and CON_CAUTIVOS:
    for _, p, q in sorted(pisos_v, key=lambda s: -(s[2][0] - s[1][0])):
        xa, xb, y = p[0], q[0], p[1]
        x = (xa + xb) / 2
        if xb - xa >= 320 and libre(x, y, 120) and techo_sobre(x, y) <= y - 96:
            ext("sc_CautivaSaco", "PackedScene", "res://scenes/world/Rehusables/CautivaSaco.tscn")
            L.append(f'[node name="CautivaSaco" parent="Vida" instance=ExtResource("sc_CautivaSaco")]\nposition = Vector2({x:g}, {y - 1:g})\n'
                     f'modulate = Color(0.86, 0.84, 0.86, 1)\n\n')
            cautivos += 1; break

# ---- techo: murcielagos dormidos, gotas, telaranas en rincones ----
techos = [s for s in segs if s[0] == "techo" and s[1][1] == s[2][1]]
rng.shuffle(techos)
def bajo_viga(x, y): return any(x0 - 16 <= x <= x1 + 16 and abs(top - y) < 40 for (x0, x1, top, yy) in marcos)
murcis = 0
for _, p, q in techos:
    xa, xb, y = min(p[0], q[0]), max(p[0], q[0]), p[1]
    if xb - xa < 96 or murcis >= 5: continue
    x = rng.uniform(xa + 30, xb - 30)
    if bajo_viga(x, y) or piso_bajo(x, y) - y < 150: continue
    ext("sc_Murcielago", "PackedScene", "res://scenes/world/Rehusables/MurcielagoDormido.tscn")
    for k in range(rng.choice((1, 2, 2, 3))):
        murcis += 1
        L.append(f'[node name="Murcielago{murcis}" parent="Vida" instance=ExtResource("sc_Murcielago")]\n'
                 f'position = Vector2({x + k * rng.uniform(13, 20):g}, {y - 2:g})\nmodulate = Color(0.8, 0.78, 0.82, 1)\n\n')

gotas = 0
for _, p, q in techos:
    if gotas >= 3: break
    xa, xb, y = min(p[0], q[0]), max(p[0], q[0]), p[1]
    if xb - xa < 64: continue
    x = rng.uniform(xa + 20, xb - 20)
    caida = piso_bajo(x, y) - y
    if bajo_viga(x, y) or not (60 <= caida <= 400): continue
    gotas += 1
    ext("sc_Gota", "PackedScene", "res://scenes/world/Rehusables/Gota.tscn")
    L.append(f'[node name="Gota{gotas}" parent="Vida" instance=ExtResource("sc_Gota")]\nposition = Vector2({x:g}, {y:g})\n'
             f'FallDistance = {caida - 2:g}\nDropInterval = {rng.uniform(1.6, 3.4):.1f}\nStartOffset = {rng.uniform(0, 2):.1f}\n\n')

webs = 0
for _, p, q in techos:
    if webs >= 3: break
    xa, xb, y = min(p[0], q[0]), max(p[0], q[0]), p[1]
    for xc, izq in ((xa, True), (xb, False)):
        i, j = cel(xc + (-1 if izq else 1), y + 1)
        if not (S(i, j) and S(i, j + 1)) or bajo_viga(xc, y) or webs >= 3: continue
        if rng.random() < 0.4: continue
        webs += 1
        ext("sc_Telarana", "PackedScene", "res://scenes/world/Rehusables/CobwebDecoration.tscn")
        L.append(f'[node name="Telarana{webs}" parent="Vida" instance=ExtResource("sc_Telarana")]\nposition = Vector2({xc + (3 if izq else -3):g}, {y + 3:g})\n'
                 f'Radius = {rng.uniform(22, 36):.0f}\nArcStartDegrees = {0 if izq else 90}\nArcSpanDegrees = 90.0\nSeed = {rng.randint(1, 999)}\n'
                 f'modulate = Color(0.6, 0.6, 0.66, 0.7)\n\n')

# ---- polillas en algunos faroles (particulas tibias, vuelo erratico) ----
polillas = 0
for n_f in range(1, len(faroles) + 1, 3):
    polillas += 1
    L.append(f'[node name="Polillas" type="CPUParticles2D" parent="Luces/Farol{n_f}"]\nposition = Vector2(0, 2)\namount = 3\nlifetime = 2.4\n'
             f'randomness = 1.0\nemission_shape = 1\nemission_sphere_radius = 14.0\ndirection = Vector2(0, -1)\nspread = 180.0\ngravity = Vector2(0, 0)\n'
             f'initial_velocity_min = 8.0\ninitial_velocity_max = 22.0\norbit_velocity_min = -0.6\norbit_velocity_max = 0.6\n'
             f'tangential_accel_min = -40.0\ntangential_accel_max = 40.0\nscale_amount_min = 1.0\nscale_amount_max = 2.0\n'
             f'color = Color(1, 0.88, 0.66, 0.9)\n\n')

# ---- utileria 2 (2026-12-14): carro volcado y dinamita ----
# La veta de oro y las vigas en X se sacaron el mismo dia: al autor no lo convencieron (la X
# parecia flotar en el aire).
# Va al final y con su propio rng, asi no cambia nada de lo que ya estaba puesto en las salas.
rng2 = random.Random(zlib.crc32((nombre + "|utileria2").encode()))
PROPS2 = ["CarroVolcado", "CajaDinamita"]
TAM.update({p: _Img.open(KIT + p + ".png").size for p in PROPS2})
slots2 = slots[:]; rng2.shuffle(slots2)
orden2 = PROPS2[:]; rng2.shuffle(orden2)
cupo2 = max(1, int(largo_piso / 900)); puestos2 = 0
for x, y in slots2:
    if puestos2 >= cupo2: break
    prop = orden2[puestos2 % len(orden2)]
    w, h = TAM[prop]
    if not (libre(x, y, 70 + w / 2) and lejos_postes(x, 28 + w / 2) and separado(x, y, 110 + w / 2)): continue
    puestos2 += 1; usados.append((x, y))
    ext("tx_" + prop, "Texture2D", f"res://{KIT}{prop}.png")
    L.append(f'[node name="Extra{prop}{puestos2}" type="Sprite2D" parent="Utileria"]\nposition = Vector2({x:g}, {y + 4 - h / 2:g})\n'
             f'texture = ExtResource("tx_{prop}")\nflip_h = {"true" if rng2.random() < 0.5 else "false"}\n\n')
print("utileria2:", puestos2)

EXT_VIDA = "".join(EXT.values())
print("vida: props", puestos, "cautivos", cautivos, "bichos", len(bichos), "murcielagos", murcis, "gotas", gotas, "telaranas", webs, "polillas", polillas)
