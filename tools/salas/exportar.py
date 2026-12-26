"""Write each room as a Godot scene (greybox collision blocks + pieces).
usage: python exportar.py outdir"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import importlib
MOD = importlib.import_module(os.environ.get('SALAS_MOD', 'salas'))
SALAS, ruta = MOD.SALAS, MOD.ruta
FONDO = getattr(MOD, 'FONDO', 'mina')
ZONA = getattr(MOD, 'ZONA', 'MINA_ZONA_NOMBRE')
from sala import T

out = sys.argv[1]; os.makedirs(out, exist_ok=True)

RES = {
    "bootstrap": ("Script", "res://scripts/save/LevelBootstrap.cs"),
    "camara": ("Resource", "res://resources/camera/OpenZoneCamera.tres"),
    "jugador": ("PackedScene", "res://scenes/player/Player.tscn"),
    "transicion": ("PackedScene", "res://scenes/world/LevelTransition.tscn"),
    "hoguera": ("PackedScene", "res://scenes/world/SavePoint.tscn"),
    "cofre": ("PackedScene", "res://scenes/world/Rehusables/Chest.tscn"),
    "escalera": ("PackedScene", "res://scenes/world/Ladder.tscn"),
    "ascensor": ("PackedScene", "res://scenes/world/Elevator.tscn"),
    "palanca": ("PackedScene", "res://scenes/world/Lever.tscn"),
    "reja": ("PackedScene", "res://scenes/world/Door.tscn"),
    "tx_reja": ("Texture2D", "res://assets/sprites/deco/MinaKit/RejaMina.png"),
    "podrido": ("PackedScene", "res://scenes/world/Rehusables/CrumbleFloor.tscn"),
    "tx_tablon": ("Texture2D", "res://assets/sprites/tiles/MinaBordes/Tablon.png"),
    "derrumbe": ("PackedScene", "res://scenes/world/Rehusables/DerrumbeTecho.tscn"),
    "grisu": ("PackedScene", "res://scenes/world/Rehusables/BolsaGrisu.tscn"),
    "muro": ("PackedScene", "res://scenes/world/Rehusables/MuroCargado.tscn"),
    "rata": ("PackedScene", "res://scenes/world/Enemigos/RataPlaga.tscn"),
    "pinchos": ("PackedScene", "res://scenes/world/Rehusables/SpikeAccordion.tscn"),
    "pinchos_mina": ("PackedScene", "res://scenes/world/Rehusables/PinchosMina.tscn"),
    "murcielago": ("PackedScene", "res://scenes/world/Enemigos/MurcielagoChico.tscn"),
    "garrote": ("PackedScene", "res://scenes/world/Enemigos/Bandido5Garrote.tscn"),
    "dagas": ("PackedScene", "res://scenes/world/Enemigos/BandidoDagas.tscn"),
    "bombas": ("PackedScene", "res://scenes/world/Enemigos/Bandido4Bombas.tscn"),
    "tx_fondo": ("Texture2D", "res://assets/sprites/deco/Caverna minera con vetas doradas.png"),  # el de las 14 salas MinaN
    "parallax": ("Script", "res://scripts/world/ParallaxFollow.cs"),
    "llave": ("PackedScene", "res://scenes/world/ItemPickup.tscn"),
    "cubo": ("PackedScene", "res://scenes/world/Rehusables/BloqueFurioso.tscn"),
    "placa": ("PackedScene", "res://scenes/world/Rehusables/PlacaDePresion.tscn"),
    "arana": ("PackedScene", "res://scenes/world/Enemigos/SpiderEnemy.tscn"),
    "aranaoscura": ("PackedScene", "res://scenes/world/Enemigos/SpiderEnemyDark.tscn"),
    "bandido4": ("PackedScene", "res://scenes/world/Enemigos/Bandido4.tscn"),
    "bandido5": ("PackedScene", "res://scenes/world/Enemigos/Bandido5.tscn"),
    "bandido6": ("PackedScene", "res://scenes/world/Enemigos/Bandido6.tscn"),
    "bandido7": ("PackedScene", "res://scenes/world/Enemigos/Bandido7.tscn"),
    "niebla": ("PackedScene", "res://scenes/world/Rehusables/NieblaFondo.tscn"),
    "via": ("PackedScene", "res://scenes/world/Rehusables/Vagoneta.tscn"),
    "suelta": ("PackedScene", "res://scenes/world/Rehusables/VagonetaSuelta.tscn"),
    "acido": ("PackedScene", "res://scenes/world/Rehusables/PozaAcido.tscn"),
    "escombro": ("PackedScene", "res://scenes/world/Rehusables/ParedEscombro.tscn"),
    "emboscada": ("PackedScene", "res://scenes/world/Rehusables/EmboscadaVagoneta.tscn"),
    "secreto": ("PackedScene", "res://scenes/world/Rehusables/SecretWall.tscn"),
    "tx_pared": ("Texture2D", "res://assets/sprites/tiles/MinaBordes/BordePared.png"),
    "cangilones": ("PackedScene", "res://scenes/world/Rehusables/Cangilones.tscn"),
    "contrapeso": ("PackedScene", "res://scenes/world/Rehusables/Contrapeso.tscn"),
    "jefe": ("PackedScene", "res://scenes/world/Boss.tscn"),
    "calavera": ("PackedScene", "res://scenes/world/Enemys/LargeSkullBoss.tscn"),
    "niebla_jefe": ("PackedScene", "res://scenes/world/Rehusables/BossFogWall.tscn"),
    "pendulo": ("PackedScene", "res://scenes/world/Rehusables/PendulumTrap.tscn"),
    "sierra": ("PackedScene", "res://scenes/world/Rehusables/SawTrap.tscn"),
    "aplastante": ("PackedScene", "res://scenes/world/Rehusables/CrushingPlatformSmall.tscn"),
    "roca_rodante": ("PackedScene", "res://scenes/world/Rehusables/RocaRodante.tscn"),
    "veneno": ("PackedScene", "res://scenes/world/Rehusables/PoisonPool.tscn"),
    "alathea": ("Script", "res://scripts/world/PuntoAlathea.cs"),
    "alathea_frames": ("SpriteFrames", "res://resources/sprites/AlatheaPixelLabSpriteFrames.tres"),
}
ROCA = "Color(0.1, 0.1, 0.12, 1)"
BORDE = "Color(0.45, 0.4, 0.33, 1)"
MADERA = "Color(0.62, 0.46, 0.27, 1)"
# Piezas propias de un modulo de salas: tipo -> (tipo_res, ruta, nombre_nodo, dy, padre).
# dy: cuanto sube desde el piso; con c["techo"] se cuelga del techo de esa fila (y baja dy).
EXTRA = getattr(MOD, 'EXTRA', {})
RES.update({k: (v[0], v[1]) for k, v in EXTRA.items()})
RES.update(getattr(MOD, 'RES_EXTRA', {}))  # recursos sueltos que una cosa nombra en sus props ("usa")
if "tx_reja_zona" in RES: RES["tx_reja"] = RES["tx_reja_zona"]  # a module's own gate art (RES_EXTRA["tx_reja_zona"])
if getattr(MOD, 'FONDO_RUTA', None): RES["tx_fondo"] = ("Texture2D", MOD.FONDO_RUTA)
AIRE = getattr(MOD, "AIRE", "Color(0.17, 0.18, 0.22, 1)")  # color del aire (sin fondo pintado)
ENEMIGOS = ("rata", "murcielago", "garrote", "dagas", "bombas", "arana", "aranaoscura", "bandido4", "bandido5", "bandido6", "bandido7")
NOMBRE_ENEMIGO = {"rata": "Rata", "murcielago": "Murcielago", "garrote": "BandidoGarrote", "dagas": "BandidoDagas", "bombas": "BandidoBombas", "arana": "Arana", "aranaoscura": "AranaOscura", "bandido4": "Bandido4_", "bandido5": "Bandido5_", "bandido6": "Bandido6_", "bandido7": "Bandido7_"}


def rect_merge(s):
    """Greedy merge of rock cells into rectangles (x0, y0, x1, y1) inclusive."""
    used = [[False] * s.W for _ in range(s.H)]
    rects = []
    for y in range(s.H):
        x = 0
        while x < s.W:
            if s.g[y][x] != '#' or used[y][x]:
                x += 1; continue
            x1 = x
            while x1 + 1 < s.W and s.g[y][x1 + 1] == '#' and not used[y][x1 + 1]:
                x1 += 1
            y1 = y
            while y1 + 1 < s.H and all(s.g[y1 + 1][xx] == '#' and not used[y1 + 1][xx] for xx in range(x, x1 + 1)):
                y1 += 1
            for yy in range(y, y1 + 1):
                for xx in range(x, x1 + 1):
                    used[yy][xx] = True
            rects.append((x, y, x1, y1))
            x = x1 + 1
    return rects


def runs(s, ch, filtro=None):
    """Horizontal runs of cells == ch (optionally filtered) as (x0, x1, y)."""
    res = []
    for y in range(s.H):
        x = 0
        while x < s.W:
            if s.g[y][x] == ch and (filtro is None or filtro(x, y)):
                x0 = x
                while x + 1 < s.W and s.g[y][x + 1] == ch and (filtro is None or filtro(x + 1, y)):
                    x += 1
                res.append((x0, x, y))
            x += 1
    return res


def f(v):
    return f"{v:g}"


def dec(v):
    # propiedad decimal: siempre con punto. El editor de Godot descarta "Length = 320" en un float de C# sin
    # [Tool] y al guardar la escena vuelve al valor por defecto (pasó con las escaleras de la cueva 3).
    r = f"{v:g}"
    return r if "." in r or "e" in r else r + ".0"


def exportar(s):
    nodos, conexiones, shapes = [], [], {}
    usados = {"bootstrap", "camara", "jugador", "transicion"} | (set() if FONDO == "cueva" else {"tx_fondo", "parallax"})
    Y = lambda fila: (fila - s.R0) * T       # world y of a row's top edge

    def shape(w, h):
        k = f"R_{int(w)}x{int(h)}"
        shapes[k] = (w, h)
        return k

    def nodo(cab, props):
        nodos.append(cab + "\n" + "\n".join(props) + ("\n" if props else ""))

    # ── rock ──
    for i, (x0, y0, x1, y1) in enumerate(rect_merge(s), 1):
        w, h = (x1 - x0 + 1) * T, (y1 - y0 + 1) * T
        cx, cy = x0 * T + w / 2, Y(y0) + h / 2
        nodo(f'[node name="Roca{i}" type="CollisionShape2D" parent="Colisiones"]',
             [f"position = Vector2({f(cx)}, {f(cy)})", f'shape = SubResource("{shape(w, h)}")'])
        nodo(f'[node name="Roca{i}" type="ColorRect" parent="Visible"]',
             [f"offset_left = {dec(x0 * T)}", f"offset_top = {dec(Y(y0))}", f"offset_right = {dec((x1 + 1) * T)}",
              f"offset_bottom = {dec(Y(y1 + 1))}", f"color = {ROCA}"])
    # surface lips (rock with open air above): the detail lives on the edge
    lip = lambda x, y: y > 0 and s.g[y - 1][x] in ".="
    for i, (x0, x1, y) in enumerate(runs(s, '#', lip), 1):
        nodo(f'[node name="Borde{i}" type="ColorRect" parent="Visible"]',
             [f"offset_left = {dec(x0 * T)}", f"offset_top = {dec(Y(y))}", f"offset_right = {dec((x1 + 1) * T)}",
              f"offset_bottom = {dec(Y(y) + 4)}", f"color = {BORDE}"])
    # ── ramps (one triangle each) ──
    for i, (x0, fb, n, sube) in enumerate(s.rampas, 1):
        xa, xb, yb, yt = x0 * T, (x0 + 2 * n) * T, Y(fb), Y(fb - n)
        pts = [(xa, yb), (xb, yt), (xb, yb)] if sube else [(xa, yt), (xb, yb), (xa, yb)]
        arr = ", ".join(f"{f(a)}, {f(b)}" for a, b in pts)
        nodo(f'[node name="Rampa{i}" type="CollisionPolygon2D" parent="Colisiones"]', [f"polygon = PackedVector2Array({arr})"])
        nodo(f'[node name="Rampa{i}" type="Polygon2D" parent="Visible"]', [f"color = {ROCA}", f"polygon = PackedVector2Array({arr})"])
        a, b = (pts[0], pts[1]) if sube else (pts[0], pts[1])
        nodo(f'[node name="Rampa{i}Borde" type="Line2D" parent="Visible"]',
             [f"points = PackedVector2Array({f(a[0])}, {f(a[1])}, {f(b[0])}, {f(b[1])})", "width = 4.0",
              f"default_color = {BORDE}"])
    # ── one-way planks ──
    podridos = {(c["cx"] + k, c["cy"]) for c in s.cosas if c["tipo"] == "podrido" for k in range(c["ancho"])}
    for i, (x0, x1, y) in enumerate(runs(s, '='), 1):
        w = (x1 - x0 + 1) * T
        nodo(f'[node name="Tablon{i}" type="CollisionShape2D" parent="PlataformasOneWay"]',
             [f"position = Vector2({f(x0 * T + w / 2)}, {f(Y(y) + 6)})", f'shape = SubResource("{shape(w, 12)}")',
              "one_way_collision = true"])
        nodo(f'[node name="Tablon{i}" type="ColorRect" parent="Visible"]',
             [f"offset_left = {dec(x0 * T)}", f"offset_top = {dec(Y(y))}", f"offset_right = {dec((x1 + 1) * T)}",
              f"offset_bottom = {dec(Y(y) + 8)}", f"color = {MADERA}"])
    # ── things ──
    n_en = {}
    for c in s.cosas:
        t = c["tipo"]; x = s.wx(c["cx"]); piso = s.wy_piso(c["cy"])
        if t == "jugador":
            continue
        if t == "pendiente":
            nodo(f'[node name="{c["nombre"]}" type="Marker2D" parent="."]', [f"position = Vector2({f(x)}, {f(piso - 40)})"])
            continue
        if t == "fin_reja":
            # zona invisible: al tocarla el jugador se abre la reja (y con su PersistenceId queda abierta)
            w, h = c["ancho"] * T, c["alto"] * T
            nodo(f'[node name="{c["nombre"]}" type="Area2D" parent="."]',
                 [f"position = Vector2({f(c['cx'] * T + T / 2)}, {f(piso - h / 2)})", "collision_layer = 0", "collision_mask = 2"])
            nodo(f'[node name="CollisionShape2D" type="CollisionShape2D" parent="{c["nombre"]}"]', [f'shape = SubResource("{shape(w, h)}")'])
            conexiones.append(f'[connection signal="body_entered" from="{c["nombre"]}" to="{c["reja"]}" method="Open" unbinds=1]')
            continue
        usados.add(t)
        if t in EXTRA:
            _, _, nom, dy, padre = EXTRA[t]; n_en[t] = n_en.get(t, 0) + 1
            usados.update(c.get("usa", []))
            y = Y(c["techo"]) + dy if c.get("techo") is not None else piso - dy
            y += c.get("ajuste_y", 0)  # px fino (p.ej. piezas que el usuario movió a mano en Godot)
            props = [f"position = Vector2({f(x + c.get('dx', 0))}, {f(y)})"] + c.get("props", [])
            nodo(f'[node name="{c.get("nombre", nom + str(n_en[t]))}" parent="{padre}" instance=ExtResource("{t}")]', props)
        elif t in ENEMIGOS:
            n_en[t] = n_en.get(t, 0) + 1
            nombre = NOMBRE_ENEMIGO[t] + str(n_en[t])
            dy = 0 if t == "murcielago" else 40
            if c.get("dormido"):  # murcielago colgado del techo cuya fila de aire mas alta es `techo`
                nodo(f'[node name="{nombre}" parent="Enemigos" instance=ExtResource("{t}")]',
                     [f"position = Vector2({f(x + c.get('dx', 0))}, {f(Y(c['techo']) + 12 + c.get('dy', 0))})", "StartsAsleep = true"])
            else:
                nodo(f'[node name="{nombre}" parent="Enemigos" instance=ExtResource("{t}")]', [f"position = Vector2({f(x)}, {f(piso - dy - (16 if t == 'murcielago' else 0))})"])
        elif t == "pinchos":
            # accordion of mine spikes (128 px each) whose left edge is cell cx, on the floor of cell cy
            n = c.get("cantidad", 1); usados.add("pinchos_mina")
            nodo(f'[node name="{c.get("nombre", "PinchosMina")}" parent="Trampas" instance=ExtResource("pinchos")]',
                 [f"position = Vector2({f(c['cx'] * T + 64)}, {f(piso)})", 'Pieza = ExtResource("pinchos_mina")',
                  f"Count = {n}", "Spacing = 128.0"])
        elif t == "hoguera":
            nodo('[node name="Hoguera" parent="." instance=ExtResource("hoguera")]', [f"position = Vector2({f(x)}, {f(piso - 6)})"])
        elif t == "cofre":
            nodo(f'[node name="{c["nombre"]}" parent="Objetos" instance=ExtResource("cofre")]',
                 [f"position = Vector2({f(x)}, {f(piso - c.get('dy', 24))})", f"GoldReward = {c['oro']}"] + c.get("props", []))
        elif t == "reja":
            alto = c["alto"] * T
            nodo(f'[node name="{c.get("nombre", "RejaAtajo")}" parent="." instance=ExtResource("reja")]',
                 [f"position = Vector2({f(x)}, {f(piso - alto / 2)})", "RequiresLever = true", "Horizontal = false",
                  f"SlideDistance = {dec(alto)}", f"Width = {dec(alto)}", f'PersistenceId = "{c["id"]}"']
                 # mine gates get the iron portcullis (drawn for a 6-tile gate: shorter ones show its top)
                 + (['Arte = ExtResource("tx_reja")'] if s.nombre.startswith("MinaN") or "tx_reja_zona" in RES else []) + c.get("props", []))
            if s.nombre.startswith("MinaN") or "tx_reja_zona" in RES:
                usados.add("tx_reja")
        elif t == "palanca":
            nodo(f'[node name="{c["nombre"]}" parent="." instance=ExtResource("palanca")]',
                 [f"position = Vector2({f(x)}, {f(piso - 16)})", "SingleUse = true"])
            conexiones.append(f'[connection signal="Activated" from="{c["nombre"]}" to="{c.get("objetivo", c.get("reja", "RejaAtajo"))}" method="{c.get("metodo", "Open")}"]')
        elif t == "ascensor":
            # Elevator.tscn draws the car's floor 39 px below its origin (collision at y 47, 16 tall)
            # and the chain art from 30 px above it: place the origin so the car is flush with the
            # floor, and stretch the chain up to the shaft's ceiling instead of the top stop.
            AUTO_TOPE, CADENA_ARRIBA = 39, 30
            base = piso - AUTO_TOPE
            dist = (c["cy"] + 1 - c["hasta"]) * T
            r = c["hasta"] - 1
            while r > 0 and s.g[r][c["cx"]] != '#':
                r -= 1
            techo = (r + 1 - s.R0) * T
            nodo('[node name="Malacate" parent="Objetos" instance=ExtResource("ascensor")]',
                 [f"position = Vector2({f(s.wx(c['cx']) + T / 2)}, {f(base)})", f"TravelDistance = {dec(dist)}",
                  f"DrawnDistance = {dec(base - techo - CADENA_ARRIBA)}", "PointStart = 0.0", "Speed = 90.0"])

            def palanca_en_piso(cx, fila_piso, dx):
                # walks away from the shaft until the lever stands on rock with air above, one cell in from the lip
                paso = -1 if dx < 0 else 1
                col = cx + dx
                while 0 < col < len(s.g[0]) - 1 and not (s.g[fila_piso][col] == '#' and s.g[fila_piso - 1][col] != '#'):
                    col += paso
                if 0 < col + paso < len(s.g[0]) and s.g[fila_piso][col + paso] == '#' and s.g[fila_piso - 1][col + paso] != '#':
                    col += paso
                return s.wx(col)
            arriba = s.wy_piso(c["hasta"] - 1)
            nodo('[node name="LlamarAbajo" parent="Objetos" instance=ExtResource("palanca")]',
                 [f"position = Vector2({f(palanca_en_piso(c['cx'], c['cy'] + 1, c.get('abajo_dx', 3)))}, {f(piso - 16)})",
                  'ElevatorPath = NodePath("../Malacate")'])
            nodo('[node name="LlamarArriba" parent="Objetos" instance=ExtResource("palanca")]',
                 [f"position = Vector2({f(palanca_en_piso(c['cx'], c['hasta'], c.get('arriba_dx', -3)))}, {f(arriba - 16)})",
                  'ElevatorPath = NodePath("../Malacate")', "CallsToTop = true"])
            usados.add("palanca")
        elif t == "podrido":
            w = c["ancho"] * T; x0 = c["cx"] * T; top = Y(c["cy"])
            nodo('[node name="TablonPodrido" type="CollisionShape2D" parent="PlataformasOneWay"]',
                 [f"position = Vector2({f(x0 + w / 2)}, {f(top + 6)})", f'shape = SubResource("{shape(w, 12)}")',
                  "one_way_collision = true"])
            nodo('[node name="TablonPodridoTrampa" parent="Trampas" node_paths=PackedStringArray("AttachedCollision") instance=ExtResource("podrido")]',
                 [f"position = Vector2({f(x0 + w / 2)}, {f(top - 8)})", f"Width = {dec(w)}", "Height = 16.0",
                  'AttachedCollision = NodePath("../../PlataformasOneWay/TablonPodrido")', "Persistent = false",
                  "RespawnDelay = 4.0"])
            # Arte propio del tablón: CrumbleFloor sacude/oculta el hijo "Arte" junto con la colisión.
            nodo('[node name="Arte" type="Node2D" parent="Trampas/TablonPodridoTrampa"]',
                 ["z_index = -1", "modulate = Color(0.72, 0.66, 0.55, 1)"])
            nodo('[node name="Tablon" type="NinePatchRect" parent="Trampas/TablonPodridoTrampa/Arte"]',
                 ["texture_repeat = 2", f"offset_left = {dec(-w / 2)}", "offset_top = 4.0", f"offset_right = {dec(w / 2)}",
                  "offset_bottom = 34.0", "mouse_filter = 2", 'texture = ExtResource("tx_tablon")',
                  "patch_margin_left = 24", "patch_margin_right = 24", "axis_stretch_horizontal = 1"])
            usados.add("tx_tablon")
        elif t == "derrumbe":
            techo = Y(c["techo"]); drop = piso - techo
            nodo('[node name="DerrumbeEscalon" parent="Trampas" instance=ExtResource("derrumbe")]',
                 [f"position = Vector2({f(x)}, {f(techo)})", f"Width = {dec(c['ancho'] * T)}", f"Drop = {dec(drop)}",
                  f"RubbleHeight = {dec(c['escombro'])}", f'PersistenceId = "{c["id"]}"'])
        elif t == "grisu":
            w, h = c["ancho"] * T, c["alto"] * T
            nodo('[node name="GrisuDomo" parent="Trampas" instance=ExtResource("grisu")]',
                 [f"position = Vector2({f(x)}, {f(piso - h / 2)})", f"Size = Vector2({f(w)}, {f(h)})"]
                 + (["Mode = 1", "StartsFull = true", f"BlastRadius = {dec(c.get('radio', 260))}", "SparkOffset = Vector2(0, -2000)"] if c.get("lleno") else []))
        elif t in ("via", "suelta"):
            pts = [(s.wx(px), Y(py)) for px, py in c["puntos"]]
            x0, y0 = pts[0]
            rel = lambda P: ", ".join(f"{f(a - x0)}, {f(b - y0)}" for a, b in P)
            props = [f"position = Vector2({f(x0)}, {f(y0)})", f"RailPoints = PackedVector2Array({rel(pts)})"]
            if t == "via":
                if c.get("desvio"):
                    d = [(s.wx(px), Y(py)) for px, py in c["desvio"]]
                    props += [f"RailDesvio = PackedVector2Array({rel(d)})", f"DesvioDesde = {c['desde']}", f"DesvioHasta = {c['hasta']}"]
                props += c.get("extra", [])
                nodo(f'[node name="{c["nombre"]}" parent="Objetos" instance=ExtResource("via")]', props)
            else:
                props += ["Release = 2", f"RespawnDelay = {dec(c.get('respawn', 3))}"]
                nodo(f'[node name="{c["nombre"]}" parent="Trampas" instance=ExtResource("suelta")]', props)
        elif t == "acido":
            nodo(f'[node name="{c["nombre"]}" parent="Trampas" instance=ExtResource("acido")]',
                 [f"position = Vector2({f(c['cx'] * T)}, {f(Y(c['cy']) + 6)})", f"Width = {dec((c['hasta'] - c['cx'] + 1) * T)}",
                  f"Depth = {dec(c['hondo'] * T - 6)}"] + list(c.get("props", [])))  # p.ej. barro de las Raíces
        elif t == "escombro":
            w, h = c.get("ancho", 2) * T, c["alto"] * T
            nodo(f'[node name="{c["nombre"]}" parent="Trampas" instance=ExtResource("escombro")]',
                 [f"position = Vector2({f(c['cx'] * T + w / 2)}, {f(piso - h / 2)})", f"Size = Vector2({f(w)}, {f(h)})",
                  f'PersistenceId = "{c["id"]}"'])
        elif t == "emboscada":
            usados.add(c["enemigo"])
            nodo(f'[node name="{c["nombre"]}" parent="Trampas" instance=ExtResource("emboscada")]',
                 [f"position = Vector2({f(x)}, {f(piso)})", f'CartPath = NodePath("../../Objetos/{c["via"]}")',
                  f'EnemyScene = ExtResource("{c["enemigo"]}")', f"Kind = {1 if c.get('delante') else 0}",
                  f"Count = {c.get('cuantos', 1)}", f"Direction = {c.get('dir', 1)}"])
        elif t == "secreto":
            # muro que se rompe de un golpe; tapa = celdas (x0, y0, x1, y1) que se pintan como roca hasta romperlo.
            # cara = de qué lado está el jugador: -1 oeste (por defecto), 1 este. Los cuartos tienen que quedar
            # a 2 celdas de cualquier otro aire: la tapa crece un bloque para cubrir las tiras de borde del cuarto.
            usados.add("tx_pared")
            n_en["secreto"] = n_en.get("secreto", 0) + 1; k = n_en["secreto"]; cara = c.get("cara", -1)
            top = Y(c["cy"] - c["alto"] + 1); bot = Y(c["cy"] + 1)
            xw0, xw1 = c["cx"] * T, (c["cx"] + c["ancho"]) * T
            xf = xw0 if cara < 0 else xw1          # la cara que ve el jugador
            w, h = xw1 - xw0, bot - top
            nodo(f'[node name="MuroSecreto{k}" parent="." node_paths=PackedStringArray("OverlayArte") instance=ExtResource("secreto")]',
                 [f"position = Vector2({f(xw0 + w / 2)}, {f(top + h / 2)})", f"Width = {dec(w)}", f"Height = {dec(h)}",
                  f'CustomPersistenceId = "{c["id"]}"', f'OverlayArte = NodePath("../ArteSecreto{k}")'])
            nodo(f'[node name="ArteSecreto{k}" type="Node2D" parent="."]', ["z_index = 5"])
            for j, (a, b, cc, d) in enumerate(c["tapa"], 1):
                xa, xb = a * T - T, (cc + 1) * T + T
                if cara < 0: xa = max(xa, xf)
                else: xb = min(xb, xf)
                pts = [(xa, Y(b) - T), (xb, Y(b) - T), (xb, Y(d + 1) + T), (xa, Y(d + 1) + T)]
                arr = ", ".join(f"{f(px)}, {f(py)}" for px, py in pts)
                nodo(f'[node name="Roca{j}" type="Polygon2D" parent="ArteSecreto{k}"]',
                     [f"color = {getattr(MOD, 'COLOR_TAPA', 'Color(0.098, 0.11, 0.133, 1)')}", f"polygon = PackedVector2Array({arr})"])
            # cara de pared con la misma tira que los bordes (el aire a la izquierda del sentido de la línea)
            xl = xf + 14 if cara < 0 else xf - 14
            ys = (bot + 8, top - T - 8) if cara < 0 else (top - T - 8, bot + 8)
            nodo(f'[node name="Cara" type="Line2D" parent="ArteSecreto{k}"]',
                 ["texture_repeat = 2", f"points = PackedVector2Array({f(xl)}, {f(ys[0])}, {f(xl)}, {f(ys[1])})",
                  "width = 32.0", 'texture = ExtResource("tx_pared")', "texture_mode = 1", "joint_mode = 2"])
            # la pista: una grieta y piedritas al pie
            import random as _r
            rg = _r.Random(c["id"]); gx0 = xf - 10 * cara; yy = top + 6; g = [f"{f(gx0)}, {f(yy)}"]
            while yy < bot - 10:
                yy += rg.randint(8, 14); g.append(f"{f(gx0 + rg.randint(-4, 6) * -cara)}, {f(yy)}")
            nodo(f'[node name="Grieta" type="Line2D" parent="ArteSecreto{k}"]',
                 [f"points = PackedVector2Array({', '.join(g)})", "width = 2.0", "default_color = Color(0.02, 0.02, 0.03, 1)"])
            nodo(f'[node name="GrietaLuz" type="Line2D" parent="ArteSecreto{k}"]',
                 [f"position = Vector2({-cara}, 0)", f"points = PackedVector2Array({', '.join(g)})", "width = 1.0",
                  "default_color = Color(0.42, 0.36, 0.3, 0.8)"])
            for q in range(4):
                pw = rg.randint(3, 5); px = xf + cara * (6 + q * 8) + rg.randint(-2, 2)
                nodo(f'[node name="Piedra{q + 1}" type="Polygon2D" parent="ArteSecreto{k}"]',
                     [f"color = {getattr(MOD, 'COLOR_PIEDRA_SECRETO', 'Color(0.36, 0.3, 0.25, 1)')}",
                      f"polygon = PackedVector2Array({f(px)}, {f(bot)}, {f(px + pw)}, {f(bot)}, {f(px + pw - 1)}, {f(bot - pw + 1)}, {f(px + 1)}, {f(bot - pw)})"])
        elif t == "cangilones":
            # vertical: cx = columna del lado de carga, cy = fila parada abajo, arriba = fila parada arriba
            R = c.get("radio", 40); lado = c.get("lado", 1)
            yb, yt = s.wy_piso(c["cy"]), s.wy_piso(c["arriba"])
            nodo(f'[node name="{c["nombre"]}" parent="Trampas" instance=ExtResource("cangilones")]',
                 ["z_index = -3", f"position = Vector2({f(x - lado * R)}, {f(yb)})", f"Largo = {dec(yb - yt + 16)}",
                  f"Radio = {dec(R)}", f"LadoCarga = {lado}", f"Baldes = {c.get('baldes', 5)}",
                  f"Velocidad = {dec(c.get('vel', 50))}", f"StartOffset = {dec(c.get('desfase', 0))}"])
        elif t == "cangilonesH":
            # horizontal, carga por arriba: de la columna cx a la columna hasta, con el borde en la fila parada cy
            usados.discard("cangilonesH"); usados.add("cangilones")
            R = c.get("radio", 24); xa, xb = s.wx(c["cx"]), s.wx(c["hasta"])
            nodo(f'[node name="{c["nombre"]}" parent="Trampas" instance=ExtResource("cangilones")]',
                 ["z_index = -3", f"position = Vector2({f(xa)}, {f(piso + R)})", "Horizontal = true", f"Largo = {dec(xb - xa)}",
                  f"Radio = {dec(R)}", f"Sentido = {c.get('sentido', 1)}", f"Baldes = {c.get('baldes', 7)}",
                  f"Velocidad = {dec(c.get('vel', 55))}", "EscalaRueda = 0.5", f"StartOffset = {dec(c.get('desfase', 0))}"])
        elif t == "contrapeso":
            # x_px = medio de la viga; fila = fila parada de las plataformas en reposo; techo = fila de la viga
            yv = Y(c["techo"])
            nodo(f'[node name="{c["nombre"]}" parent="Trampas" instance=ExtResource("contrapeso")]',
                 [f"position = Vector2({f(c['x_px'])}, {f(yv)})", f"Separacion = {dec(c['sep'])}",
                  f"Cuerda = {dec(piso - yv)}", f"Rango = {dec(c.get('rango', 128))}", f"Equilibrio = {dec(c.get('equilibrio', 0))}",
                  f"VelocidadHundir = {dec(c.get('vel', 120))}"])
        elif t in ("pendulo", "sierra", "aplastante", "roca_rodante", "veneno"):
            # trampas reutilizables: posición en px (x_px, y_px) y propiedades tal cual (props)
            nodo(f'[node name="{c["nombre"]}" parent="Trampas" instance=ExtResource("{t}")]',
                 [f"position = Vector2({f(c['x_px'])}, {f(c['y_px'])})"] + list(c.get("props", [])))
        elif t == "jefe":
            nodo(f'[node name="{c["nombre"]}" parent="Enemigos" instance=ExtResource("jefe")]',
                 [f"position = Vector2({f(x)}, {f(piso - 40)})", f'CustomPersistenceId = "{c["id"]}"'])
        elif t == "calavera":
            nodo(f'[node name="{c["nombre"]}" parent="Enemigos" instance=ExtResource("calavera")]',
                 [f"position = Vector2({f(x)}, {f(piso - 250)})", f"AttackGroundY = {dec(piso)}",
                  f"MapMinX = {dec(c['min_cx'] * T)}", f"MapMaxX = {dec(c['max_cx'] * T)}", f'CustomPersistenceId = "{c["id"]}"'])
        elif t == "niebla_jefe":
            n_en["niebla"] = n_en.get("niebla", 0) + 1
            nodo(f'[node name="NieblaJefe{n_en["niebla"]}" parent="." instance=ExtResource("niebla_jefe")]',
                 [f"position = Vector2({f(c['x_px'])}, {f(piso)})", "Width = 32.0", f"Height = {dec(c['alto'] * T)}",
                  "Anchor = Vector2(0.5, 1)", f'BossPath = NodePath("../Enemigos/{c["jefe"]}")'])
        elif t == "alathea":
            usados.add("alathea_frames")
            nodo('[node name="PuntoAlathea" type="Node2D" parent="."]',
                 [f"position = Vector2({f(x)}, {f(piso)})", 'script = ExtResource("alathea")', f'BossId = "{c["id"]}"',
                  'Frames = ExtResource("alathea_frames")'])
        elif t == "llave":
            usados.add("llave_" + c["item"])
            RES["llave_" + c["item"]] = ("Resource", f"res://resources/items/{c['item']}.tres")
            nodo(f'[node name="{c["nombre"]}" parent="Objetos" instance=ExtResource("llave")]',
                 [f"position = Vector2({f(x)}, {f(piso - 30)})", f'Item = ExtResource("llave_{c["item"]}")'])
        elif t == "cubo":
            n_en["cubo"] = n_en.get("cubo", 0) + 1
            modos = {"multi": 0, "bi": 1, "lateral_agresivo": 2, "lateral": 3, "vertical_agresivo": 4, "vertical": 5}
            lado = c.get("tam", 60)
            cy = piso - lado / 2 - 6 if c.get("en_piso", True) else Y(c["cy"]) + T / 2
            nodo(f'[node name="Cubo{n_en["cubo"]}" parent="Trampas" instance=ExtResource("cubo")]',
                 [f"position = Vector2({f(x)}, {f(cy)})", f"Mode = {modos[c['modo']]}", f"Size = Vector2({lado}, {lado})"])
        elif t == "placa":
            nodo(f'[node name="{c["nombre"]}" parent="." instance=ExtResource("placa")]',
                 [f"position = Vector2({f(x)}, {f(piso)})", f'Targets = [NodePath("../{c["reja"]}")]', 'TargetMethod = "Open"',
                  "PressedByPlayer = false", "PressedBySombra = true", "Width = 48.0"])
        elif t == "muro":
            nodo(f'[node name="{c.get("nombre", "MuroCargado")}" parent="Trampas" instance=ExtResource("muro")]', [f"position = Vector2({f(x)}, {f(piso - 84)})"])
    # ladders
    for i, (cx, a, b) in enumerate(s.escaleras, 1):
        usados.add("escalera"); usados.update(getattr(MOD, "ESCALERA_USA", []))
        top, bot = Y(a), Y(b + 1)
        nodo(f'[node name="Escalera{i}" parent="Objetos" instance=ExtResource("escalera")]',
             [f"position = Vector2({f(s.wx(cx))}, {f((top + bot) / 2)})", f"Length = {float(bot - top):.1f}"]
             + list(getattr(MOD, "ESCALERA_PROPS", [])))  # p.ej. otra textura de escalera por zona
    # exits
    for e in s.salidas:
        x = s.wx(e["cx"]); piso = s.wy_piso(e["cy"])
        if e.get("mundo"):
            llegada = f"Vector2({f(e['mundo'][0])}, {f(e['mundo'][1])})"
        else:
            tx, ty = e["llegada"]
            destino = next(g for g in SALAS if g().nombre == e["destino"].rsplit("/", 1)[-1][:-5])()
            llegada = f"Vector2({f(destino.wx(tx))}, {f(destino.wy_piso(ty) - 40)})"
        props = [f'TargetScenePath = "{e["destino"]}"', f"TargetSpawnPosition = {llegada}"]
        if e["lado"] == "este":
            pos = (s.W * T - 15, piso); props += ["Width = 30.0", "Height = 200.0"]
        elif e["lado"] == "oeste":
            pos = (15, piso); props += ["Width = 30.0", "Height = 200.0"]
        elif e["lado"] == "arriba":
            pos = (x, Y(0) + 47); props += ["Width = 96.0", "Height = 40.0"]
        else:
            pos = (x, Y(s.H) - 20 + 47); props += ["Width = 96.0", "Height = 40.0"]
        if e.get("en_escalera"):
            props.append("SpawnOnLadder = true")
        nodo(f'[node name="{e["nombre"]}" parent="." instance=ExtResource("transicion")]',
             [f"position = Vector2({f(pos[0])}, {f(pos[1])})"] + props)
    j = next(c for c in s.cosas if c["tipo"] == "jugador")
    nodo('[node name="Player" parent="." instance=ExtResource("jugador")]',
         [f"position = Vector2({f(s.wx(j['cx']))}, {f(s.wy_piso(j['cy']) - 40)})"])

    # ── assemble ──
    L = ["[gd_scene format=3]", ""]
    for k in sorted(usados):
        typ, p = RES[k]
        L.append(f'[ext_resource type="{typ}" path="{p}" id="{k}"]')
    L.append("")
    for k, (w, h) in sorted(shapes.items()):
        L += [f'[sub_resource type="RectangleShape2D" id="{k}"]', f"size = Vector2({f(w)}, {f(h)})", ""]
    left, right, top, bottom = 0, s.W * T, Y(0), Y(s.H)
    L += [f'[node name="{s.nombre}" type="Node2D"]', 'script = ExtResource("bootstrap")',
          f'ScenePath = "{ruta(s.nombre)}"', f'ZoneName = "{ZONA}"', 'CameraProfile = ExtResource("camara")',
          f"CameraLimitLeft = {left}", f"CameraLimitRight = {right}", f"CameraLimitTop = {top}",
          f"CameraLimitBottom = {bottom}", ""]
    L += ['[node name="Fondo" type="ColorRect" parent="."]', "z_index = -50", f"offset_left = {left - 400}",
          f"offset_top = {top - 400}", f"offset_right = {right + 400}", f"offset_bottom = {bottom + 400}",
          f"color = {AIRE}", ""]
    L2 = [] if FONDO == "cueva" else ['[node name="FondoMina" type="Node2D" parent="."]', f"position = Vector2({round(s.W * T * 0.05)}, 0)", "modulate = Color(0.55, 0.55, 0.62, 1)", "z_index = -20",
          'script = ExtResource("parallax")', "ParallaxFactor = Vector2(0.9, 1)", "FollowCamera = true",
          f"FitViewHeightSource = {getattr(MOD, 'FONDO_ALTO', 384)}.0", "FitOverscan = 1.35", "",
          '[node name="Sprite" type="Sprite2D" parent="FondoMina"]', 'texture = ExtResource("tx_fondo")'] + getattr(MOD, 'FONDO_EXTRA', {}).get(s.nombre, []) + [""]
    L += L2
    # Oscuridad de cueva: casi negro, los faroles del _Arte la atraviesan.
    L += ['[node name="Oscuridad" type="CanvasModulate" parent="."]', f"color = {getattr(MOD, 'OSCURIDAD', 'Color(0.05, 0.05, 0.08, 1)')}", ""]
    L += ['[node name="Colisiones" type="StaticBody2D" parent="."]', "",
          '[node name="PlataformasOneWay" type="StaticBody2D" parent="."]', "collision_layer = 49", "",
          '[node name="Visible" type="Node2D" parent="."]', "z_index = -1", "",
          '[node name="Objetos" type="Node2D" parent="."]', "", '[node name="Trampas" type="Node2D" parent="."]', "",
          '[node name="Enemigos" type="Node2D" parent="."]', ""]
    L += nodos
    L += conexiones
    open(os.path.join(out, s.nombre + ".tscn"), "w", encoding="utf-8", newline="\n").write("\n".join(L) + "\n")
    return len(nodos)


for g in SALAS:
    s = g()
    print(s.nombre, exportar(s), "nodos")
