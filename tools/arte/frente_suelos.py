# Planta piezas de primer plano (escombro, piedras) delante de los suelos de una sala.
# Lee las colisiones (Colisiones/RectangleShape2D), busca las caras de arriba de la roca
# con aire encima y reparte piezas al azar a lo largo de cada tramo.
# Escribe (o reemplaza) el nodo "FrenteSuelos" en la misma escena, antes de "Oscuridad".
#
# Uso: python tools/arte/frente_suelos.py <sala.tscn> [semilla]
# Variables opcionales:
#   PIEZAS   carpeta res:// con las piezas PNG (default res://assets/backgrounds/MinaCapas/PiezasSuelo)
#   ASOMA    "min,max" px que la pieza asoma por encima del suelo (default 18,30)
#            (nunca se hunde mas que el grosor de la roca: en plataformas finas asoma mas)
#   PASO     "min,max" px entre piezas (default 110,260)
#   ESCALA   escala de las piezas (default 1)
#   ZINDEX   z de la capa (default 10)
import os, re, sys, random

src = sys.argv[1]
random.seed(int(sys.argv[2]) if len(sys.argv) > 2 else 7)
PIEZAS = os.environ.get("PIEZAS", "res://assets/backgrounds/MinaCapas/PiezasSuelo")
ASOMA = tuple(map(int, os.environ.get("ASOMA", "18,30").split(",")))
PASO = tuple(map(int, os.environ.get("PASO", "110,260").split(",")))
ESCALA = float(os.environ.get("ESCALA", "1"))
ZINDEX = int(os.environ.get("ZINDEX", "10"))
C = 32
MIN_TRAMO = 96  # tramos mas cortos no llevan piezas

txt = open(src, encoding="utf-8").read()

# ---------- piezas disponibles ----------
import struct
def tam_png(ruta):  # ancho y alto desde la cabecera IHDR, sin depender de Pillow
    with open(ruta, "rb") as fh: return struct.unpack(">II", fh.read(24)[16:24])
carpeta = PIEZAS.replace("res://", "")
archivos = sorted(f for f in os.listdir(carpeta) if f.lower().endswith(".png"))
if not archivos: sys.exit("no hay piezas en " + carpeta)
tam = {f: tam_png(os.path.join(carpeta, f)) for f in archivos}

# ---------- suelos ----------
shapes = {m.group(1): tuple(map(float, m.group(2, 3))) for m in re.finditer(
    r'\[sub_resource type="RectangleShape2D" id="([^"]+)"\]\s*size = Vector2\(([-\d.]+), ([-\d.]+)\)', txt)}
rects = []
for m in re.finditer(r'\[node name="([^"]+)" type="CollisionShape2D" parent="Colisiones"[^\]\n]*\]\n((?:[^\[\n].*\n|\n)*)', txt):
    pos = re.search(r'position = Vector2\(([-\d.]+), ([-\d.]+)\)', m.group(2))
    sh = re.search(r'shape = SubResource\("([^"]+)"\)', m.group(2))
    if not (pos and sh): continue
    w, h = shapes[sh.group(1)]
    x, y = float(pos.group(1)), float(pos.group(2))
    rects.append((x - w / 2, y - h / 2, x + w / 2, y + h / 2))

lim = {k: int(re.search(k + r' = (-?\d+)', txt).group(1)) for k in
       ("CameraLimitLeft", "CameraLimitRight", "CameraLimitTop", "CameraLimitBottom")}
X0, X1, Y0, Y1 = lim["CameraLimitLeft"], lim["CameraLimitRight"], lim["CameraLimitTop"], lim["CameraLimitBottom"]
NX, NY = (X1 - X0) // C, (Y1 - Y0) // C
solid = [[any(a <= X0 + i * C + C / 2 <= c and b <= Y0 + j * C + C / 2 <= d for (a, b, c, d) in rects)
          for i in range(NX)] for j in range(NY)]

tramos = []  # (xa, xb, y)
for j in range(1, NY):
    i = 0
    while i < NX:
        if solid[j][i] and not solid[j - 1][i]:
            k = i
            while k < NX and solid[j][k] and not solid[j - 1][k]: k += 1
            tramos.append((X0 + i * C, X0 + k * C, Y0 + j * C))
            i = k
        else: i += 1

# ---------- reparto ----------
colocadas = []  # (archivo, x, y, flip)
for (xa, xb, y) in tramos:
    if xb - xa < MIN_TRAMO: continue
    x = xa + random.randint(0, PASO[0] // 2)
    while True:
        f = random.choice(archivos)
        w, h = tam[f][0] * ESCALA, tam[f][1] * ESCALA
        if x + w > xb + w * 0.3: break  # que no cuelgue mucho del borde
        asoma = min(random.randint(*ASOMA), h)
        # grosor de roca bajo la pieza (el minimo a lo ancho): que no cuelgue al aire
        j0 = (y - Y0) // C
        cols = range(max(0, int((x - X0) // C)), min(NX, int((x + w - X0) // C) + 1))
        grosor = min(next((d for d in range(NY - j0) if not solid[j0 + d][i]), NY - j0) for i in cols) * C
        asoma = max(asoma, h - (grosor - 4))
        if asoma > h * 0.8:  # plataforma muy fina: la pieza taparia demasiado
            x += w * 0.5; continue
        colocadas.append((f, x, y - asoma, random.random() < 0.5))
        x += w + random.randint(*PASO)

# ---------- escritura ----------
def quitar_bloque(t, nombre):
    # borra el nodo y todos sus hijos directos
    t = re.sub(r'\[node name="' + nombre + r'" type="Node2D" parent="\."[^\]\n]*\]\n(?:[^\[\n].*\n|\n)*', '', t)
    return re.sub(r'\[node name="[^"]+" type="Sprite2D" parent="' + nombre + r'"[^\]\n]*\]\n(?:[^\[\n].*\n|\n)*', '', t)

txt = quitar_bloque(txt, "FrenteSuelos")
txt = re.sub(r'\[ext_resource type="Texture2D" path="' + re.escape(PIEZAS) + r'/[^"]+" id="tx_ps_\d+"\]\n', '', txt)

ids = {f: f"tx_ps_{n}" for n, f in enumerate(archivos)}
ext = "".join(f'[ext_resource type="Texture2D" path="{PIEZAS}/{f}" id="{ids[f]}"]\n' for f in archivos)
ultimo = list(re.finditer(r'\[ext_resource [^\n]*\n', txt))[-1]
txt = txt[:ultimo.end()] + ext + txt[ultimo.end():]

bloque = f'[node name="FrenteSuelos" type="Node2D" parent="."]\nz_index = {ZINDEX}\n\n'
for n, (f, x, y, flip) in enumerate(colocadas):
    bloque += (f'[node name="Pieza{n + 1}" type="Sprite2D" parent="FrenteSuelos"]\n'
               f'position = Vector2({x:.0f}, {y:.0f})\n'
               + (f'scale = Vector2({ESCALA}, {ESCALA})\n' if ESCALA != 1 else '')
               + f'texture = ExtResource("{ids[f]}")\ncentered = false\n'
               + ('flip_h = true\n' if flip else '') + '\n')
m = re.search(r'\[node name="Oscuridad"', txt)
txt = txt[:m.start()] + bloque + txt[m.start():]
open(src, "w", encoding="utf-8", newline="\n").write(txt)
print(f"{len(tramos)} tramos de suelo, {len(colocadas)} piezas")
