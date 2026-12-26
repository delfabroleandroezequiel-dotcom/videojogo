"""InteriorCueva1 reimaginada de cero como cueva verde (2026-12-16), con la técnica de la Mina Nueva:
grilla -> exportar.py -> vestir_sala.py (KIT=cueva: bordes de musgo) -> capas_cueva.py.
Es una sala aparte (InteriorCueva1Esmeralda); la InteriorCueva1 original no se toca.
usar: SALAS_MOD=salas_esmeralda python exportar.py <dir> / verificar.py <dir>"""
from sala import Sala

CARPETA = "res://scenes/world/Mapas/Cueva1/"
ZONA = "CUEVA ESMERALDA"
FONDO_RUTA = "res://assets/sprites/deco/CavernaEsmeraldaSuave.png"
FONDO_ALTO = 916  # alto del PNG: el fondo se ajusta a la vista con esto
# estalactitas en la paleta verde (las de serie son gris azulado)
# Arte pintado (PixelLab, CuevaKit/EstalactitaVerde1-2); colores sacados del dibujo para que las
# esquirlas combinen; Length/Width = tamaño del dibujo (mueven el golpe y las esquirlas).
RES_EXTRA = {f"tx_estalactita{i}": ("Texture2D", f"res://assets/sprites/deco/CuevaKit/EstalactitaVerde{i}.png") for i in (1, 2)}
RES_EXTRA["tx_escalera_raices"] = ("Texture2D", "res://assets/sprites/deco/CuevaKit/EscaleraRaices.png")
RES_EXTRA["tx_reja_zona"] = ("Texture2D", "res://assets/sprites/deco/CuevaKit/RejaCueva.png")  # gates
RES_EXTRA["muro"] = ("PackedScene", "res://scenes/world/Rehusables/MuroCargadoCueva.tscn")  # charged wall with cave art
RES_EXTRA["pendulo"] = ("PackedScene", "res://scenes/world/Rehusables/PendulumTrapBosque.tscn")  # bola de musgo con liana (la del árbol), no la de hierro de la mina
# escaleras de raíces y lianas (PixelLab, 32x97 que se repite sin costura) en vez de la de madera de la mina
ESCALERA_PROPS = ['LadderTexture = ExtResource("tx_escalera_raices")', "TileSourceRect = Rect2(0, 0, 32, 97)", "VisualWidth = 44.0"]
ESCALERA_USA = ["tx_escalera_raices"]
def VERDE(i, largo):
    return [f'RockTexture = ExtResource("tx_estalactita{i}")', f"Length = {largo}.0", "Width = 40.0",
            "RockColor = Color(0.12, 0.19, 0.14, 1)", "ShadowColor = Color(0.03, 0.07, 0.05, 1)", "HighlightColor = Color(0.42, 0.53, 0.44, 1)"]

# tapón de los muros secretos: el relleno de la cueva (7,23,20) ya multiplicado por el modulate del Arte
COLOR_TAPA = "Color(0.025, 0.072, 0.069, 1)"
COLOR_PIEDRA_SECRETO = "Color(0.2, 0.27, 0.22, 1)"

R = "res://scenes/world/"
EXTRA = {
    "bandido1": ("PackedScene", R + "Enemys/Bandido1.tscn", "Bandido1_", 43, "Enemigos"),
    "bandido2": ("PackedScene", R + "Enemys/Bandido2.tscn", "Bandido2_", 41, "Enemigos"),
    "perrito": ("PackedScene", R + "Enemys/Perrito1.tscn", "Perrito", 35, "Enemigos"),
    "murcielago_viejo": ("PackedScene", R + "Enemigos/BatEnemy.tscn", "Murcielago", 0, "Enemigos"),
    "fogata": ("PackedScene", R + "Rehusables/CookingArea.tscn", "Fogata", 34, "Objetos"),
    "canto": ("PackedScene", R + "Rehusables/CantoBandidosFogata.tscn", "CantoBandidos", 30, "Objetos"),
    "estalactita": ("PackedScene", R + "Rehusables/Estalactita.tscn", "Estalactita", 0, "Trampas"),
    "hongo": ("PackedScene", R + "MushroomEnemy.tscn", "Hongo", 40, "Enemigos"),
    "pozo_lavas": ("PackedScene", R + "Rehusables/PozoHaciaLavas.tscn", "PozoHaciaLavas", 0, "Objetos"),
    "pinchos_cueva": ("PackedScene", R + "Rehusables/PinchosCueva.tscn", "Pinchos", 10, "Trampas"),
    "encerrona": ("PackedScene", R + "Rehusables/EncerronaEspiral.tscn", "Encerrona", 0, "."),
    "rayo": ("PackedScene", R + "Rehusables/RayoTrampa.tscn", "Rayo", 0, "Trampas"),
    "flechas": ("PackedScene", R + "Rehusables/ArrowTrap.tscn", "Flechas", 20, "Trampas"),
    "bandido3": ("PackedScene", R + "Enemys/Bandido3.tscn", "Bandido3_", 43, "Enemigos"),
    "agua": ("PackedScene", R + "Rehusables/AguaCueva.tscn", "Lago", 0, "Objetos"),
    "gota": ("PackedScene", R + "Rehusables/Gota.tscn", "Gota", 0, "Objetos"),
    # luz suelta para tramos sin piso con deco (puentes, agua): la sala está a oscuras (CanvasModulate)
    "luz": ("PackedScene", R + "Rehusables/LuzCueva.tscn", "Luz", 80, "Objetos"),
    "aranajefa": ("PackedScene", R + "SpiderBoss.tscn", "AranaMerodeadora", 46, "Enemigos"),
    "cuerdas": ("PackedScene", R + "Rehusables/RopeAccordion.tscn", "Cuerdas", 0, "Objetos"),
    "compuerta": ("PackedScene", R + "Rehusables/CompuertaCandadosCueva.tscn", "GranSello", -8, "."),
    "corpulento": ("PackedScene", R + "Enemigos/BandidoCorpulento.tscn", "BandidoCorpulento", 43, "Enemigos"),
    # soga suelta que se balancea sola (Rope.cs); se cuelga del techo con techo=<fila de aire más alta>
    "cuerda": ("PackedScene", R + "Rehusables/Rope.tscn", "Cuerda", 0, "Objetos"),
    # liana verde trepable (Vine.cs): pide los guantes del minero; se cuelga con techo=<fila de aire más alta>
    "liana": ("PackedScene", R + "Rehusables/Vine.tscn", "Liana", 0, "Objetos"),
    # cocodrilo acechador (Cocodrilo.cs): origen = fondo del agua; solo se le ven los ojos hasta que muerde
    "cocodrilo": ("PackedScene", R + "Enemigos/Cocodrilo.tscn", "Cocodrilo", 0, "Enemigos"),
    # raíz que sube sola al pisarla (MovingPlatform, StartOnStep); en reposo queda al ras del piso de la celda
    "raiz": ("PackedScene", R + "Rehusables/RaizElevadora.tscn", "RaizElevadora", -6, "Objetos"),
}

