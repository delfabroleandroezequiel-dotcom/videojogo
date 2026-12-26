"""El muelle de Nix en dos mapas (2026-12-22), reemplazan a MarNix: Muelle01_Mercado y Muelle02_Darsena.
Todo en píxeles: y = 0 es la tabla del muelle, el agua está en y = 90. Las superficies pisables de cada dibujo están
medidas sobre la imagen. Volver a correrlo PISA los cambios hechos a mano en Godot.
uso: py tools/arte/kit_muelle.py && py tools/salas/muelle.py"""
import math, os
from PIL import Image
RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
CARPETA, KIT = "res://scenes/world/Mapas/MuelleNix/", "res://assets/sprites/deco/MuelleKit/"
MAPAS, R = "res://scenes/world/Mapas/", "res://scenes/world/"
AGUA, ALTO_ALTO = 90, -160                    # superficie del agua; altura del camino de arriba
n = lambda v: f"{v:g}"


class Mapa:
    def __init__(s, nombre, ancho, arriba, abajo=192):
        s.nombre, s.W, s.top, s.bot = nombre, ancho, arriba, abajo
        s.ext, s.sub, s.nodos, s.k = {}, {}, {}, {}
        s.res("boot", "Script", "res://scripts/save/LevelBootstrap.cs"); s.res("cam", "Resource", "res://resources/camera/OpenZoneCamera.tres")
        for c in ("Lejos", "Barcos", "Pilotes", "Edificios", "Piso", "Cosas"): s.nodos[c] = []
        s.logica, s.col, s.one = [], [], []

    def res(s, k, tipo, ruta): s.ext[k] = (tipo, ruta); return f'ExtResource("{k}")'
    def tex(s, a): return s.res("tx_" + a, "Texture2D", KIT + a + ".png")
    def nom(s, b): s.k[b] = s.k.get(b, 0) + 1; return b if s.k[b] == 1 else f"{b}{s.k[b]}"

    def forma(s, w, h):
        s.sub[f"r_{n(w)}x{n(h)}"] = f"size = Vector2({n(w)}, {n(h)})"; return f'SubResource("r_{n(w)}x{n(h)}")'

    def sprite(s, capa, a, x, y, esc=1.0, flip=False, extra="", base=None):
        """x = borde izquierdo de la imagen, y = donde apoya la fila `base` de la imagen (por defecto, su último renglón)."""
        im = Image.open(RAIZ + "/" + KIT[6:] + a + ".png"); base = im.getbbox()[3] if base is None else base
        s.nodos[capa].append(f'[node name="{s.nom(a)}" type="Sprite2D" parent="Arte/{capa}"]\ntexture_filter = 1\nposition = Vector2({n(x)}, {n(y - base * esc)})\n'
                             f'scale = Vector2({esc}, {esc})\ntexture = {s.tex(a)}\ncentered = false\n' + ("flip_h = true\n" if flip else "") + extra)

    def tira(s, capa, x0, x1, y, esc, color="", nombre="Tablas"):
        s.nodos[capa].append(f'[node name="{s.nom(nombre)}" type="Sprite2D" parent="Arte/{capa}"]\ntexture_filter = 1\ntexture_repeat = 2\nposition = Vector2({n(x0)}, {n(y)})\nscale = Vector2({esc}, {esc})\n'
                             f'texture = {s.tex("Piso")}\ncentered = false\nregion_enabled = true\nregion_rect = Rect2(0, 0, {n((x1 - x0) / esc)}, 26)\n{color}')

    def muelle(s, x0, x1):
        """Tramo firme: piso, pilotes que se hunden en el agua y un poste con amarre en cada punta."""
        s.col.append(f'[node name="{s.nom("Muelle")}" type="CollisionShape2D" parent="Colisiones"]\nposition = Vector2({n((x0 + x1) / 2)}, 16)\nshape = {s.forma(x1 - x0, 32)}\n')
        s.tira("Piso", x0 - 3, x1 + 3, -3, 1.3)
        c = max(1, round((x1 - x0) / 150)); paso = (x1 - x0) / c
        for i in range(c):
            s.sprite("Pilotes", "Pilotes", x0 + i * paso, 24 + 127 * paso / 128, round(paso / 128, 4), i % 2 == 1, "modulate = Color(0.72, 0.74, 0.8, 1)\n")

    def tablas(s, x0, x1, y, nombre="Pasarela"):
        s.one.append(f'[node name="{s.nom(nombre)}" type="CollisionShape2D" parent="PlataformasOneWay"]\nposition = Vector2({n((x0 + x1) / 2)}, {n(y + 6)})\nshape = {s.forma(x1 - x0, 12)}\none_way_collision = true\n')

    def pasarela(s, x0, x1, y, postes, hasta=26):
        """Tablas de arriba sobre postes flacos; se atraviesan desde abajo."""
        s.tablas(x0, x1, y)
        for x in postes:
            h = hasta(x) if callable(hasta) else hasta
            s.nodos["Edificios"].append(f'[node name="{s.nom("Poste")}" type="Sprite2D" parent="Arte/Edificios"]\ntexture_filter = 1\nposition = Vector2({x}, {n(y + 10)})\n'
                                        f'texture = {s.tex("Poste")}\ncentered = false\nscale = Vector2(0.9, {n((h - y - 10) / 127)})\nmodulate = Color(0.8, 0.8, 0.84, 1)\n')
        s.tira("Edificios", x0 - 3, x1 + 3, y - 3, 1.0, nombre="Pasarela")

    def bote(s, xc, a, flip=False, esc=1.2):
        """La borda queda siempre en y = 60: se sube de un salto, también nadando."""
        s.sprite("Cosas", a, xc - 64 * esc, 60, esc, flip, base=19); s.tablas(xc - 52 * esc, xc + 52 * esc, 60, "Bote")

    def nodo(s, nombre, k, tipo_ruta, props, padre="."):
        s.logica.append(f'[node name="{nombre}" parent="{padre}" instance={s.res(k, "PackedScene", tipo_ruta)}]\n' + "\n".join(props) + "\n")

    def salida(s, nombre, x, y, destino, llegada, extra=()):
        s.nodo(nombre, "salida", R + "LevelTransition.tscn", [f"position = Vector2({n(x)}, {n(y)})", f'TargetScenePath = "{destino}"',
               f"TargetSpawnPosition = Vector2({n(llegada[0])}, {n(llegada[1])})", *extra])

    def luz(s, x, y, energia=0.6, escala=1.0):
        s.nodo(s.nom("Luz"), "luz", R + "iluminacion/FlickerLight.tscn", [f"position = Vector2({n(x)}, {n(y)})", f"scale = Vector2({escala}, {escala})", f"modulate = Color(1, 1, 1, {energia})"], "Luces")

    def farol(s, x, flip=False):
        s.sprite("Edificios", "Farol", x, 2, 1.0, flip); s.luz(x + (15 if flip else 49), -76)

    def soga(s, x0, y0, x1, y1, comba=10, ancho=2):
        p = [(x0 + (x1 - x0) * i / 16, y0 + (y1 - y0) * i / 16 + comba * 4 * (i / 16) * (1 - i / 16)) for i in range(17)]
        s.nodos["Edificios"].append(f'[node name="{s.nom("Cable")}" type="Line2D" parent="Arte/Edificios"]\npoints = PackedVector2Array({", ".join(f"{a:.1f}, {b:.1f}" for a, b in p)})\nwidth = {ancho}.0\ndefault_color = Color(0.3, 0.23, 0.16, 1)\n')

    def carga(s, x, y, dx, dy, vel):
        """Tarima colgada de un cable: MovingPlatform de 96 px con el dibujo de la grúa. (x, y) = centro de lo pisable."""
        s.nodo("CargaColgante", "movil", R + "Rehusables/MovingPlatform.tscn", [f"position = Vector2({n(x)}, {n(y + 8)})", f"PointBOffset = Vector2({n(dx)}, {n(dy)})", f"Speed = {vel}.0", "WaitTimeAtPoints = 1.2"], "Objetos")
        s.logica.append('[node name="DecoPieza15" parent="Objetos/CargaColgante/CollisionShape2D" index="0"]\nvisible = false\n')
        s.logica.append(f'[node name="Dibujo" type="Sprite2D" parent="Objetos/CargaColgante"]\ntexture_filter = 1\nposition = Vector2(-54, {n(-8 - 70 * .85)})\nscale = Vector2(0.85, 0.85)\ntexture = {s.tex("Carga_2")}\ncentered = false\n')

    def gaviota(s, x, y, vuela=False):
        s.nodo(s.nom("GaviotaVoladora" if vuela else "Gaviota"), "gav_v" if vuela else "gav", R + ("GaviotaVoladora" if vuela else "Gaviota") + ".tscn", [f"position = Vector2({n(x)}, {n(y)})", "scale = Vector2(0.15, 0.15)"], "Vida")

    def guardar(s, jugador):
        W, H = s.W, s.bot - s.top
        s.res("env", "Environment", "res://resources/rendering/NixPostProcess.tres"); s.res("par", "Script", "res://scripts/world/ParallaxFollow.cs")
        s.res("mar", "Texture2D", "res://assets/backgrounds/MarNix.png"); s.res("olas", "AudioStream", "res://assets/audio/Sonidos/Ambience/Beach/Beach.wav")
        s.res("bucle", "Script", "res://scripts/shared/LoopingAudioPlayer.cs")
        s.res("agua", "PackedScene", R + "Rehusables/ProceduralWater.tscn"); s.res("poza", "PackedScene", R + "Rehusables/PozaAcido.tscn"); s.res("prota", "PackedScene", "res://scenes/player/Player.tscn")
        L = [f'[node name="{s.nombre}" type="Node2D"]\nscript = ExtResource("boot")\nScenePath = "{CARPETA}{s.nombre}.tscn"\nZoneName = "MUELLE DE NIX"\nCameraProfile = ExtResource("cam")\n'
             f'CameraLimitLeft = 0\nCameraLimitRight = {W}\nCameraLimitTop = {s.top}\nCameraLimitBottom = {s.bot}\n',
             '[node name="PostProcessEnvironment" type="WorldEnvironment" parent="."]\nenvironment = ExtResource("env")\n',
             '[node name="CanvasModulate" type="CanvasModulate" parent="."]\ncolor = Color(0.85, 0.9, 1, 1)\n',
             '[node name="Ambience" type="AudioStreamPlayer" parent="."]\nstream = ExtResource("olas")\nvolume_db = -10.0\nautoplay = true\nscript = ExtResource("bucle")\n',
             # fondo: el mar que ya había; en x acompaña a la cámara, en y queda fijo (horizonte apenas sobre el muelle)
             '[node name="Fondo" type="Node2D" parent="."]\nz_index = -40\nscript = ExtResource("par")\nParallaxFactor = Vector2(0.7, 0)\nFollowCamera = true\n',
             '[node name="Mar" type="Sprite2D" parent="Fondo"]\ntexture_repeat = 3\nposition = Vector2(0, -192)\nscale = Vector2(1.15, 1.15)\ntexture = ExtResource("mar")\nregion_enabled = true\nregion_rect = Rect2(-1672, 0, 6688, 941)\n',
             '[node name="Arte" type="Node2D" parent="."]\n']
        for z, c in ((-9, "Lejos"), (-8, "Barcos"), (-7, "Pilotes"), (-6, "Edificios"), (-4, "Piso"), (-3, "Cosas")):
            L += [f'[node name="{c}" type="Node2D" parent="Arte"]\nz_index = {z}\n'] + s.nodos[c]
        L += ['[node name="Luces" type="Node2D" parent="."]\n', '[node name="Vida" type="Node2D" parent="."]\nz_index = -2\n',
              '[node name="Colisiones" type="StaticBody2D" parent="."]\n'] + s.col
        for lado, x in (("Oeste", -16), ("Este", W + 16)):
            L.append(f'[node name="Tope{lado}" type="CollisionShape2D" parent="Colisiones"]\nposition = Vector2({x}, {n((s.top + s.bot) / 2)})\nshape = {s.forma(32, H + 600)}\n')
        L += ['[node name="PlataformasOneWay" type="StaticBody2D" parent="."]\ncollision_layer = 49\n'] + s.one
        L += ['[node name="Objetos" type="Node2D" parent="."]\n'] + s.logica
        L += [f'[node name="AguaFrente" parent="." instance=ExtResource("agua")]\nz_index = 5\nposition = Vector2(0, {AGUA})\nWidth = {W}\nHeight = {s.bot - AGUA + 20}\nWaveFrequency = 30.0\nWaveSpeed = 0.5\nHasWavyTop = true\nCrestThickness = 1.0\nCrestColor = Color(0.45, 0.78, 0.95, 0.8)\nWaveEdgeAmplitude = 2.0\nWaveEdgeFrequency = 60.0\n'
              'Pixelated = true\nPixelBlockSize = 2.0\nOpacity = 0.72\nHarmless = true\nInstantKill = false\nShallowColor = Color(0.12, 0.42, 0.66, 1)\nDeepColor = Color(0.03, 0.16, 0.36, 1)\n',
              f'[node name="AguaQueDevuelve" parent="." instance=ExtResource("poza")]\nposition = Vector2(0, {AGUA - 2})\nWidth = {W}.0\nDepth = 400.0\nDamage = 0\nIsWater = true\n',
              f'[node name="Player" parent="." instance=ExtResource("prota")]\nposition = Vector2({n(jugador[0])}, {n(jugador[1])})\n']
        t = ["[gd_scene format=3]\n"] + [f'[ext_resource type="{a}" path="{b}" id="{k}"]' for k, (a, b) in s.ext.items()] + [""]
        t += [f'[sub_resource type="RectangleShape2D" id="{k}"]\n{v}\n' for k, v in s.sub.items()] + L
        if "movil" in s.ext: t.append('[editable path="Objetos/CargaColgante"]\n')
        p = os.path.join(RAIZ, CARPETA[6:], s.nombre + ".tscn"); os.makedirs(os.path.dirname(p), exist_ok=True)
        open(p, "w", encoding="utf-8", newline="\n").write("\n".join(t)); print("armado", s.nombre)


