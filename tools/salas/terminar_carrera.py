"""Lo que MinaN10b_Carrera lleva además de una sala común (2026-12-23). Correr después de
exportar.py + vestir_sala.py + enchufar_arte.py; es idempotente.
La sala mide ~94.000 px: con parallax 0.9 una sola imagen de fondo queda atrás a los pocos segundos.
Acá el fondo se repite espejado (sin costura) y se agrega la capa de siluetas, las dos con largo de
sobra para toda la carrera. También pone la salida a la altura de la estación.
Y limpia la vía: nada de utilería ni bichos en el piso entre la vagoneta y la estación, así todo lo que
aparece sobre los rieles es un obstáculo (el autor no distinguía la basura del decorado).
usar: python terminar_carrera.py <MinaN10b_Carrera.tscn>"""
import re, sys, math
p = sys.argv[1]
s = open(p, encoding="utf-8").read()
largo = int(re.search(r"CameraLimitRight = (\d+)", s).group(1))

# fondo pintado: 1717x916 a escala ~1.5; se corre 0.1 x largo
n = math.ceil((largo * 0.1 / 1.5 + 2500) / 1717) + 1
fondo = ('texture_repeat = 3\nposition = Vector2(-1300, -458)\ntexture = ExtResource("tx_fondo")\ncentered = false\n'
         f'region_enabled = true\nregion_rect = Rect2(0, 0, {n * 1717}, 916)\n')
s = re.sub(r'(\[node name="Sprite" type="Sprite2D" parent="FondoMina"[^\]\n]*\]\n)(?:[^\[\n].*\n)*', lambda m: m.group(1) + fondo, s)

# siluetas (como capas_mina.py, pero largas): se corren 0.25 x largo, a escala ~1.1 x 2
s = re.sub(r'\[node name="CapaSiluetas" type="Node2D"[^\]\n]*\]\n(?:[^\[\n].*\n|\n)*', '', s)
s = re.sub(r'\[node name="[^"]+" type="Sprite2D" parent="CapaSiluetas"[^\]\n]*\]\n(?:[^\[\n].*\n|\n)*', '', s)
s = re.sub(r'\[ext_resource [^\n]*id="tx_siluetas"\]\n', '', s)
u = list(re.finditer(r'\[ext_resource [^\n]*\n', s))[-1].end()
s = s[:u] + '[ext_resource type="Texture2D" path="res://assets/backgrounds/MinaCapas/CapaSiluetas.png" id="tx_siluetas"]\n' + s[u:]
ancho = math.ceil((largo * 0.25 / 2.2 + 1500) / 544) * 544
capa = ('[node name="CapaSiluetas" type="Node2D" parent="."]\nz_index = -19\nscript = ExtResource("parallax")\n'
        'ParallaxFactor = Vector2(0.75, 1)\nFollowCamera = true\nFitViewHeightSource = 384.0\n\n'
        '[node name="Sprite" type="Sprite2D" parent="CapaSiluetas"]\ntexture_repeat = 2\nposition = Vector2(-1200, -132)\n'
        'scale = Vector2(2, 2)\ntexture = ExtResource("tx_siluetas")\ncentered = false\nregion_enabled = true\n'
        f'region_rect = Rect2(0, 0, {ancho}, 166)\n\n')
m = re.search(r'\[node name="Sprite" type="Sprite2D" parent="FondoMina"[^\]\n]*\]\n(?:[^\[\n].*\n|\n)*', s)
s = s[:m.end()] + capa + s[m.end():]

s = re.sub(r'(\[node name="HaciaContrapesos"[^\n]*\nposition = Vector2\(\d+), 640\)', r'\1, 592)', s)
open(p, "w", encoding="utf-8", newline="\n").write(s)
print("carrera terminada: largo", largo, "fondo x", n)

# vía limpia
a = p.replace(".tscn", "_Arte.tscn")
t = open(a, encoding="utf-8").read()
m = re.search(r'\[node name="VagonetaCarrera"[^\n]*\n(?:[^\[\n].*\n)*', s)
x0 = float(re.search(r"position = Vector2\(([-\d.]+)", m.group(0)).group(1)) - 60
fin = largo - 30 * 32 + 60  # la estación
sacados = []
def limpiar(b):
    # Sin faroles (2026-12-25, autor): la carrera va a oscuras.
    if re.match(r'\[node name="Farol\d+"[^\]]*parent="Luces"|\[node [^\]]*parent="Luces/Farol', b):
        return ""
    n = re.match(r'\[node name="([^"]+)"[^\]]*parent="(Utileria|Vida)"', b)
    pos = re.search(r"position = Vector2\(([-\d.]+)", b)
    if n and pos and x0 < float(pos.group(1)) < fin and not re.match(r"Polea|Murcielago|Gota|Telarana", n.group(1)):
        sacados.append(n.group(1)); return ""
    h = re.match(r'\[node [^\]]*parent="Utileria/([^"/]+)"', b)
    return "" if h and h.group(1) in sacados else b
t = "".join(limpiar(b) for b in re.split(r"(?=^\[node )", t, flags=re.M))
usados = set(re.findall(r'ExtResource\("([^"]+)"\)', t))
t = re.sub(r'\[ext_resource [^\n]*id="([^"]+)"\]\n', lambda m: m.group(0) if m.group(1) in usados else "", t)
open(a, "w", encoding="utf-8", newline="\n").write(t)
print("vía limpia: sacados", len(sacados))