# Luz suelta más tenue que el prefab: la cueva se veía demasiado iluminada (2026-12-23).
LUZ = ["energy = 0.45", "texture_scale = 4.25"]


def liana(s, cx, fila_arriba, fila_abajo, une=(), **kw):
    """Liana trepable (con guantes) que cuelga desde el techo de la fila `fila_arriba` hasta los pies en `fila_abajo`."""
    largo = (fila_abajo + 1 - fila_arriba) * 32
    s.cosa("liana", cx, 0, techo=fila_arriba, props=[f"Length = {largo}.0", "Sway = true", "VineScale = 0.6"], une=list(une), **kw)


def RAYO(largo, demora):
    """Rayo que cae del techo (LightningBeamTrap), en verde pálido para la cueva; no lastima enemigos."""
    return [f"Length = {largo}.0", f"StartDelay = {demora}", "HurtsEnemies = false", "RehitDelay = 1.6",
            "BeamColor = Color(0.55, 1, 0.7, 1)"]


def ruta(n):
    return CARPETA + n + ".tscn"


# ───────────────────────────── InteriorCueva1Esmeralda ─────────────────────────────
# Boca baja desde el bosque (oeste) -> repisa y escalón -> la gruta: un hoyo de musgo bajo el techo
# bajo (con estalactita), la rampa al campamento de los bandidos sobre una meseta (fogata, perro),
# y al este dos rampas que suben al túnel de InteriorCueva2. Por arriba: tablón sobre el campamento
# y una cornisa con murciélagos y un cofre, mirando al pozo del este. Al borde de la cornisa cuelga una
# liana (con guantes, a la vuelta de la mina) hasta una repisa pegada al techo con otro cofre: 9 filas
# sobre la cornisa, ni el doble salto llega.
def gruta():
    s = Sala("InteriorCueva1Esmeralda", 56, 30, 0)
    s.piso(0, 7, 22, 18)                                     # boca desde el bosque
    s.aire(8, 6, 51, 25)                                     # la gruta, piso 26
    s.roca(8, 22, 11, 25)                                    # repisa de la boca
    s.roca(12, 24, 13, 25)                                   # escalón
    s.roca(8, 6, 20, 11)                                     # techo bajo del oeste
    s.roca(37, 6, 51, 9); s.roca(46, 10, 51, 12)             # techo del este, escalonado
    s.aire(16, 26, 21, 26)                                   # hoyo de musgo, piso 27
    s.rampa(22, 26, 3, True)                                 # subida al campamento
    s.roca(28, 23, 36, 25); s.roca(37, 25, 38, 25)         # meseta del campamento, piso 23, y su escalón al este
    s.rampa(40, 26, 2, True); s.roca(44, 24, 45, 25)         # primera rampa al este
    s.roca(46, 24, 51, 25); s.rampa(46, 24, 3, True)         # segunda rampa, llega al piso 21
    s.piso(52, 55, 21, 17)                                   # túnel a InteriorCueva2
    s.tablon(33, 36, 21)                                     # tablón al lado de la fogata
    s.roca(37, 19, 44, 19)                                   # cornisa alta, piso 19
    s.roca(30, 10, 34, 11)                                   # repisa del techo, piso 10 (solo por la liana)
    liana(s, 36, 6, 18, une=[((37, 18), (33, 9))], nombre="LianaCornisa")
    s.cosa("jugador", 3, 21)
    s.cosa("estalactita", 19, 0, techo=12, props=VERDE(1, 111), usa=["tx_estalactita1"])
    s.cosa("estalactita", 25, 0, techo=6, dx=-8, props=VERDE(2, 117), usa=["tx_estalactita2"])
    s.cosa("fogata", 31, 22)
    # los bandidos cantan a coro junto al fuego hasta que te ven (CantoBandidos.cs)
    s.cosa("canto", 31, 22, nombre="CantoBandidos", props=['Cantores = Array[NodePath]([NodePath("../../Enemigos/Bandido1_1"), NodePath("../../Enemigos/Bandido2_1")])', 'Oyentes = Array[NodePath]([NodePath("../../Enemigos/Perrito1")])'])
    s.cosa("bandido1", 30, 22)
    s.cosa("bandido2", 35, 22)
    s.cosa("perrito", 29, 22)
    s.cosa("murcielago", 41, 18, dormido=True, techo=10)
    s.cosa("murcielago", 14, 23, dormido=True, techo=12)
    s.cosa("cofre", 43, 18, oro=120, nombre="CofreCornisa", dy=2, props=["SkinIndex = 2"])  # origen = base; skin de la Mina Nueva
    s.cosa("cofre", 31, 9, oro=250, nombre="CofreLiana", dy=2, props=["SkinIndex = 2"])
    s.salida("HaciaBosque", "oeste", 0, 21, "res://scenes/world/Mapas/BosqueLobos1.tscn", mundo=(1464, 263))
    s.salida("HaciaCueva2", "este", 55, 20, ruta("InteriorCueva2Esmeralda"), (2, 10))
    return s