W1, W2 = 2304, 2624
M1, M2 = CARPETA + "Muelle01_Mercado.tscn", CARPETA + "Muelle02_Darsena.tscn"
BAJA = ["Width = 30.0", "Height = 90.0"]


# ── 01 Mercado: el pueblo sigue sobre el agua. Abajo se cruza de bote en bote; la escalera (o la salida alta de Nix)
# lleva al camino de los techos: carga colgante, balcón de la casa, techo del galpón y pasarela hacia la dársena.
def mercado():
    s = Mapa("Muelle01_Mercado", W1, -448)
    s.muelle(0, 448); s.muelle(704, 1408); s.muelle(1600, W1)
    s.bote(576, "Bote_1"); s.bote(1504, "Bote_3", True)
    # oeste: secaderos bajo la pasarela
    s.pasarela(0, 768, ALTO_ALTO, (60, 250, 424, 720), lambda x: 26 if x < 448 or x > 704 else 150)
    s.sprite("Cosas", "Secadero", 110, 2, 1.0); s.sprite("Cosas", "Secadero_3", 285, 2, 1.0)
    s.sprite("Cosas", "Canasto", 228, 2, 0.7); s.sprite("Cosas", "Pescado", 24, 2, 0.8); s.sprite("Cosas", "Bolardo", 396, 2, 0.7)
    # plaza: galpón de botes y casa del pescador; techo y balcón son camino
    s.sprite("Edificios", "Galpon", 735, 3, 1.1); s.tablas(759, 1041, ALTO_ALTO + 2, "TechoGalpon"); s.luz(919, -84)
    s.sprite("Edificios", "Casa", 1045, 3, 1.5); s.tablas(1066, 1406, -108, "Balcon"); s.luz(1231, -52)
    s.sprite("Cosas", "Red", 1075, 2, 0.7)
    # cable de carga entre la casa y la pasarela del este
    s.soga(1362, -218, 1880, -222, 6); s.carga(1480, ALTO_ALTO, 230, 0, 70)
    # este: escalera, pasarela y puestos de pescado
    s.sprite("Edificios", "Escalera", 1650, 0, 1.76, base=125)
    s.nodo("RampaEscalera", "rampa", R + "Rehusables/MiniRampa.tscn", ["position = Vector2(1652, 0)", f"Length = {math.hypot(204, 160):.1f}", f"AngleDegrees = {-math.degrees(math.atan2(160, 204)):.2f}", "Thickness = 14.0", "OneWay = true", "ShowFill = false"], "Objetos")
    s.pasarela(1856, W1, ALTO_ALTO, (1870, 2090, 2270))
    s.nodos["Edificios"].append(f'[node name="PosteCable" type="Sprite2D" parent="Arte/Edificios"]\ntexture_filter = 1\nposition = Vector2(1870, -236)\nscale = Vector2(0.9, 0.62)\ntexture = {s.tex("Poste")}\ncentered = false\n')
    s.farol(1606)
    v = s.res("vend", "SpriteFrames", "res://resources/sprites/VendorSSWSpriteFrames.tres")
    s.nodo("NpcVendedora", "npc", R + "Npc.tscn", ["position = Vector2(2075, -50)", 'NpcName = "NPC_VENDEDORA_NAME"', 'DialogueLines = PackedStringArray("NPC_VENDEDORA_L1")', f"CustomSpriteFrames = {v}", "CustomSpriteScale = Vector2(1.39, 1.39)", "CollisionSize = Vector2(24, 64)"])
    s.sprite("Cosas", "Puesto_3", 2100, 3, 1.15); s.sprite("Cosas", "Puesto_1", 1905, 3, 1.15)
    s.sprite("Cosas", "Barril", 2252, 2, 0.8); s.sprite("Cosas", "Cajones", 1930, ALTO_ALTO + 2, 0.8);
    for g in ((1960, -217), (422, -44), (1000, -166)): s.gaviota(*g)
    for g in ((700, -300, True), (1500, -330, True)): s.gaviota(*g)
    s.salida("ANixAbajo", W1 - 15, -2, MAPAS + "Nix.tscn", (-1550, 440), BAJA + ["RememberOriginForReturn = true"])
    s.salida("ANixArriba", W1 - 15, ALTO_ALTO - 2, MAPAS + "Nix.tscn", (-1550, 266), BAJA + ["RememberOriginForReturn = true"])
    s.salida("ADarsenaAbajo", 15, -2, M2, (W2 - 80, -40), BAJA); s.salida("ADarsenaArriba", 15, ALTO_ALTO - 2, M2, (W2 - 80, ALTO_ALTO - 40), BAJA)
    s.guardar((W1 - 100, -40))


