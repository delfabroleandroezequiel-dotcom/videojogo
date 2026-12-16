# Agrega a una sala de la Mina las capas aprobadas en PruebaFondoSiluetasMina:
#   CapaSiluetas  -> siluetas oscuras entre el fondo pintado y la sala (z -19)
#                    horizontal: tira fija a la pantalla en vertical, parallax 0.75 en horizontal
#                    vertical (salas pozo): una sola estructura de pozo con parallax en los dos ejes
#   RocasFrente   -> tira de rocas del techo y tira de escombro del suelo, delante de todo (z 10),
#                    fijas en vertical al borde de arriba y de abajo de la sala, parallax -0.15 en x
# Es idempotente: si la sala ya tiene esas capas, las reemplaza.
#
# Uso: python tools/arte/capas_mina.py <sala.tscn> [vertical]
import re, sys

src = sys.argv[1]
VERTICAL = len(sys.argv) > 2 and sys.argv[2] == "vertical"
CARPETA = "res://assets/backgrounds/MinaCapas"
TEX = {"tx_siluetas": "CapaSiluetasVertical.png" if VERTICAL else "CapaSiluetas.png",
       "tx_rocas_frente": "RocasFrenteTileset.png", "tx_rocas_suelo": "RocasSueloB.png"}
ESC_TIRA = 1.2
ALTO_TECHO, ALTO_SUELO = 190 * ESC_TIRA, 135 * ESC_TIRA
# Reglas medidas en la sala de prueba (N01): la tira del techo arranca 42 px sobre el limite de
# camara y la del suelo 120 px por encima del de abajo. Si un suelo o techo jugable queda mas
# cerca del borde, la tira se corre para no pisarlo mas que en la prueba (8 px de puntas en el
# suelo, 90 px de estalactitas en el techo).

txt = open(src, encoding="utf-8").read()
lim = {k: int(re.search(k + r' = (-?\d+)', txt).group(1)) for k in
       ("CameraLimitLeft", "CameraLimitRight", "CameraLimitTop", "CameraLimitBottom")}
X0, X1, T, B = lim["CameraLimitLeft"], lim["CameraLimitRight"], lim["CameraLimitTop"], lim["CameraLimitBottom"]

shapes = {m.group(1): tuple(map(float, m.group(2, 3))) for m in re.finditer(
    r'\[sub_resource type="RectangleShape2D" id="([^"]+)"\]\s*size = Vector2\(([-\d.]+), ([-\d.]+)\)', txt)}
tops, bots = [], []
for m in re.finditer(r'\[node name="[^"]+" type="CollisionShape2D" parent="(?:Colisiones|PlataformasOneWay)"[^\]\n]*\]\n((?:[^\[\n].*\n|\n)*)', txt):
    p = re.search(r'position = Vector2\(([-\d.]+), ([-\d.]+)\)', m.group(1))
    s = re.search(r'shape = SubResource\("([^"]+)"\)', m.group(1))
    if not (p and s) or s.group(1) not in shapes: continue
    h = shapes[s.group(1)][1]; y = float(p.group(2))
    tops.append(y - h / 2); bots.append(y + h / 2)
suelo = max((v for v in tops if v < B - 8), default=B - 128)
techo = min((v for v in bots if v > T + 8), default=T + 96)
y_suelo = max(B - 120, suelo + 8)
y_techo = min(T - 42, techo + 90 - ALTO_TECHO)

# ancho de las tiras: con parallax -0.15 la tira se corre a la izquierda al avanzar
ancho = X1 - X0
def region(ancho_tex):
    n = int((1.15 * ancho + 1200) / ESC_TIRA / ancho_tex) + 1
    return n * ancho_tex

# ---------- quitar version anterior ----------
for nombre in ("CapaSiluetas", "RocasFrente"):
    txt = re.sub(r'\[node name="' + nombre + r'" type="Node2D" parent="\."[^\]\n]*\]\n(?:[^\[\n].*\n|\n)*', '', txt)
    txt = re.sub(r'\[node name="[^"]+" type="Sprite2D" parent="' + nombre + r'"[^\]\n]*\]\n(?:[^\[\n].*\n|\n)*', '', txt)