# ───────────────────────────── InteriorCueva2Esmeralda ─────────────────────────────
# Reemplaza a InteriorCueva2 (la vieja no se toca). Mismo papel: pasillo alto desde la gruta y bajada
# por un pozo hasta caer a InteriorCueva3. Galería de arriba con un hoyo y un péndulo que barre el
# paso, murciélagos dormidos y el perro; el pozo se baja saltando entre repisas (y se vuelve a subir
# por la escalera de raíces del borde). A media bajada, la pared oeste está rajada: cuarto con cofre.
# Abajo, una cámara con el hongo bajo una estalactita y la boca que cae a InteriorCueva3.
def pozo():
    s = Sala("InteriorCueva2Esmeralda", 50, 40, 0)
    s.piso(0, 6, 11, 7)                                      # boca desde la gruta
    s.aire(7, 4, 36, 10)                                     # galería alta, piso 11
    s.aire(18, 11, 22, 12)                                   # hoyo bajo el péndulo, piso 13
    s.roca(13, 9, 14, 10)                                    # roca suelta para saltar
    s.aire(31, 12, 42, 35); s.aire(37, 4, 42, 11)            # el pozo (se abre en 37-42 bajo la galería)
    s.aire(20, 30, 48, 35)                                   # cámara del fondo, piso 36
    s.roca(31, 15, 34, 15)                                   # repisas del pozo, en zigzag
    s.roca(38, 19, 41, 19)
    s.roca(31, 22, 35, 22)
    s.tablon(38, 41, 26)
    s.roca(31, 28, 34, 28)
    s.escalera(37, 11, 35)                                   # escalera para volver a subir
    s.aire(44, 36, 46, 39)                                   # boca que cae a InteriorCueva3
    # secreto: la pared oeste del pozo, a la altura de la repisa de la fila 22, está rajada
    s.aire(29, 19, 30, 21); s.aire(24, 19, 28, 21)
    s.cosa("secreto", 29, 21, alto=3, ancho=2, cara=1, id="cueva2esm_secreto", tapa=[(29, 19, 30, 21), (24, 19, 28, 21)])
    s.cosa("cofre", 25, 21, oro=150, nombre="CofreGrieta", dy=2, props=["SkinIndex = 2"])
    s.cosa("jugador", 3, 10)
    # charco bajo el péndulo (32 px, no se nada ni lastima) con un cocodrilo que asoma y muerde
    s.cosa("agua", 18, 0, techo=12, dx=-16, nombre="CharcoHoyo", props=["Width = 160.0", "Height = 32.0", "IsSwimmable = false", "Harmless = true", "WaveEdgeAmplitude = 1.5", "WaveEdgeFrequency = 2.0", "CrestColor = Color(0.6, 0.85, 0.75, 0.55)"])
    s.cosa("cocodrilo", 20, 12, nombre="CocodriloHoyo")
    s.cosa("pendulo", 20, 10, nombre="PenduloHoyo", x_px=656, y_px=128,
           props=["ChainLength = 150.0", "BallDiameter = 48.0", "MaxAngleDegrees = 50.0", "StartPhase = 0.0"])
    s.cosa("murcielago", 11, 10, dormido=True, techo=4)
    s.cosa("murcielago", 28, 10, dormido=True, techo=4)
    s.cosa("perrito", 26, 10)
    s.cosa("murcielago", 35, 20)
    s.cosa("flechas", 42, 24, nombre="BallestaPozo", props=["Direction = Vector2(-1, 0)", "FireInterval = 2.2", "MaxDistance = 380.0"])
    # dos más que puso el usuario en Godot (2026-12-20), a las mismas posiciones exactas
    s.cosa("flechas", 42, 20, nombre="BallestaPozo2", dx=-1, ajuste_y=13, props=["Direction = Vector2(-1, 0)", "FireInterval = 2.2", "MaxDistance = 380.0"])
    s.cosa("flechas", 31, 16, nombre="BallestaPozo3", dx=4, ajuste_y=21, props=["FireInterval = 2.2", "MaxDistance = 380.0"])
    s.cosa("hongo", 25, 35)
    s.cosa("estalactita", 27, 0, techo=30, props=VERDE(1, 111), usa=["tx_estalactita1"])
    s.salida("HaciaGruta", "oeste", 0, 10, ruta("InteriorCueva1Esmeralda"), (53, 20))
    s.salida("HaciaCueva3", "abajo", 45, 39, ruta("InteriorCueva3Esmeralda"), (6, 9))
    return s


