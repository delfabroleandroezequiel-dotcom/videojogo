# Variante cueva (verde) de capas_mina.py, para salas de cueva hechas a mano con TileMapLayers
# (primera: InteriorCueva1Esmeralda, 2026-12-16). Agrega:
#   CapaSiluetasCueva -> siluetas verde-negras (hongos gigantes, estalagmitas, arcos en ruinas)
#                        entre el fondo pintado y la sala; fija a la pantalla en vertical, parallax 0.75 en x
#   RocasFrenteCueva  -> tira de techo con estalactitas y musgo y tira de suelo con rocas, helechos y
#                        hongos que brillan, delante de todo (z 10), parallax -0.15 en x
# Piezas de PixelLab en assets/backgrounds/CuevaCapas/. Se repiten en espejo (texture_repeat 3),
# así no hay costura entre copias.
# Las tiras quedan fijas en y: el suelo tapa el borde de abajo de la sala desde el piso jugable,
# el techo asoma por arriba de la vista cuando la cámara está abajo (VISTA_ALTO = alto visible).
# Es idempotente.
#
# Uso: python tools/arte/capas_cueva.py <sala.tscn> <y_piso_jugable> [y_techo_tira]
import re, sys

src, PISO = sys.argv[1], float(sys.argv[2])
CARPETA = "res://assets/backgrounds/CuevaCapas"
TEX = {"tx_cueva_siluetas": "CapaSiluetasVerdeSinTecho.png", "tx_cueva_techo": "RocasTechoVerde.png",
       "tx_cueva_suelo": "RocasSueloVerde.png"}
ESC, ANCHO_TEX = 1.2, 528
VISTA_ALTO = 375

txt = open(src, encoding="utf-8").read()
lim = {k: int(re.search(k + r' = (-?\d+)', txt).group(1)) for k in
       ("CameraLimitLeft", "CameraLimitRight", "CameraLimitTop", "CameraLimitBottom")}
X0, X1, B = lim["CameraLimitLeft"], lim["CameraLimitRight"], lim["CameraLimitBottom"]
# suelo: la pieza tiene 44 px vacíos arriba; las puntas asoman 20 px sobre el piso jugable y las
# rocas arrancan unos 35 px debajo (con 8 px, como en la mina, casi no se veía)
y_suelo = PISO - 20 - 44 * ESC
# techo: con la cámara abajo del todo, las estalactitas bajan ~140 px desde el borde de la vista
y_techo = float(sys.argv[3]) if len(sys.argv) > 3 else (B - VISTA_ALTO) - 110
n = int((1.15 * (X1 - X0) + 1200) / ESC / ANCHO_TEX) + 1
region = n * ANCHO_TEX

for nombre in ("CapaSiluetasCueva", "RocasFrenteCueva"):
    txt = re.sub(r'\[node name="' + nombre + r'" type="Node2D" parent="\."[^\]\n]*\]\n(?:[^\[\n].*\n|\n)*', '', txt)
    txt = re.sub(r'\[node name="[^"]+" type="Sprite2D" parent="' + nombre + r'"[^\]\n]*\]\n(?:[^\[\n].*\n|\n)*', '', txt)
for i in TEX:
    txt = re.sub(r'\[ext_resource type="Texture2D"[^\n]*id="' + i + r'"\]\n', '', txt)

par = re.search(r'\[ext_resource [^\n]*path="res://scripts/world/ParallaxFollow.cs" id="([^"]+)"\]', txt)
ext = "".join(f'[ext_resource type="Texture2D" path="{CARPETA}/{f}" id="{i}"]\n' for i, f in TEX.items())
if par:
    pid = par.group(1)
else:
    pid = "parallax_cueva"
    ext += f'[ext_resource type="Script" path="res://scripts/world/ParallaxFollow.cs" id="{pid}"]\n'
ultimo = list(re.finditer(r'\[ext_resource [^\n]*\n', txt))[-1]
txt = txt[:ultimo.end()] + ext + txt[ultimo.end():]

capas = (
    '[node name="CapaSiluetasCueva" type="Node2D" parent="."]\n'
    f'z_index = -9\nscript = ExtResource("{pid}")\n'
    'ParallaxFactor = Vector2(0.75, 1)\nFollowCamera = true\nFitViewHeightSource = 384.0\n\n'
    '[node name="Sprite" type="Sprite2D" parent="CapaSiluetasCueva"]\n'
    # escala 1.4 y oscurecidas: a 2 tapaban el fondo pintado entero
    'texture_repeat = 3\nmodulate = Color(0.36, 0.32, 0.35, 1)\nposition = Vector2(-8000, -114)\nscale = Vector2(1.4, 1.4)\n'
    'texture = ExtResource("tx_cueva_siluetas")\ncentered = false\nregion_enabled = true\n'
    'region_rect = Rect2(0, 0, 8448, 224)\n\n'
    '[node name="RocasFrenteCueva" type="Node2D" parent="."]\n'
    f'z_index = 10\nscript = ExtResource("{pid}")\n'
    'ParallaxFactor = Vector2(-0.15, 0)\nFollowCamera = true\n\n'
    '[node name="Techo" type="Sprite2D" parent="RocasFrenteCueva"]\n'
    f'texture_repeat = 3\nposition = Vector2({X0 - 1000}, {y_techo:.0f})\nscale = Vector2({ESC}, {ESC})\n'
    'texture = ExtResource("tx_cueva_techo")\ncentered = false\nregion_enabled = true\n'
    f'region_rect = Rect2(0, 0, {region}, 224)\n\n'
    '[node name="Suelo" type="Sprite2D" parent="RocasFrenteCueva"]\n'
    f'texture_repeat = 3\nposition = Vector2({X0 - 1000}, {y_suelo:.0f})\nscale = Vector2({ESC}, {ESC})\n'
    'texture = ExtResource("tx_cueva_suelo")\ncentered = false\nregion_enabled = true\n'
    f'region_rect = Rect2(0, 0, {region}, 224)\n\n')

# al final del grupo de fondos (antes del primer nodo que no cuelga de "Fondos")
m = list(re.finditer(r'\[node name="[^"]+"[^\]\n]*parent="(?:Fondos|FondoMina)[^"]*"[^\]\n]*\]\n(?:[^\[\n].*\n|\n)*', txt))[-1]
txt = txt[:m.end()] + capas + txt[m.end():]
# Tinte suave (2026-12-16, "el verde chilla"): el fondo y los bordes pintados tienen el doble de verde
# que de rojo; se compensa multiplicando el verde a la baja para que queden musgo apagado.
txt = re.sub(r'(\[node name="FondoMina"[^\n]*\]\n)modulate = Color\([^)]*\)', r'\1modulate = Color(0.49, 0.48, 0.52, 1)', txt)
txt = re.sub(r'(\[node name="Arte" parent="\." instance=ExtResource\("arte"\)\]\n)(?:modulate = Color\([^)]*\)\n)?', r'\1modulate = Color(0.9, 0.8, 0.88, 1)\n', txt)
open(src, "w", encoding="utf-8", newline="\n").write(txt)
print(f"{src}: techo y={y_techo:.0f} suelo y={y_suelo:.0f} tiras {region}px")