for i in TEX:
    txt = re.sub(r'\[ext_resource type="Texture2D"[^\n]*id="' + i + r'"\]\n', '', txt)

# ---------- recursos ----------
ext = "".join(f'[ext_resource type="Texture2D" path="{CARPETA}/{f}" id="{i}"]\n' for i, f in TEX.items())
ultimo = list(re.finditer(r'\[ext_resource [^\n]*\n', txt))[-1]
txt = txt[:ultimo.end()] + ext + txt[ultimo.end():]

# ---------- nodos ----------
if VERTICAL:
    # Una estructura de pozo centrada en la sala. Con 0.88 en y se desliza 12% de lo que sube la
    # camara: arriba de la sala se ve la parte de arriba del pozo y abajo, la de abajo.
    f = (0.75, 0.88)
    cx, cy = (X0 + X1) / 2, (T + B) / 2
    siluetas = (
        '[node name="CapaSiluetas" type="Node2D" parent="."]\n'
        f'position = Vector2({cx * (1 - f[0]):.0f}, {cy * (1 - f[1]):.0f})\n'
        'z_index = -19\nscript = ExtResource("parallax")\n'
        f'ParallaxFactor = Vector2({f[0]}, {f[1]})\nFollowCamera = true\nFitViewHeightSource = 384.0\n\n'
        '[node name="Sprite" type="Sprite2D" parent="CapaSiluetas"]\n'
        'texture = ExtResource("tx_siluetas")\n\n')
else:
    siluetas = (
        '[node name="CapaSiluetas" type="Node2D" parent="."]\n'
        'z_index = -19\nscript = ExtResource("parallax")\n'
        'ParallaxFactor = Vector2(0.75, 1)\nFollowCamera = true\nFitViewHeightSource = 384.0\n\n'
        '[node name="Sprite" type="Sprite2D" parent="CapaSiluetas"]\n'
        'texture_repeat = 2\nposition = Vector2(-8000, -132)\nscale = Vector2(2, 2)\n'
        'texture = ExtResource("tx_siluetas")\ncentered = false\nregion_enabled = true\n'
        'region_rect = Rect2(0, 0, 8000, 166)\n\n')
rocas = (
    '[node name="RocasFrente" type="Node2D" parent="."]\n'
    'z_index = 10\nscript = ExtResource("parallax")\n'
    'ParallaxFactor = Vector2(-0.15, 0)\nFollowCamera = true\n\n'
    '[node name="Techo" type="Sprite2D" parent="RocasFrente"]\n'
    f'texture_repeat = 2\nposition = Vector2({X0 - 1000}, {y_techo:.0f})\nscale = Vector2({ESC_TIRA}, {ESC_TIRA})\n'
    'texture = ExtResource("tx_rocas_frente")\ncentered = false\nregion_enabled = true\n'
    f'region_rect = Rect2(0, 0, {region(552)}, 190)\n\n'
    '[node name="Suelo" type="Sprite2D" parent="RocasFrente"]\n'
    f'texture_repeat = 2\nposition = Vector2({X0 - 1000}, {y_suelo:.0f})\nscale = Vector2({ESC_TIRA}, {ESC_TIRA})\n'
    'texture = ExtResource("tx_rocas_suelo")\ncentered = false\nregion_enabled = true\n'
    f'region_rect = Rect2(0, 0, {region(640)}, 135)\n\n')

# justo despues del fondo pintado (FondoMina y su Sprite)
m = re.search(r'\[node name="[^"]+" type="Sprite2D" parent="FondoMina"[^\]\n]*\]\n(?:[^\[\n].*\n|\n)*', txt)
txt = txt[:m.end()] + siluetas + rocas + txt[m.end():]
open(src, "w", encoding="utf-8", newline="\n").write(txt)
print(f"{src}: techo y={y_techo:.0f} suelo y={y_suelo:.0f} {'(vertical)' if VERTICAL else ''}")