# ───────────────────────────── InteriorCueva3Esmeralda ─────────────────────────────
# Reemplaza a InteriorCueva3 (la vieja no se toca). Se cae desde el pozo de la 2 y se baja en tres
# pisos que van y vuelven (este, oeste, este), cada bajada con su escalera para poder volver:
#  1) pasillo alto con tres rayos del techo que caen en cadena: hay que leer el ritmo y pasar;
#  2) por debajo, de vuelta al oeste: el hongo, dos rayos más y un bandido junto a su fogata;
#  3) el piso del fondo hacia InteriorCueva4: sierras, rata, montículo con estalactita, bandido y ballesta.
# Opcional: túnel con muro de ataque cargado y cofre, frente a la bajada del piso 1.
def rayos():
    s = Sala("InteriorCueva3Esmeralda", 60, 30, 0)
    s.aire(4, 0, 8, 3)                                       # chimenea por donde se cae desde la 2
    s.aire(3, 4, 40, 9)                                      # piso 1, piso 10
    s.aire(41, 4, 46, 16)                                    # bajada al piso 2 (este)
    s.aire(10, 13, 46, 16)                                   # piso 2, piso 17
    s.aire(4, 13, 9, 23)                                     # bajada al piso 3 (oeste)
    s.aire(4, 19, 59, 23)                                    # piso 3, piso 24
    s.rampa(24, 24, 2, True); s.roca(28, 22, 31, 23); s.rampa(32, 24, 2, False)   # montículo
    # cerradura vista antes (como en la 3 vieja): al otro lado de la bajada al piso 2, un túnel tapado
    # por un muro de ataque cargado, con un cofre al fondo. Se ve desde el pasillo de los rayos.
    s.roca(45, 10, 46, 16); s.aire(47, 4, 57, 9)
    s.cosa("muro", 47, 9, nombre="MuroCargadoTunel")
    s.cosa("cofre", 55, 9, oro=250, nombre="CofreTunelCargado", dy=2, props=["SkinIndex = 2"])
    s.escalera(8, 0, 9)                                      # de vuelta a la 2
    s.escalera(41, 10, 16)
    s.escalera(9, 17, 23)
    s.cosa("jugador", 6, 9)
    for i, c in enumerate((16, 22, 28)):
        s.cosa("rayo", c, 9, techo=4, nombre=f"RayoPasillo{i + 1}", props=RAYO(192, round(0.5 * i, 1)))
    for i, (c, d) in enumerate(((20, 0.3), (34, 1.1))):
        s.cosa("rayo", c, 16, techo=13, nombre=f"RayoBajo{i + 1}", props=RAYO(128, d))
    s.cosa("murcielago", 35, 9, dormido=True, techo=4)
    s.cosa("hongo", 28, 16)
    s.cosa("fogata", 14, 16); s.cosa("bandido3", 16, 16)     # un bandido calentándose al fondo del piso 2
    s.cosa("rata", 20, 23)
    s.cosa("sierra", 11, 23, nombre="SierraPiso1", x_px=368, y_px=758, props=["TravelOffset = Vector2(160, 0)", "TravelSpeed = 110.0"])
    s.cosa("sierra", 40, 23, nombre="SierraPiso2", x_px=1424, y_px=758,
           props=["TravelOffset = Vector2(-160, 0)", "TravelSpeed = 110.0", "StartProgress = 0.5"])
    s.cosa("flechas", 58, 23, nombre="BallestaSalida", props=["Direction = Vector2(-1, 0)", "FireInterval = 2.4", "MaxDistance = 600.0"])
    s.cosa("estalactita", 30, 0, techo=19, props=VERDE(2, 117), usa=["tx_estalactita2"])
    s.cosa("bandido7", 50, 23)
    s.salida("HaciaCueva2", "arriba", 8, 0, ruta("InteriorCueva2Esmeralda"), (43, 35))
    s.salida("HaciaCueva4", "este", 59, 23, ruta("InteriorCueva4Esmeralda"), (2, 7))
    return s


