"""Último paso de las salas del desierto: fondo PROVISORIO con la Pirámide acercándose, losas que se rompen,
arte de la plataforma móvil, topes invisibles a los costados y una decoración mínima.
uso (después de exportar, vestir KIT=desierto y enchufar): python vestir_desierto.py <carpeta de salas>"""
import re, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from PIL import Image
from salas_desierto import SALAS
T = 32
RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
PACK = "res://assets/external/gandalfhardcore/GandalfHardcore Desert Asset Pack 32x32/GandalfHardcore Desert Background/"
KIT = "res://assets/sprites/deco/DesiertoKit/"
DECO = {"palma": ("Palmera1", 1.25), "palma2": ("Palmera2", 1.5), "bloques": ("Ruina1", 1.0), "bloques2": ("Ruina2", 1.0),
        "mata": ("Mata1", 1.0), "piedra": ("Mata2", 1.0), "piedra2": ("Mata3", 1.0), "seca": ("Mata4", 1.0)}

for g in SALAS:
    s = g(); p = os.path.join(sys.argv[1], s.nombre + ".tscn"); t = open(p, encoding="utf-8").read()
    Y = lambda fila: (fila - s.R0) * T
    ext = {"d_parallax": ("Script", "res://scripts/world/ParallaxFollow.cs"), "d_cielo": ("Texture2D", PACK + "Background layer.png"),
           "d_atras": ("Texture2D", PACK + "Back layer.png"), "d_medio": ("Texture2D", PACK + "Middle layer.png"),
           "d_frente": ("Texture2D", PACK + "Front layer.png"), "d_piramide": ("Texture2D", "res://assets/sprites/deco/piramide.png")}
    N = []
    # ── fondo provisorio (el autor pone el suyo): borrar el nodo FondoProvisorio y listo
    N.append('[node name="FondoProvisorio" type="Node2D" parent="."]\nz_index = -40\n')
    def capa(nombre, tex, fx, extra=""):
        N.append(f'[node name="{nombre}" type="Node2D" parent="FondoProvisorio"]\nscript = ExtResource("d_parallax")\nParallaxFactor = Vector2({fx}, 1)\n'
                 f'FollowCamera = true\nFitViewHeightSource = 346.0\nFitOverscan = 1.08\n')
        N.append(f'[node name="Sprite" type="Sprite2D" parent="FondoProvisorio/{nombre}"]\ntexture_repeat = 2\ntexture = ExtResource("{tex}")\n'
                 f'region_enabled = true\nregion_rect = Rect2(0, 0, 4096, 346)\n')
    capa("Cielo", "d_cielo", 1)
    N.append('[node name="Piramide" type="Node2D" parent="FondoProvisorio"]\nscript = ExtResource("d_parallax")\nParallaxFactor = Vector2(0.97, 1)\nFollowCamera = true\n')
    alto = 1024 * s.piramide
    N.append(f'[node name="Sprite" type="Sprite2D" parent="FondoProvisorio/Piramide"]\nmodulate = Color(1, 0.9, 0.75, 0.8)\nposition = Vector2({200:g}, {70 - alto * 0.36:g})\n'
             f'scale = Vector2({s.piramide:g}, {s.piramide:g})\ntexture = ExtResource("d_piramide")\n')
    capa("DunasLejos", "d_atras", 0.95); capa("DunasMedio", "d_medio", 0.9); capa("DunasCerca", "d_frente", 0.82)
    # ── topes: el cielo es abierto y sin esto se podría saltar por encima de una salida
    for lado, x in (("Oeste", -16), ("Este", s.W * T + 16)):
        N.append(f'[node name="Tope{lado}" type="CollisionShape2D" parent="Colisiones"]\nposition = Vector2({x}, {(Y(0) - 600 + Y(s.H)) / 2:g})\n'
                 f'shape = SubResource("d_tope")\n')
    sub = f'[sub_resource type="RectangleShape2D" id="d_tope"]\nsize = Vector2(32, {s.H * T + 600})\n\n'
    # ── losas que se rompen: usan la colisión de su tablón y vuelven solas
    if s.losas:
        ext["d_losa"] = ("PackedScene", "res://scenes/world/Rehusables/CrumbleFloor.tscn")
    ext["d_tx_losa"] = ("Texture2D", "res://assets/sprites/tiles/DesiertoBordes/LosaPlataforma.png")
    def nine(padre, w, y):
        return (f'[node name="Losa" type="NinePatchRect" parent="{padre}"]\noffset_left = {-w / 2 - 2:g}\noffset_top = {y:g}\noffset_right = {w / 2 + 2:g}\n'
                f'offset_bottom = {y + 30:g}\nmouse_filter = 2\ntexture = ExtResource("d_tx_losa")\npatch_margin_left = 24\npatch_margin_right = 24\naxis_stretch_horizontal = 1\n')
    for k, (x0, x1, fila) in enumerate(s.losas, 1):
        w = (x1 - x0 + 1) * T; cx = x0 * T + w / 2; top = Y(fila)
        m = re.search(r'\[node name="(Tablon\d+)" type="CollisionShape2D" parent="PlataformasOneWay"\]\nposition = Vector2\(%s, %s\)' % (re.escape(f"{cx:g}"), re.escape(f"{top + 6:g}")), t)
        col = f"LosaRota{k}"
        t = t[:m.start(1)] + col + t[m.end(1):]
        # el dibujo fijo del tablón sale de la escena de arte
        pa = p[:-5] + "_Arte.tscn"; a = open(pa, encoding="utf-8").read()
        a2 = re.sub(r'\[node name="Tablon\d+" type="NinePatchRect" parent="Tablones"\]\ntexture_repeat = 2\noffset_left = %s\noffset_top = %s\n(?:.+\n)*\n' % (re.escape(f"{x0 * T - 4:g}"), re.escape(f"{top - 4:g}")), "", a)
        assert a2 != a, (s.nombre, k); open(pa, "w", encoding="utf-8", newline="\n").write(a2)
        N.append(f'[node name="LosaQueSeRompe{k}" parent="Trampas" node_paths=PackedStringArray("AttachedCollision") instance=ExtResource("d_losa")]\n'
                 f'position = Vector2({cx:g}, {top - 8:g})\nWidth = {w:g}\nHeight = 16.0\nAttachedCollision = NodePath("../../PlataformasOneWay/{col}")\n'
                 f'Persistent = false\nRespawnDelay = 3.5\nTriggerDelay = 0.6\nShowFill = false\n')
        N.append(f'[node name="Arte" type="Node2D" parent="Trampas/LosaQueSeRompe{k}"]\nz_index = -1\nmodulate = Color(0.86, 0.72, 0.66, 1)\n')
        N.append(nine(f"Trampas/LosaQueSeRompe{k}/Arte", w, 4))
    if 'name="PlataformaMovil"' in t:
        N.append('[node name="DecoPieza15" parent="Objetos/PlataformaMovil/CollisionShape2D" index="0"]\nvisible = false\n')
        N.append(nine("Objetos/PlataformaMovil", 96, -12))
    for m in re.finditer(r'\[node name="(LosaHundible\d*)" parent="Objetos"', t):
        N.append(nine("Objetos/" + m.group(1), 94, -4))
    for m in re.finditer(r'\[node name="(ArenasMovedizas\d*)" parent="Trampas"[^\n]*\n(?:[^\[\n][^\n]*\n)*?Width = ([\d.]+)', t):
        ext["d_cresta"] = ("Texture2D", KIT + "CrestaArena.png"); w = float(m.group(2))
        N.append(f'[node name="Cresta" type="Sprite2D" parent="Trampas/{m.group(1)}"]\nz_index = 11\ntexture_repeat = 2\ntexture_filter = 1\n'
                 f'position = Vector2({w / 2:g}, 0)\ntexture = ExtResource("d_cresta")\nregion_enabled = true\nregion_rect = Rect2(0, 0, {w:g}, 6)\n')
    # la movediza se oscurece hacia el fondo hasta el color del relleno
    for m in re.finditer(r'\[node name="(ArenasMovedizas\d*)" parent="Trampas"[^\n]*\n(?:[^\[\n][^\n]*\n)*?Width = ([\d.]+)', t):
        w = float(m.group(2))
        N.append(f'[node name="Hondura" type="Polygon2D" parent="Trampas/{m.group(1)}"]\nz_index = 11\npolygon = PackedVector2Array(0, 6, {w:g}, 6, {w:g}, 60, {w:g}, 116, 0, 116, 0, 60)\n'
                 'vertex_colors = PackedColorArray(0.55, 0.3, 0.12, 0, 0.55, 0.3, 0.12, 0, 0.45, 0.24, 0.1, 0.6, 0.106, 0.063, 0.039, 1, 0.106, 0.063, 0.039, 1, 0.45, 0.24, 0.1, 0.6)\n'
                 'polygons = [PackedInt32Array(0, 1, 2, 5), PackedInt32Array(5, 2, 3, 4)]\n')
    # ── decoración mínima (z -1: detrás del jugador)
    N.append('[node name="Deco" type="Node2D" parent="."]\nz_index = -3\n')
    for k, (tipo, cx, cy) in enumerate(s.deco, 1):
        arch, esc = DECO[tipo]; ext["d_" + arch] = ("Texture2D", KIT + arch + ".png")
        h = Image.open(os.path.join(RAIZ, KIT[6:], arch + ".png")).height * esc
        N.append(f'[node name="{arch}{k}" type="Sprite2D" parent="Deco"]\ntexture_filter = 1\nposition = Vector2({s.wx(cx)}, {s.wy_piso(cy) + 4 - h / 2:g})\nscale = Vector2({esc}, {esc})\n'
                 f'flip_h = {"true" if k % 2 else "false"}\ntexture = ExtResource("d_{arch}")\n')
    i = [m.end() for m in re.finditer(r'\[ext_resource [^\n]*\n', t)][-1]
    t = t[:i] + "".join(f'[ext_resource type="{a}" path="{b}" id="{k}"]\n' for k, (a, b) in ext.items()) + t[i:]
    i = t.index("[node "); t = t[:i] + sub + t[i:]
    e = re.search(r'\n\[connection ', t); e = e.start() if e else len(t)
    t = t[:e].rstrip("\n") + "\n\n" + "\n".join(N) + "\n" + t[e:].lstrip("\n")
    if s.nombre.endswith("Canon"): t += '\n[editable path="Objetos/PlataformaMovil"]\n'
    open(p, "w", encoding="utf-8", newline="\n").write(t); print("vestida", s.nombre)