# ── 02 Dársena: el barco de Coka es una escalera al cielo. Jarcias -> verga -> carga colgante que cruza el puerto ->
# galería del faro (cofre). Abajo, el barco hundido hace de puente al islote.
def darsena():
    s = Mapa("Muelle02_Darsena", W2, -704)
    s.muelle(1024, 2048); s.muelle(2176, W2)
    s.bote(2112, "Bote_3", esc=0.9)           # paso, y salida del agua para el que nada
    # islote del faro
    s.col.append(f'[node name="Islote" type="CollisionShape2D" parent="Colisiones"]\nposition = Vector2(288, 100)\nshape = {s.forma(576, 200)}\n')
    s.sprite("Piso", "Islote", -18, 186, 1.5, base=168)
    s.sprite("Edificios", "Faro", 132, 3, 1.5); s.tablas(214, 386, -382, "GaleriaFaro"); s.luz(300, -455, 1.0, 2.2); s.sprite("Cosas", "Ancla", 420, 3, 0.7); s.sprite("Cosas", "Balde", 160, 2, 0.8)
    s.nodo("Chest", "cofre", R + "Rehusables/Chest.tscn", ["position = Vector2(262, -384)", "Rarity = 3"])
    # barco hundido
    s.sprite("Barcos", "Naufragio", 600, 100, 1.3); s.tablas(678, 821, 17, "NaufragioProa"); s.tablas(896, 1019, -35, "NaufragioPopa")
    # barco de Coka: castillo, alcázar, verga y cofa
    s.sprite("Barcos", "Barco", 1225, 100, 1.5); s.tablas(1887, 1980, -161, "Castillo"); s.tablas(1822, 1887, -114, "Alcazar"); s.tablas(1533, 1831, -296, "Verga"); s.tablas(1643, 1695, -351, "Cofa")
    s.nodo("Jarcias", "escalera", R + "Ladder.tscn", ["position = Vector2(1712, -153)", "Length = 286.0", "Width = 60.0", "LadderTexture = null"], "Objetos")
    s.salida("SubirAlBarco", 1560, 0, MAPAS + "CubiertaBarco.tscn", (-600, 140), ["RequireInteract = true"])
    # grúa y cable hasta el faro
    s.sprite("Edificios", "Grua", 1056, 3, 1.6); s.soga(1440, -352, 352, -449, 4); s.carga(1432, -292, -952, -88, 130)
    s.sprite("Cosas", "Cajones", 1330, 2, 0.9); s.sprite("Cosas", "Barril", 1404, 2, 0.8); s.sprite("Cosas", "Bolsas", 1780, 2, 0.8); s.sprite("Cosas", "Barriles", 1850, 2, 0.8)
    for x in (1480, 1985): s.sprite("Cosas", "Bolardo", x, 2, 0.7)
    s.farol(1620); s.farol(1935, True)
    # este: pasarela alta, un poste de paso y el muelle de llegada
    s.pasarela(2304, W2, ALTO_ALTO, (2316, 2590)); s.pasarela(2080, 2176, ALTO_ALTO, (2117,), 150)
    s.sprite("Cosas", "Secadero_3", 2390, 2, 1.0); s.sprite("Cosas", "Pescado", 2325, 2, 0.8); s.sprite("Cosas", "Red", 2200, 2, 0.8); s.sprite("Cosas", "Cajon", 2510, 2, 0.8)
    for g in ((2425, -166), (1363, -66), (100, -6)): s.gaviota(*g)
    for g in ((900, -420, True), (2000, -480, True), (500, -250, True)): s.gaviota(*g)
    s.salida("AMercadoAbajo", W2 - 15, -2, M1, (80, -40), BAJA); s.salida("AMercadoArriba", W2 - 15, ALTO_ALTO - 2, M1, (80, ALTO_ALTO - 40), BAJA)
    s.guardar((W2 - 100, -40))


mercado(); darsena()