# ───────────────────────────── InteriorCueva4Esmeralda ─────────────────────────────
# Reemplaza a InteriorCueva4 (la vieja, el nido de arañas, no se toca). Se entra arriba a la izquierda
# y se ve el nido entero de una: una escalera de repisas sueltas que baja en diagonal hasta la salida
# del este (a InteriorCueva5), sobre un hoyo lleno de arañas. Si te caés (o bajás a buscar el cofre),
# el fondo del nido tiene la salida al campamento (oeste) y una escalera al este para volver a las
# repisas, con una ballesta abajo que tira hacia arriba (como en la sala vieja).
def nido():
    s = Sala("InteriorCueva4Esmeralda", 52, 34, 0)
    s.piso(0, 10, 8, 4)                                      # repisa de llegada, piso 8
    s.aire(11, 4, 44, 30)                                    # el nido, piso 31
    s.roca(9, 8, 10, 8)                                      # borde de la repisa de llegada
    for x0, x1, fila in ((13, 17, 10), (20, 24, 12), (27, 31, 14), (34, 38, 16)):
        s.roca(x0, fila, x1, fila)                           # repisas sueltas que bajan al este
    s.roca(41, 18, 44, 18); s.piso(45, 51, 18, 13)           # cornisa del este y túnel a InteriorCueva5
    s.piso(0, 10, 31, 27)                                    # túnel del fondo al campamento
    s.rampa(24, 31, 2, True); s.roca(28, 29, 30, 30); s.rampa(31, 31, 2, False)   # loma de huevos en el fondo
    s.escalera(40, 18, 30)                                   # enganchada a la cornisa del este (en la escena, x 1290)
    s.cosa("jugador", 3, 7)
    s.cosa("flechas", 40, 30, nombre="FlechaSubeLaEscalera",
           props=["Direction = Vector2(0, -1)", "FireInterval = 2.4", "MaxDistance = 700.0"])
    s.cosa("estalactita", 29, 0, techo=4, props=VERDE(1, 111), usa=["tx_estalactita1"])
    s.cosa("estalactita", 15, 0, techo=4, dx=4, props=VERDE(2, 117), usa=["tx_estalactita2"])
    s.cosa("estalactita", 21, 0, techo=4, dx=8, props=VERDE(1, 111), usa=["tx_estalactita1"])
    s.cosa("arana", 46, 17)  # tras la telarana (Objetos/TelaranaBarrera, puesta a mano en la escena, x 1168)
    s.cosa("arana", 20, 30)
    s.cosa("aranaoscura", 33, 30)
    s.cosa("cofre", 43, 30, oro=150, nombre="CofreNido", dy=2, props=["SkinIndex = 2"])
    s.salida("HaciaCueva3", "oeste", 0, 7, ruta("InteriorCueva3Esmeralda"), (57, 23))
    s.salida("HaciaCampamento", "oeste", 0, 30, ruta("CuevaCampamentoEsmeralda"), (41, 9))
    s.salida("HaciaCueva5", "este", 51, 17, ruta("InteriorCueva5Esmeralda"), (2, 18))
    return s


# ───────────────────────────── InteriorCueva5Esmeralda ─────────────────────────────
# Reemplaza a InteriorCueva5 (la vieja no se toca). El lago: un puente de raíces (tablones de una vía)
# cruza la caverna sobre agua en la que se nada, entre dos péndulos largos que bajan del techo; gotean
# dos goteras al agua y hay murciélagos. Al fondo del lago, un cofre para quien se tire a nadar.
# Del otro lado, la hoguera y un bandido que la cuida; la salida sigue a InteriorCueva6.
def lago():
    s = Sala("InteriorCueva5Esmeralda", 50, 34, 0)
    s.piso(0, 8, 19, 14)                                     # repisa oeste, de InteriorCueva4, piso 19
    s.aire(9, 6, 40, 30)                                     # la caverna del lago, fondo en la fila 31
    s.piso(41, 49, 19, 13)                                   # repisa este: hoguera y salida a la 6
    s.tablon(9, 40, 19)                                      # puente de raíces
    s.roca(16, 27, 19, 30); s.roca(31, 25, 33, 30)           # rocas en el fondo del lago
    s.cosa("jugador", 3, 18)
    s.cosa("agua", 9, 0, techo=21, dx=-16, nombre="Lago", props=["Width = 1024.0", "Height = 320.0"])
    for i, (c, d) in enumerate(((19, 0.0), (30, 0.5))):
        s.cosa("pendulo", c, 18, nombre=f"PenduloPuente{i + 1}", x_px=c * 32 + 16, y_px=192,
               props=["ChainLength = 340.0", "BallDiameter = 48.0", "MaxAngleDegrees = 22.0", "SwingPeriod = 4.2", f"StartPhase = {d}"])
    s.cosa("gota", 13, 0, techo=6, nombre="Gota1", props=["FallDistance = 460.0"])
    s.cosa("gota", 36, 0, techo=6, nombre="Gota2", props=["FallDistance = 460.0"])
    s.cosa("murcielago", 12, 15); s.cosa("murcielago", 37, 15)
    s.cosa("cofre", 25, 30, oro=200, nombre="CofreFondoLago", dy=2, props=["SkinIndex = 2"])
    s.cosa("hoguera", 46, 18)
    for c in (16, 25, 34, 45):
        s.cosa("luz", c, 18, props=LUZ)                                 # el puente y la orilla este no tienen deco con luz
    s.cosa("bandido6", 43, 18)
    s.salida("HaciaCueva4", "oeste", 0, 18, ruta("InteriorCueva4Esmeralda"), (49, 17))
    s.salida("HaciaCueva6", "este", 49, 18, ruta("InteriorCuevaEspiralEsmeralda"), (4, 9))
    return s


# ───────────────────────────── InteriorCuevaEspiralEsmeralda ─────────────────────────────
# Entre la 5 (hoguera) y la 6. Dos caminos: el recto al este está cerrado por una reja; el pozo baja a un
# caracol que rodea la galería del medio y sale del otro lado de esa misma reja, que se abre sola al llegar
# (ZonaFinEspiral) y queda abierta: al morir se vuelve de la hoguera por el atajo, sin repetir la espiral.
# Recorrido: pozo (sur) -> pasillo del fondo (este): cocodrilo, loma del hongo, ácido con péndulo ->
# subida (norte): tronquitos y raíz que sube sola, con ballesta -> se cae a la galería (sin vuelta atrás) ->
# escalera del oeste -> pasillo de la sierra por encima de la galería (este) -> puente detrás de la reja.
# En la galería, encerrona de cuatro oleadas (Rehusables/EncerronaEspiral.tscn): se cierra la reja del oeste.
def espiral():
    s = Sala("InteriorCuevaEspiralEsmeralda", 64, 42, 0)
    # camino recto
    s.aire(0, 5, 14, 9)                                      # boca desde la 5, piso 10
    s.aire(15, 6, 63, 9)                                     # recto al este
    s.aire(28, 3, 41, 5)                                     # techo alto donde sale la espiral
    s.aire(48, 4, 63, 7); s.rampa(46, 10, 2, True); s.roca(50, 8, 63, 9)   # sube hacia la 6, piso 8
    s.cosa("reja", 25, 9, alto=4, id="cueva_espiral_reja", nombre="RejaEspiral")
    # 1) el pozo, al oeste
    s.aire(12, 10, 14, 12); s.aire(6, 13, 14, 36)
    POZO = ((10, 14, 20, 344), (6, 9, 24, 216), (10, 14, 28, 428), (6, 9, 32, 216))   # x0, x1, fila, x de los pinchos
    # Sin escalera (pedido del autor): se baja saltando y no se vuelve; la salida es la reja del final. Las repisas
    # se alternan de pared a pared (hueco de 4) para que no se pueda caer derecho. Las de la 28 y la 32 castigan caer corriendo: ahí no hay
    # altura para saltar pinchos (32 px de techo libre).
    for x0, x1, fila, px in POZO:
        s.roca(x0, fila, x1, fila)
        s.cosa("pinchos_cueva", x0, fila - 1, nombre=f"PinchosPozo{fila}", dx=px - (x0 * 32 + 16))
    # 2) pasillo del fondo, piso 37
    s.aire(6, 31, 59, 36)
    s.roca(6, 32, 9, 32)                                     # la última repisa cuelga dentro del pasillo
    s.aire(17, 37, 21, 37)                                   # charco del cocodrilo
    s.rampa(25, 37, 2, True); s.roca(29, 35, 31, 36); s.rampa(32, 37, 2, False)   # loma del hongo
    s.aire(37, 37, 47, 38); s.tablon(39, 45, 37)             # hoyo de ácido: los saltos quedan fuera del péndulo
    # 3) la subida, al este
    s.aire(52, 17, 59, 36)
    s.tablon(56, 58, 35); s.tablon(52, 54, 33); s.roca(57, 31, 59, 31)
    s.aire(46, 17, 51, 20)                                   # borde por donde se cae a la galería
    # 4) la galería, en el corazón del caracol, piso 27
    s.aire(23, 19, 48, 26)
    s.rampa(29, 27, 2, True); s.roca(33, 25, 38, 26); s.rampa(39, 27, 2, False)   # loma del medio
    s.tablon(26, 30, 23); s.tablon(41, 45, 23)               # balcones
    s.roca(23, 19, 23, 22)                                   # dintel: la reja se esconde acá arriba
    s.cosa("reja", 23, 26, alto=4, id="", nombre="RejaEncerrona", props=["StartsOpen = true"])
    # desde el balcón este se llega saltando a la cornisa por donde se cae: también se cierra
    s.cosa("reja", 49, 20, alto=4, id="", nombre="RejaEncerronaEste", props=["StartsOpen = true"])
    s.cosa("encerrona", 35, 22, dx=0, nombre="Encerrona",
           props=['Rejas = [NodePath("../RejaEncerrona"), NodePath("../RejaEncerronaEste")]', 'Id = "cueva_espiral_encerrona"'])
    # 5) salida al oeste y 6) pasillo por encima de la galería, piso 16
    s.aire(18, 12, 22, 26); s.escalera(22, 16, 26)
    s.aire(23, 12, 36, 15)
    s.aire(29, 10, 36, 11); s.tablon(29, 36, 10)             # puente detrás de la reja
    s.tablon(31, 32, 14); s.tablon(34, 35, 12)
    s.cosa("fin_reja", 32, 9, nombre="ZonaFinEspiral", ancho=12, alto=4, reja="RejaEspiral")

    s.cosa("jugador", 4, 9)
    s.cosa("murcielago", 8, 27, dormido=True, techo=13)
    s.cosa("murcielago", 8, 27)
    s.cosa("gota", 11, 0, techo=13, nombre="GotaPozo", props=["FallDistance = 210.0"])
    s.cosa("flechas", 6, 27, nombre="BallestaPozo", props=["FireInterval = 2.4", "MaxDistance = 300.0"])
    s.cosa("agua", 17, 0, techo=37, dx=-16, nombre="Charco", props=["Width = 160.0", "Height = 32.0", "IsSwimmable = false", "Harmless = true", "WaveEdgeAmplitude = 1.5", "WaveEdgeFrequency = 2.0", "CrestColor = Color(0.6, 0.85, 0.75, 0.55)"])
    s.cosa("cocodrilo", 19, 37, nombre="CocodriloCharco")
    s.cosa("hongo", 30, 34)
    s.cosa("estalactita", 24, 0, techo=31, props=VERDE(1, 111), usa=["tx_estalactita1"])
    s.cosa("acido", 37, 38, nombre="PozoAcido", hasta=47, hondo=1)
    s.cosa("pendulo", 42, 36, nombre="PenduloAcido", x_px=1360, y_px=992,
           props=["ChainLength = 126.0", "BallDiameter = 48.0", "MaxAngleDegrees = 50.0", "SwingPeriod = 3.4"])
    s.cosa("arana", 50, 36)
    s.cosa("raiz", 55, 30, dx=8, nombre="RaizSubida", props=["PointBOffset = Vector2(-80, -320)"],
           une_ida=[((57, 30), (51, 20))])
    s.cosa("flechas", 59, 23, nombre="BallestaRaiz", props=["Direction = Vector2(-1, 0)", "FireInterval = 2.6", "MaxDistance = 300.0"])
    s.cosa("murcielago", 19, 20, dormido=True, techo=12)
    s.cosa("sierra", 24, 15, nombre="SierraPasillo", x_px=816, y_px=518,   # medio enterrada, detrás del borde del piso
           props=["z_index = -3", "TravelOffset = Vector2(336, 0)", "TravelSpeed = 150.0"])
    # secreto al pie del pozo, del lado contrario a donde sigue el camino
    s.aire(4, 34, 5, 36); s.aire(1, 34, 3, 36)
    s.cosa("secreto", 4, 36, alto=3, ancho=2, cara=1, id="cueva_espiral_secreto", tapa=[(4, 34, 5, 36), (1, 34, 3, 36)])
    s.cosa("cofre", 2, 36, oro=200, nombre="CofrePiePozo", dy=2, props=["SkinIndex = 2"])
    for i, (cx, cy) in enumerate(((10, 15), (9, 27), (42, 36), (55, 24), (33, 9), (35, 24), (27, 24), (45, 24))):
        s.cosa("luz", cx, cy, nombre=f"LuzEspiral{i + 1}", props=LUZ)
    s.salida("HaciaCueva5", "oeste", 0, 9, ruta("InteriorCueva5Esmeralda"), (47, 18))
    s.salida("HaciaCueva6", "este", 63, 7, ruta("InteriorCueva6Esmeralda"), (2, 28))
    return s


# ───────────────────────────── InteriorCueva6Esmeralda ─────────────────────────────
# Reemplaza a InteriorCueva6 (la vieja no se toca). Sala de escape: se entra por el piso al oeste,
# sin nada para subir, y ahí abajo anda la araña grande (SpiderBoss, la versión simple que merodea,
# escupe y embiste; no la de la SpiderBossArena): el susto es topársela en el piso. Pasándola, recién
# en el medio arranca la subida: repisas en diagonal hacia la salida a InteriorCueva7, arriba al este,
# mientras te corre y te escupe desde abajo. Si te caés, se vuelve a subir por el primer tronquito.
# Cerraduras a la vista:
#  - soga: cuelga a la izquierda de la primera repisa, sobre la caída al piso de la araña; del otro
#    lado, una plataforma alta con cofre a la que solo se llega balanceándose (guantes, más adelante).
#  - doble salto: arriba al este, una repisa con cofre 4 bloques por encima de la última repisa.
# La vieja quedaba trabada sin doble salto (escalón de 145 px al final); esta se sale con salto simple.
def escape():
    s = Sala("InteriorCueva6Esmeralda", 92, 32, 0)
    s.piso(0, 5, 29, 24)                                     # boca desde InteriorCueva5, piso 29
    s.aire(6, 6, 85, 28)                                     # la caverna
    s.piso(86, 91, 14, 9)                                    # túnel alto a InteriorCueva7, piso 14
    # la subida, recién pasando a la araña: tronquitos (tablones de una vía), cada uno 2 bloques
    # sobre el anterior, lo que llega el salto simple; el primero, 2 sobre el piso
    for x0, x1, fila in ((44, 48, 27), (50, 54, 25), (56, 60, 23), (62, 66, 21), (68, 72, 19),
                         (74, 78, 17), (80, 85, 15)):
        s.tablon(x0, x1, fila)
    # sin escalera: si te caés, se vuelve a subir por el primer tronquito
    s.aire(82, 29, 84, 31)                                   # pozo hacia Las Lavas, tapado: se abre con la picada
    s.cosa("pozo_lavas", 83, 28, nombre="PozoHaciaLavas")
    s.tablon(34, 38, 19)                                     # plataforma de la soga (solo balanceándose)
    s.tablon(78, 81, 10)                                     # tronquito del doble salto (5 sobre el último)
    s.cosa("jugador", 2, 28)
    s.cosa("aranajefa", 26, 28)
    s.cosa("cuerdas", 43, 0, techo=6, nombre="SogaPlataforma", props=["Count = 1", "RopeLength = 544.0"])
    s.cosa("cofre", 36, 18, oro=300, nombre="CofreSoga", dy=2, props=["SkinIndex = 2"])
    s.cosa("luz", 36, 18, props=LUZ)                                    # que se vea el premio desde abajo
    s.cosa("cofre", 80, 9, oro=400, nombre="CofreDobleSalto", dy=2, props=["SkinIndex = 2"])
    s.cosa("estalactita", 70, 0, techo=6, props=VERDE(2, 117), usa=["tx_estalactita2"])
    s.salida("HaciaCueva5", "oeste", 0, 28, ruta("InteriorCuevaEspiralEsmeralda"), (58, 7))
    s.salida("HaciaCueva7", "este", 91, 13, ruta("InteriorCueva7Esmeralda"), (3, 7))
    return s


# ───────────────────────────── InteriorCueva7Esmeralda ─────────────────────────────
# Reemplaza a InteriorCueva7 (la vieja no se toca). El cruce: se llega a un balcón alto al oeste y se
# baja a la sala. De acá salen las tres ramas de las llaves (roja al oeste, verde al este, violeta
# arriba por una escalera larga con un descanso) y en el medio del piso está el pozo tapado por la
# compuerta de los tres candados de los bandidos, que lleva a la araña. Dos bandidos la cuidan.
# Arreglo sobre la vieja: escalera del piso al balcón, para poder volver a la 6.
LLAVES = "res://scenes/world/Mapas/Cueva1/Llaves/"
def cruce():
    s = Sala("InteriorCueva7Esmeralda", 52, 24, 0)
    s.aire(1, 2, 50, 18)                                     # la sala, piso en la fila 19
    s.aire(0, 3, 0, 7); s.roca(1, 8, 8, 8)                   # boca y balcón desde InteriorCueva6
    s.escalera(9, 8, 18)                                     # del piso al balcón: la vuelta a la 6
    s.aire(0, 14, 0, 18); s.aire(51, 14, 51, 18)             # bocas de las ramas roja (oeste) y verde (este)
    s.rampa(11, 19, 2, True); s.roca(15, 17, 18, 18); s.rampa(19, 19, 2, False)   # loma antes del pozo
    s.aire(24, 19, 28, 23)                                   # el pozo a la araña, bajo la compuerta
    s.roca(36, 10, 44, 10)                                   # descanso de la subida a la rama violeta
    s.escalera(45, 10, 18)                                   # del piso al descanso
    s.aire(39, 0, 41, 1); s.escalera(40, 0, 9)               # del descanso a la rama violeta
    s.cosa("jugador", 3, 7)
    s.cosa("compuerta", 26, 18)
    s.cosa("corpulento", 34, 18); s.cosa("bandido4", 38, 18)
    s.salida("HaciaCueva6", "oeste", 0, 7, ruta("InteriorCueva6Esmeralda"), (89, 13))
    s.salida("HaciaRoja", "oeste", 0, 18, LLAVES + "LlaveRoja1_Galeria.tscn", mundo=(2608, -104))
    s.salida("HaciaVerde", "este", 51, 18, LLAVES + "LlaveVerde1_Campamento.tscn", mundo=(144, -40))
    s.salida("HaciaVioleta", "arriba", 40, 0, LLAVES + "LlaveVioleta1_Cubos.tscn", mundo=(272, -40))
    s.salida("HaciaAbajo", "abajo", 26, 23, "res://scenes/world/Mapas/AntesalaArana.tscn", mundo=(208, -864))
    return s


# ───────────────────────────── CuevaCampamentoEsmeralda ─────────────────────────────
# Reemplaza a CuevaCampamento (el greybox viejo no se toca). Callejón al oeste del fondo del nido:
# se llega por la cornisa del este y se ve, del otro lado de un pozo de ácido, el anillo de Capulino
# en la cornisa del oeste. Se cruza solo con las 2 sogas que se balancean alternadas (hacen falta los
# guantes: candado visible, como en la sala vieja). Sin guantes queda el cofre de la isla.
def campamento():
    s = Sala("CuevaCampamentoEsmeralda", 45, 27, 0)
    s.aire(1, 1, 44, 9)                                      # caverna sobre las cornisas, piso 10
    s.roca(42, 1, 44, 4)                                     # boca del túnel al nido (techo bajo)
    s.aire(10, 10, 34, 24)                                   # el pozo, fondo en la fila 25
    # isla en el medio del ácido, fuera de cuadro desde las cornisas: cofre para quien se tira a ciegas. Se sale por
    # la RaizElevadora (Objetos/RaizIsla, puesta a mano en la escena, x 840): sube sola al pisarla y te deja a un
    # salto de la cornisa del este, nunca de la del anillo.
    s.roca(21, 22, 24, 24)
    s.cosa("cofre", 22, 21, oro=250, nombre="CofreIsla", dy=2, props=["SkinIndex = 2"])
    s.cosa("jugador", 41, 9)
    s.cosa("acido", 10, 23, nombre="PozoAcido", hasta=34, hondo=2)
    for i, (cx, dx) in enumerate(((17, -10), (27, 10))):   # x 550/890: solo dos, hay que esperar el balanceo en cada salto
        s.cosa("cuerda", cx, 1, techo=1, dx=dx, nombre=f"Cuerda{i + 1}",
               props=["Length = 220.0"] + (["PhaseOffset = 3.1416"] if i % 2 == 0 else []))
    s.cosa("llave", 3, 9, item="anillo_capulino", nombre="AnilloCapulino")
    s.cosa("luz", 22, 9, nombre="LuzSogas", props=LUZ)                  # el medio del pozo no tiene piso con deco
    s.cosa("luz", 16, 22, nombre="LuzAcidoOeste", props=LUZ); s.cosa("luz", 29, 22, nombre="LuzAcidoEste", props=LUZ)
    s.salida("HaciaCueva4", "este", 44, 9, ruta("InteriorCueva4Esmeralda"), (2, 30))
    return s


SALAS = [gruta, pozo, rayos, nido, lago, espiral, escape, cruce, campamento]


# La parte de arriba de cada escalera tiene que quedar al ras de un piso de al lado (o de una salida):
# si no, el personaje sube hasta el tope y queda parado en el aire. Avisa al exportar.
def _revisar_escaleras():
    for fn in SALAS:
        s = fn()
        for cx, a, b in s.escaleras:
            def c(x, y): return s.g[y][x] if 0 <= y < s.H and 0 <= x < s.W else '#'
            al_ras = any(c(cx + d, a) != '.' and c(cx + d, a - 1) == '.' for d in (-1, 1))
            if not al_ras and c(cx, a - 1) != '#' and a > 0:
                print(f"AVISO escalera {s.nombre} {(cx, a, b)}: el tope no queda al ras de ningún piso")


_revisar_escaleras()
