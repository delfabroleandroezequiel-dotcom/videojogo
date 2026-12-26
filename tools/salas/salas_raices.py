"""Las Raíces rehechas de cero (2026-12-20). Lote 1: Enredo, Pozo, Cuna (hub) y Pantano.
Lote 2: Columpios, Espinas vivas, Chimenea y Árbol hueco.
Lote 3: Rastro, Antesala, Arena de las raíces, Descanso, Arena del Lobo de Fuego y Comunidad.
Misma técnica que la Mina Nueva y la cueva esmeralda: grilla -> exportar.py -> vestir_sala.py (KIT=raices)
-> enchufar_arte.py. Las salas viejas de Mapas/Raices/ (v2 greybox) se borraron el 2026-12-20; su
estructura y contenido quedan descritos en DisenoNiveles §6c.

Zona OPCIONAL y muy difícil (DisenoMundo, 2026-12-20): pensada para la vuelta de Enterbill, pero se entra
desde después de Ullatorp con guantes + doble salto. La ruta principal se mide con ese kit AL LÍMITE
(subidas de 5 filas, que es todo el doble salto); la dificultad sale de la ejecución: casi sin piso,
barro abajo (te devuelve al último piso firme y lastima), espinas en las paredes del pozo (matan),
cuerdas, lianas, sogas, raíces que se hunden, arañas colgantes y murciélagos.
Las habilidades de después (dash en el aire, cargado) abren cofres y extras.

usar: SALAS_MOD=salas_raices py exportar.py <dir> / DOBLE=1 py verificar.py <dir>"""
from sala import Sala

CARPETA = "res://scenes/world/Mapas/RaicesNueva/"
ZONA = "LAS RAÍCES"
FONDO = "cueva"  # sin FondoMina: el fondo lejano lo pinta el autor (2026-12-20)
# zona fría (Afterimage §7.3-7.4): aire azul-violeta y una penumbra fría; las luces chicas cálidas son los hongos ámbar
AIRE = "Color(0.16, 0.14, 0.27, 1)"
OSCURIDAD = "Color(0.34, 0.32, 0.52, 1)"

RES_EXTRA = {}
RES_EXTRA["tx_reja_zona"] = ("Texture2D", "res://assets/sprites/deco/RaicesKit/RejaRaices.png")  # reja de raíces trenzadas
RES_EXTRA["muro"] = ("PackedScene", "res://scenes/world/Rehusables/MuroCargadoRaices.tscn")     # muro cargado: tapón de tierra y raíces
# tapón de los muros secretos y piedritas, en la paleta de la zona (relleno 12,11,23)
COLOR_TAPA = "Color(0.047, 0.043, 0.09, 1)"
COLOR_PIEDRA_SECRETO = "Color(0.3, 0.27, 0.36, 1)"

R = "res://scenes/world/"
EXTRA = {
    # tipo: (recurso, ruta, nombre de nodo, dy, padre). Con techo=<fila> se cuelga de ese techo.
    "cuerda": ("PackedScene", R + "Rehusables/Rope.tscn", "Cuerda", 0, "Objetos"),
    "liana": ("PackedScene", R + "Rehusables/Vine.tscn", "Liana", 0, "Objetos"),
    "soga": ("PackedScene", R + "Rehusables/HangRope.tscn", "Soga", 0, "Objetos"),
    "raizh": ("PackedScene", R + "Rehusables/RaizHundibleRaices.tscn", "RaizHundible", 0, "Objetos"),  # con la raíz-plataforma del kit
    "arana_colgante": ("PackedScene", R + "Rehusables/AranaColgante.tscn", "AranaColgante", 0, "Trampas"),
    "espinas": ("PackedScene", R + "Rehusables/ThornVine.tscn", "Espinas", 0, "Trampas"),
    "espr": ("PackedScene", R + "Rehusables/EspinasRetractiles.tscn", "EspinasRetractiles", 0, "Trampas"),
    "pajaro": ("PackedScene", R + "Enemigos/PajaroRaices.tscn", "Pajaro", 0, "Enemigos"),
    "agua": ("PackedScene", R + "Rehusables/AguaCueva.tscn", "Estanque", 0, "Trampas"),
    "trampilla": ("PackedScene", R + "Door.tscn", "Trampilla", -16, "."),
    "lobo_gris": ("PackedScene", R + "Enemigos/Lobos/LoboGris.tscn", "LoboGris", 30, "Enemigos"),
    "lobo_musgo": ("PackedScene", R + "Enemigos/Lobos/LoboMusgo.tscn", "LoboMusgo", 30, "Enemigos"),
    "atajo": ("PackedScene", R + "LevelTransition.tscn", "AtajoRaices1", 50, "."),
}

# colores de las piezas existentes llevados a la paleta azul-violeta (el arte propio de lianas y sogas va después)
TINTE_LIANA = "Tint = Color(0.78, 0.74, 0.98, 1)"
TINTE_CUERDA = "TintColor = Color(0.9, 0.84, 1, 1)"
BARRO = ["AcidColor = Color(0.58, 0.34, 0.62, 1)", "Damage = 20"]
RAIZ_H = "Delay = 0.25"
ESPINAS = "Tint = Color(0.85, 0.62, 0.95, 1)"  # las espinas de serie son verdes
AGUA = ["ShallowColor = Color(0.3, 0.32, 0.62, 1)", "DeepColor = Color(0.04, 0.03, 0.12, 1)",
        "CausticColor = Color(0.66, 0.68, 0.95, 1)", "IsSwimmable = true", "InstantKill = false"]
PAJARO = "Tint = Color(0.72, 0.68, 1, 1)"      # el pájaro de serie es ámbar: el ámbar queda para los hongos


def ruta(n):
    return CARPETA + n + ".tscn"


def isla(s, x0, x1, fila, grueso=2):
    """Maraña de raíces flotando sobre el barro: piso en `fila`, `grueso` filas de alto."""
    s.roca(x0, fila, x1, fila + grueso - 1)


def liana(s, cx, fila_arriba, fila_abajo, une=(), **kw):
    """Liana trepable que cuelga desde el techo de la fila `fila_arriba` hasta los pies en `fila_abajo`."""
    largo = (fila_abajo + 1 - fila_arriba) * 32
    s.cosa("liana", cx, 0, techo=fila_arriba, props=[f"Length = {largo}.0", "Sway = true", "VineScale = 0.6", TINTE_LIANA], une=list(une), **kw)


# ───────────────────────────── RaicesN02_Enredo ─────────────────────────────
# Se entra por el este desde Raices1. Abajo: isletas sobre el barro, el hueco grande se cruza con dos
# cuerdas en contrafase colgadas de una maraña, y la soga larga lleva a la orilla oeste. Arriba (liana
# junto a la entrada): copa por encima de las cuerdas hasta un mirador, desde el que se ve el cofre del
# nicho oeste a 13 celdas (416 px): DASH EN EL AIRE, se vuelve después. Del mirador se baja al camino de
# abajo (las dos rutas se juntan antes de la soga).
def enredo():
    s = Sala("RaicesN02_Enredo", 84, 32, 22)
    s.aire(0, 3, 83, 29)
    s.roca(0, 3, 9, 4); s.roca(19, 3, 28, 5); s.roca(60, 3, 70, 4)     # techo irregular
    s.roca(76, 22, 83, 29)                                             # orilla de la entrada, piso 22
    isla(s, 68, 72, 25)
    isla(s, 61, 64, 21, 3)
    s.roca(46, 8, 57, 11)                                              # maraña alta: piso de la copa y ancla de las cuerdas
    isla(s, 36, 42, 24, 3)
    s.tablon(37, 40, 19)                                               # raíz alta sobre la isleta: arranque de la soga
    isla(s, 12, 19, 21, 3)
    s.roca(0, 24, 8, 29); s.roca(4, 23, 8, 23)                         # orilla oeste con lomo
    s.roca(61, 9, 73, 10)                                              # copa este (se sube por la liana)
    s.roca(41, 11, 43, 12)                                             # tocón de la copa
    s.roca(30, 10, 37, 11)                                             # mirador
    s.roca(0, 10, 16, 12)                                              # nicho del cofre (dash)
    s.cosa("jugador", 80, 21)
    s.cosa("acido", 0, 28, nombre="Barro", hasta=83, hondo=2, props=BARRO)
    liana(s, 75, 3, 21, une=[((77, 21), (73, 8))])
    s.cosa("cuerda", 55, 0, techo=12, props=["Length = 230.0", "VisualWidth = 9.0", TINTE_CUERDA], nombre="Cuerda1")
    s.cosa("cuerda", 49, 0, techo=12, props=["Length = 230.0", "PhaseOffset = 3.1416", "VisualWidth = 9.0", TINTE_CUERDA],
           nombre="Cuerda2", une=[((61, 20), (42, 23))])
    s.cosa("soga", 20, 0, techo=17, dx=-16, props=["Length = 512.0", "VisualWidth = 8.0"], nombre="SogaLarga", une=[((37, 18), (19, 20)), ((36, 23), (19, 20))])
    s.cosa("arana_colgante", 39, 0, techo=6, props=["DropLength = 470.0"])
    s.cosa("murcielago", 24, 0, dormido=True, techo=6)
    s.cosa("murcielago", 52, 0, dormido=True, techo=12, dx=8)
    s.cosa("cofre", 12, 9, oro=250, nombre="CofreNicho", dy=2, props=["SkinIndex = 2"])
    s.salida("HaciaRaices1", "este", 83, 21, "res://scenes/world/Mapas/Raices1.tscn", mundo=(-600, -300))
    s.salida("HaciaPozo", "oeste", 0, 23, ruta("RaicesN03_Pozo"), (40, 5))
    return s


# ───────────────────────────── RaicesN03_Pozo ─────────────────────────────
# Pozo vertical: se baja en zigzag (repisas de raíz y plataformas de un sentido) con espinas en las dos
# paredes. Subirlo de vuelta pide el doble salto entero en cada repisa (5 filas). A media bajada, en la
# pared este, la boca de un túnel tapada por un MURO CARGADO con un cofre detrás (se ve al bajar).
# Abajo, barro y la salida oeste a la Cuna.
def pozo():
    s = Sala("RaicesN03_Pozo", 44, 64, 6)
    s.aire(4, 2, 43, 59)
    s.roca(34, 6, 43, 7)                                               # boca de arriba, piso 6
    s.roca(38, 8, 43, 25); s.roca(38, 31, 43, 59)                      # pared este, con el túnel en las filas 26-30
    s.roca(40, 2, 43, 2)
    isla(s, 26, 31, 11)                                                # L1
    isla(s, 16, 22, 16)                                                # L2
    s.tablon(24, 30, 21)                                               # L3 (raíz de un sentido)
    isla(s, 17, 22, 26)                                                # L4
    isla(s, 26, 37, 31)                                                # L5: repisa del muro
    isla(s, 16, 22, 36)                                                # L6
    isla(s, 6, 12, 41)                                                 # L7
    isla(s, 14, 22, 46)                                                # L8
    s.tablon(4, 10, 51)                                                # L9
    s.aire(0, 51, 3, 55); s.roca(0, 56, 9, 59)                         # orilla de abajo, piso 56, salida oeste
    s.cosa("jugador", 40, 5)
    s.cosa("acido", 10, 58, nombre="Barro", hasta=37, hondo=2, props=BARRO)
    s.cosa("muro", 38, 30)
    s.cosa("cofre", 41, 30, oro=350, nombre="CofreTunel", dy=2, props=["SkinIndex = 2"])
    liana(s, 12, 2, 33, une=[((12, 33), (16, 35)), ((12, 15), (16, 15))], nombre="LianaPozo")
    # espinas en las paredes (ThornVine acostada contra la pared)
    s.cosa("espinas", 4, 0, techo=10, dx=-8, props=["rotation = 1.5708", "Width = 480.0", "VineScale = 0.3", ESPINAS])
    s.cosa("espinas", 37, 0, techo=50, dx=8, props=["rotation = -1.5708", "Width = 480.0", "VineScale = 0.3", ESPINAS])
    s.cosa("arana_colgante", 33, 0, techo=12, props=["DropLength = 520.0"])
    s.cosa("murcielago", 20, 0, dormido=True, techo=38, dx=-16)
    s.salida("HaciaEnredo", "este", 43, 5, ruta("RaicesN02_Enredo"), (3, 23))
    s.salida("HaciaCuna", "oeste", 0, 55, ruta("RaicesN04_Cuna"), (49, 19))
    return s


# ───────────────────────────── RaicesN04_Cuna ─────────────────────────────
# Hub con hoguera. Salidas: el pozo (este), el pantano por abajo (oeste) y la repisa alta del oeste, que
# llega a la copa del pantano. La repisa está partida por una REJA: del lado de la hoguera se sube (liana o
# plataformas y estante) y se ve la reja cerrada; la palanca está del otro lado y se abre llegando por la
# copa del pantano. Es el atajo del bucle a la hoguera.
def cuna():
    s = Sala("RaicesN04_Cuna", 52, 26, 22)
    s.aire(1, 2, 50, 21)
    s.aire(0, 18, 0, 21); s.aire(0, 4, 0, 7); s.aire(51, 16, 51, 19)  # bocas
    s.roca(44, 20, 51, 21)                                             # llegada del pozo, piso 20
    s.roca(22, 21, 26, 21); s.roca(16, 21, 18, 21)                     # lomos de raíces
    s.aire(30, 22, 34, 22)                                             # hondonada
    s.roca(0, 8, 22, 9)                                                # repisa alta
    s.roca(10, 2, 16, 3)                                               # techo sobre la reja (no se pasa por arriba)
    s.tablon(25, 31, 8)                                                # raíz junto a la repisa
    s.roca(34, 12, 45, 13)                                             # estante este
    s.tablon(28, 33, 17)                                               # raíz baja
    s.cosa("jugador", 48, 19)
    s.cosa("hoguera", 12, 21)
    s.cosa("reja", 13, 7, alto=4, id="raices_atajo_cuna", nombre="RejaAtajo")
    s.cosa("palanca", 5, 7, nombre="PalancaAtajo", reja="RejaAtajo")
    liana(s, 24, 2, 21, une=[((24, 21), (22, 7))], nombre="LianaCuna")
    s.cosa("murcielago", 40, 0, dormido=True, techo=14)
    s.salida("HaciaPozo", "este", 51, 19, ruta("RaicesN03_Pozo"), (3, 55))
    s.salida("HaciaPantano", "oeste", 0, 21, ruta("RaicesN05_Pantano"), (85, 25))
    s.salida("HaciaPantanoCopa", "oeste", 0, 7, ruta("RaicesN05_Pantano"), (85, 11))
    return s


# ───────────────────────────── RaicesN05_Pantano ─────────────────────────────
# Dos pisos de una sola vía. Abajo (la ida, hacia el oeste): raíces que se hunden en el barro, soga larga
# y montículos. Arriba (la vuelta, desde los Columpios): la copa baja hacia el este entre dos arañas
# colgantes hasta la repisa alta de la Cuna, del lado de la palanca. De la copa se puede caer abajo; de
# abajo no se sube (13+ filas). Mismo desnivel que la Cuna entre sus dos salidas (14 filas).
def pantano():
    s = Sala("RaicesN05_Pantano", 88, 34, 26)
    s.aire(0, 2, 87, 31)
    s.roca(80, 26, 87, 31)                                             # orilla este, piso 26
    for i, cx in enumerate((76, 71, 66)):                              # raíces que se hunden (sin colisión de grilla)
        s.cosa("raizh", cx, 25, dx=0, props=["Width = 90.0", RAIZ_H], nombre=f"RaizHundible{i + 1}")
    isla(s, 56, 60, 26)
    isla(s, 30, 37, 24)
    isla(s, 16, 26, 21, 3)
    isla(s, 6, 12, 26)
    s.roca(0, 25, 4, 31)                                               # orilla oeste, piso 25
    # copa (arriba), bajando hacia el este
    s.roca(0, 6, 10, 7)
    s.roca(15, 8, 24, 9)
    s.roca(29, 10, 38, 11)
    s.roca(43, 11, 52, 12)
    s.roca(57, 12, 70, 13)
    s.roca(74, 12, 87, 13)
    s.cosa("jugador", 84, 25)
    s.cosa("acido", 5, 30, nombre="Barro", hasta=79, hondo=2, props=BARRO)
    s.cosas[-1]["une"] = []
    # las raíces que se hunden: el verificador las cruza como un tramo (ida y vuelta)
    s.cosas[0]["une"] = [((80, 25), (60, 25))]
    s.cosa("soga", 38, 0, techo=21, dx=0, props=["Length = 576.0", "VisualWidth = 8.0"], nombre="SogaPantano", une=[((56, 25), (37, 23))])
    s.cosa("arana_colgante", 33, 0, techo=2, props=["DropLength = 240.0"])
    s.cosa("arana_colgante", 62, 0, techo=2, props=["DropLength = 300.0"])
    s.cosa("murcielago", 22, 0, dormido=True, techo=10)
    s.salida("HaciaCuna", "este", 87, 25, ruta("RaicesN04_Cuna"), (2, 21))
    s.salida("HaciaCunaCopa", "este", 87, 11, ruta("RaicesN04_Cuna"), (2, 7))
    s.salida("HaciaColumpios", "oeste", 0, 24, ruta("RaicesN06_Columpios"), (76, 25))
    s.salida("HaciaColumpiosCopa", "oeste", 0, 5, ruta("RaicesN06_Columpios"), (76, 6))
    s.llegadas = [(2, 5)]  # se llega por la copa desde los Columpios
    return s


def espr(s, cx, cy, giro, largo, fase, dx=0):
    """Espinas retráctiles (salen con ritmo fijo). giro: "abajo" (del techo), "arriba" (del barro),
    "der" (de la pared oeste) o "izq" (de la pared este). Desde el borde de la celda (cx, cy)."""
    rot = {"abajo": "1.5708", "arriba": "-1.5708", "der": "0", "izq": "3.1416"}[giro]
    s.cosa("espr", cx, cy, dx=dx, props=[f"rotation = {rot}", f"Length = {largo}.0", f"Phase = {fase}", ESPINAS])


def cuerda(s, cx, techo, une=(), fase=0.0, largo=230):
    s.cosa("cuerda", cx, 0, techo=techo, props=[f"Length = {largo}.0", f"PhaseOffset = {fase}", "VisualWidth = 9.0", TINTE_CUERDA],
           une=list(une))


# ───────────────────────────── RaicesN06_Columpios ─────────────────────────────
# Caverna alta. Abajo sigue la zona hacia el oeste: cuatro cuerdas colgadas de marañas sobre el barro,
# de isleta en isleta. Desde la isleta central (el "islote") sube la vuelta: tres repisas con el doble
# salto entero y una cuerda alta hacia la repisa del este, que sale a la copa del Pantano (la vuelta a
# la Cuna por la reja). Mismo desnivel que el Pantano entre sus dos salidas (19 filas).
def columpios():
    s = Sala("RaicesN06_Columpios", 80, 34, 26)
    s.aire(0, 2, 79, 31)
    s.roca(72, 26, 79, 31)                                             # orilla este, piso 26 (llegada de abajo)
    s.roca(70, 7, 79, 8)                                               # repisa de la copa, piso 7
    isla(s, 60, 64, 27)                                                # I1
    isla(s, 53, 56, 23, 3)                                             # islote central
    isla(s, 36, 41, 25)                                                # I3
    isla(s, 18, 23, 26)                                                # I4
    s.roca(0, 25, 6, 31)                                               # orilla oeste, piso 25
    for x0 in (66, 45, 28, 11):                                        # marañas que sostienen las cuerdas
        isla(s, x0, x0 + 4, 14)
    s.roca(0, 2, 12, 4); s.roca(30, 2, 44, 3)                          # techo irregular
    # la vuelta por arriba: tres repisas desde el islote
    isla(s, 58, 61, 18)
    isla(s, 51, 54, 13)
    isla(s, 58, 61, 8)
    s.cosa("jugador", 76, 25)
    s.cosa("acido", 7, 30, nombre="Barro", hasta=71, hondo=2, props=BARRO)
    cuerda(s, 68, 16, une=[((72, 25), (64, 26))])
    cuerda(s, 47, 16, une=[((53, 22), (41, 24))], fase=3.1416)
    cuerda(s, 30, 16, une=[((36, 24), (23, 25))])
    cuerda(s, 13, 16, une=[((18, 25), (6, 24))], fase=3.1416)
    cuerda(s, 66, 2, une=[((61, 7), (70, 6))], largo=200)              # la cuerda alta de la vuelta
    s.cosa("murcielago", 38, 0, dormido=True, techo=4)
    s.cosa("murcielago", 56, 0, dormido=True, techo=2)
    s.salida("HaciaPantano", "este", 79, 25, ruta("RaicesN05_Pantano"), (2, 24))
    s.salida("HaciaPantanoCopa", "este", 79, 6, ruta("RaicesN05_Pantano"), (2, 5))
    s.salida("HaciaEspinas", "oeste", 0, 24, ruta("RaicesN07_Espinas"), (80, 23))
    return s


# ───────────────────────────── RaicesN07_Espinas ─────────────────────────────
# Dos caminos al islote común. Arriba: dos cuerdas entre espinas que bajan del techo con ritmo, y pájaros
# que solo atacan mientras estás colgado. Abajo: tres raíces que se hunden en el barro y espinas que salen
# del barro entre ellas. Los dos se juntan en el islote y el final es común, con dos cuerdas.
def espinas():
    s = Sala("RaicesN07_Espinas", 84, 30, 24)
    s.aire(0, 2, 83, 27)
    s.roca(76, 24, 83, 27)                                             # orilla este, piso 24
    s.roca(0, 24, 5, 27)                                               # orilla oeste, piso 24
    # arriba
    isla(s, 70, 74, 19)                                                # U0
    isla(s, 62, 66, 6)                                                 # maraña de la cuerda 1
    isla(s, 55, 58, 16)                                                # U1
    isla(s, 47, 51, 6)                                                 # maraña de la cuerda 2
    isla(s, 38, 42, 16)                                                # U2
    # abajo
    for i, cx in enumerate((72, 66, 60)):
        kw = {"une": [((76, 23), (53, 24))]} if i == 0 else {}
        s.cosa("raizh", cx, 24, props=["Width = 90.0", RAIZ_H], nombre=f"RaizHundible{i + 1}", **kw)  # cy = celda donde se para el jugador (piso 25)
    isla(s, 48, 53, 25)                                                # I1
    isla(s, 40, 44, 24)                                                # I2
    # final común
    isla(s, 30, 36, 22, 3)                                             # islote
    isla(s, 22, 26, 12)                                                # maraña de la cuerda 3
    isla(s, 14, 18, 23)                                                # I4
    isla(s, 8, 12, 12)                                                 # maraña de la cuerda 4
    s.cosa("jugador", 80, 23)
    s.cosa("acido", 6, 26, nombre="Barro", hasta=75, hondo=2, props=BARRO)
    s.cosas[-1]["une"] = []
    cuerda(s, 64, 8, une=[((70, 18), (58, 15))])
    cuerda(s, 49, 8, une=[((55, 15), (42, 15))], fase=3.1416)
    cuerda(s, 24, 14, une=[((30, 21), (18, 22))])
    cuerda(s, 10, 14, une=[((14, 22), (5, 23))], fase=3.1416)
    s.cosas[-1]["une"] += [((38, 15), (36, 21))]                       # de U2 se cae al islote
    s.cosas[-1]["une"] += [((44, 23), (36, 21))]                       # de I2 se sube al islote
    espr(s, 60, 7, "abajo", 260, 0.0)                                  # del techo, entre U0 y U1
    espr(s, 53, 7, "abajo", 260, 1.6)                                  # entre U1 y U2
    espr(s, 63, 26, "arriba", 130, 0.8, dx=16)                         # del barro, entre las raíces
    espr(s, 46, 26, "arriba", 130, 2.4, dx=0)                          # del barro, entre I1 e I2
    espr(s, 20, 15, "abajo", 220, 1.2)                                 # final común, sobre el columpio
    s.cosa("pajaro", 57, 0, techo=3, props=[PAJARO])
    s.cosa("pajaro", 19, 0, techo=4, props=[PAJARO])
    s.salida("HaciaColumpios", "este", 83, 23, ruta("RaicesN06_Columpios"), (3, 24))
    s.salida("HaciaChimenea", "oeste", 0, 23, ruta("RaicesN08_Chimenea"), (33, 57))
    return s


# ───────────────────────────── RaicesN08_Chimenea ─────────────────────────────
# Vertical hacia arriba. Repisas alternadas (cada una el doble salto entero), un descanso con liana a mitad
# de camino y espinas retráctiles que cruzan la chimenea desde las dos paredes. Arriba, la salida oeste al
# Árbol hueco y un hueco en el techo con la raíz trepable hacia la superficie (Acto 2, pendiente).
def chimenea():
    s = Sala("RaicesN08_Chimenea", 36, 64, 58)
    s.aire(4, 2, 31, 61)
    s.aire(32, 54, 35, 57)                                             # boca este, abajo
    s.roca(24, 58, 35, 61)                                             # orilla de la entrada, piso 58
    isla(s, 15, 20, 54)                                                # A
    isla(s, 7, 11, 49)                                                 # B
    isla(s, 15, 21, 44)                                                # C
    isla(s, 24, 29, 39)                                                # D
    isla(s, 8, 20, 34, 3)                                              # descanso (no tapa el salto de C a D)
    s.roca(8, 33, 10, 33)                                              # lomo del descanso
    isla(s, 21, 24, 19)                                                # maraña de la liana
    isla(s, 16, 20, 24)                                                # G
    isla(s, 8, 12, 19)                                                 # H
    isla(s, 16, 22, 14)                                                # I
    s.aire(0, 5, 3, 8); s.roca(0, 9, 12, 10)                           # salida oeste, piso 9
    s.aire(18, 0, 21, 1)                                               # hueco del techo (raíz trepable, Acto 2)
    s.cosa("jugador", 33, 57)
    s.cosa("acido", 4, 60, nombre="Barro", hasta=23, hondo=2, props=BARRO)
    liana(s, 22, 21, 33, une=[((20, 33), (20, 23))], nombre="LianaDescanso")
    espr(s, 4, 46, "der", 320, 0.0, dx=-16)                            # entre B y C
    espr(s, 31, 36, "izq", 300, 1.2, dx=16)                            # entre D y el descanso
    espr(s, 4, 16, "der", 380, 2.0, dx=-16)                            # entre H e I
    s.cosa("murcielago", 26, 0, dormido=True, techo=41)
    s.cosa("pendiente", 19, 2, nombre="ConexionPendiente_Superficie")
    s.salida("HaciaEspinas", "este", 35, 57, ruta("RaicesN07_Espinas"), (2, 23))
    s.salida("HaciaArbolHueco", "oeste", 0, 8, ruta("RaicesN09_ArbolHueco"), (56, 8))
    return s


# ───────────────────────────── RaicesN09_ArbolHueco ─────────────────────────────
# Tres alturas dentro de un tronco hueco. Se entra alto por el este y se baja en zigzag entre dos arañas
# colgantes; al bajar se ve, en la pared este, el nicho de la ESPADA DE DIOS: un cofre detrás de una reja
# de raíces sin palanca (Acto 2). Se sale alto por el oeste trepando una liana desde el fondo.
def arbol_hueco():
    s = Sala("RaicesN09_ArbolHueco", 60, 36, 9)
    s.aire(1, 2, 58, 31)
    s.aire(59, 5, 59, 8); s.aire(0, 5, 0, 8)                           # bocas altas
    s.roca(52, 9, 59, 10)                                              # entrada este, piso 9
    s.roca(0, 9, 8, 10)                                                # salida oeste, piso 9
    isla(s, 44, 48, 14)                                                # D1
    isla(s, 36, 40, 19)                                                # D2
    isla(s, 44, 50, 24)                                                # D3
    isla(s, 36, 41, 28)                                                # D4: escalón para volver a subir
    s.roca(1, 31, 58, 33)                                              # fondo del tronco, piso 31
    s.roca(25, 30, 28, 30); s.roca(13, 30, 15, 30)                     # raíces en el fondo
    s.roca(51, 26, 58, 26); s.roca(55, 27, 58, 30)                     # nicho de la Espada de Dios (filas 27-30)
    s.aire(55, 27, 57, 30)
    s.cosa("jugador", 56, 8)
    s.cosa("reja", 54, 30, alto=4, id="raices_espada_dios", nombre="RaizEspadaDios")
    s.cosa("cofre", 56, 30, oro=300, nombre="CofreEspadaDios", dy=2, props=["SkinIndex = 2"])
    s.cosa("arana_colgante", 42, 0, techo=2, props=["DropLength = 330.0"])
    s.cosa("arana_colgante", 43, 0, techo=21, props=["DropLength = 200.0"], dx=-8)
    liana(s, 9, 2, 30, une=[((10, 30), (8, 8))], nombre="LianaSalida")
    s.salida("HaciaChimenea", "este", 59, 8, ruta("RaicesN08_Chimenea"), (2, 8))
    s.salida("HaciaRastro", "oeste", 0, 8, ruta("RaicesN10_Rastro"), (76, 5))
    return s


def neblinas(s, jefe, oeste, este):
    """Paredes de niebla en las dos bocas de una arena: (cx, fila parada) de cada una."""
    s.cosa("niebla_jefe", oeste[0], oeste[1], x_px=48, alto=5, jefe=jefe)
    s.cosa("niebla_jefe", este[0], este[1], x_px=este[0] * 32, alto=5, jefe=jefe)


# ───────────────────────────── RaicesN10_Rastro ─────────────────────────────
# Bajada en diagonal de los lobos: cuatro rellanos unidos por rampas 2:1, la hoguera en el segundo y dos
# lobos neutrales (gruñen y se apartan; si les pegás se vuelven contra vos). Abajo, un ESTANQUE que solo
# se cruza NADANDO: al otro lado, un cofre y la boca del túnel inundado (pendiente). Sin nado te hundís y
# volvés a salir por el escalón del oeste.
def rastro():
    s = Sala("RaicesN10_Rastro", 80, 32, 26)
    s.aire(0, 2, 79, 29)
    s.roca(66, 6, 79, 7)                                               # L1: llegada del Árbol hueco, piso 6
    s.roca(46, 9, 65, 10); s.rampa(60, 9, 3, True)                     # L2 (hoguera)
    s.roca(26, 12, 45, 13); s.rampa(40, 12, 3, True)                   # L3
    s.roca(6, 16, 25, 17); s.rampa(18, 16, 4, True)                    # L4
    s.roca(0, 21, 3, 29)                                               # escalón del oeste, piso 21 (salida)
    s.roca(4, 26, 13, 29)                                              # orilla del estanque, piso 26
    s.roca(14, 30, 60, 31)                                             # fondo del estanque
    s.roca(61, 26, 79, 29)                                             # orilla del cofre, piso 26
    s.roca(71, 2, 79, 3); s.roca(0, 2, 20, 4)                          # techo irregular
    s.cosa("jugador", 76, 5)
    s.cosa("hoguera", 52, 8)
    s.cosa("agua", 14, 0, techo=26, dy=-8, nombre="Estanque", props=["Width = 1504.0", "Height = 120.0"] + AGUA,
           sin_pie=[(x, y) for x in range(14, 61) for y in range(24, 30)])
    s.cosa("cofre", 66, 25, oro=400, nombre="CofreEstanque", dy=2, props=["SkinIndex = 2"])
    s.cosa("pendiente", 76, 25, nombre="ConexionPendiente_TunelNado")
    s.cosa("lobo_gris", 32, 11, props=["Neutral = true"])
    s.cosa("lobo_musgo", 12, 15, props=["Neutral = true"])
    s.salida("HaciaArbolHueco", "este", 79, 5, ruta("RaicesN09_ArbolHueco"), (2, 8))
    s.salida("HaciaAntesala", "oeste", 0, 20, ruta("RaicesN11_Antesala"), (52, 17))
    return s


# ───────────────────────────── RaicesN11_Antesala ─────────────────────────────
# Sala abovedada y en silencio antes de las arenas (huellas quemadas en las raíces). En el piso, una
# TRAMPILLA cerrada; la abre una placa que solo pisa la SOMBRA. Debajo, una bóveda con escalera y cofre.
def antesala():
    s = Sala("RaicesN11_Antesala", 56, 26, 20)
    s.aire(1, 3, 54, 19)
    s.aire(55, 14, 55, 17); s.aire(0, 16, 0, 19)                       # bocas
    s.roca(0, 20, 55, 25)                                              # piso, 20
    s.roca(44, 18, 55, 19)                                             # estrado del este, piso 18
    s.roca(7, 19, 10, 19); s.roca(29, 19, 31, 19)                      # raíces quemadas en el piso
    s.roca(1, 3, 8, 6); s.roca(47, 3, 54, 6); s.roca(9, 3, 14, 4); s.roca(41, 3, 46, 4)   # bóveda
    s.aire(20, 22, 34, 24)                                             # la bóveda de abajo
    s.aire(23, 20, 25, 21)                                             # boca de la trampilla
    s.cosa("jugador", 52, 17)
    s.cosa("trampilla", 24, 19, nombre="Trampilla",
           props=["RequiresLever = true", "Horizontal = true", "SlideDistance = 96.0", "Width = 96.0",
                  'PersistenceId = "raices_antesala_trampilla"'],
           bloquea=[(23, 20), (24, 20), (25, 20)])
    s.cosa("placa", 38, 19, nombre="PlacaSombra", reja="Trampilla")
    s.escalera(24, 20, 24)
    s.cosa("cofre", 31, 24, oro=800, nombre="CofreBoveda", dy=2, props=["SkinIndex = 2"])
    s.salida("HaciaRastro", "este", 55, 17, ruta("RaicesN10_Rastro"), (2, 20))
    s.salida("HaciaArena", "oeste", 0, 19, ruta("RaicesN12_Arena"), (46, 16))
    return s


# ───────────────────────────── RaicesN12_Arena ─────────────────────────────
# Primera arena (jefe PENDIENTE: se decide con el autor; propuesta "lo que asustó a los lobos").
# Cuenco: el centro hundido, dos repisas de raíz de un sentido y una maraña alta en el medio.
def arena():
    s = Sala("RaicesN12_Arena", 50, 26, 20)
    s.aire(1, 3, 48, 19)
    s.aire(0, 12, 0, 16); s.aire(49, 12, 49, 16)                       # bocas
    s.roca(0, 17, 5, 25); s.roca(44, 17, 49, 25)                       # repisas de las bocas, piso 17
    s.roca(6, 20, 43, 25)                                              # piso, 20
    s.aire(18, 20, 31, 20)                                             # centro hundido, piso 21
    s.tablon(10, 14, 15); s.tablon(35, 39, 15)
    isla(s, 18, 31, 10)
    s.cosa("jugador", 46, 16)
    s.cosa("jefe", 25, 20, nombre="JefeArena", id="raices_arena_jefe")
    neblinas(s, "JefeArena", (1, 16), (48, 16))
    s.salida("HaciaAntesala", "este", 49, 16, ruta("RaicesN11_Antesala"), (2, 19))
    s.salida("HaciaDescanso", "oeste", 0, 16, ruta("RaicesN13_Descanso"), (26, 11))
    return s


# ───────────────────────────── RaicesN13_Descanso ─────────────────────────────
# Respiro entre las dos arenas: una hoguera bajo raíces que cuelgan, hongos y nada más.
def descanso():
    s = Sala("RaicesN13_Descanso", 30, 16, 12)
    s.aire(1, 3, 28, 11)
    s.aire(0, 8, 0, 11); s.aire(29, 8, 29, 11)
    s.roca(0, 12, 29, 15)
    s.roca(11, 11, 18, 11)                                             # lomo de la hoguera
    s.roca(1, 3, 6, 5); s.roca(22, 3, 28, 4)
    s.cosa("jugador", 26, 11)
    s.cosa("hoguera", 15, 10)
    s.salida("HaciaArena", "este", 29, 11, ruta("RaicesN12_Arena"), (2, 16))
    s.salida("HaciaArenaLobo", "oeste", 0, 11, ruta("RaicesN14_ArenaLoboFuego"), (52, 20))
    return s


# ───────────────────────────── RaicesN14_ArenaLoboFuego ─────────────────────────────
# Arena del Lobo de Fuego (jefe PENDIENTE de diseño, con el autor). Raíces bajas para saltar, dos repisas a
# los lados y una alta y ancha en el centro: otra forma que la primera arena.
def arena_lobo():
    s = Sala("RaicesN14_ArenaLoboFuego", 56, 28, 21)
    s.aire(1, 3, 54, 20)
    s.aire(0, 17, 0, 20); s.aire(55, 17, 55, 20)
    s.roca(0, 21, 55, 27)
    s.roca(14, 20, 16, 20); s.roca(26, 20, 29, 20); s.roca(39, 20, 41, 20)   # raíces bajas
    s.roca(5, 20, 6, 20); s.roca(48, 20, 49, 20)
    isla(s, 8, 13, 16); isla(s, 42, 47, 16)                            # repisas laterales
    isla(s, 17, 38, 11)                                                # la alta del centro
    s.cosa("jugador", 52, 20)
    s.cosa("jefe", 28, 19, nombre="LoboFuego", id="raices_lobo_fuego")
    neblinas(s, "LoboFuego", (1, 20), (54, 20))
    s.salida("HaciaDescanso", "este", 55, 20, ruta("RaicesN13_Descanso"), (2, 11))
    s.salida("HaciaComunidad", "oeste", 0, 20, ruta("RaicesN15_Comunidad"), (72, 29))
    return s


# ───────────────────────────── RaicesN15_Comunidad ─────────────────────────────
# El santuario de los lobos. Loma con la hoguera, dos madrigueras en alto, la peña de la loba vieja (se
# sube por una liana) y lobos neutrales. La liana larga del oeste es el ATAJO a Raices1 (interactuar).
# Arriba, en el techo, la boca de InteriorArbol2 (pendiente): la subida a la cima de la secoya de Nix.
def comunidad():
    s = Sala("RaicesN15_Comunidad", 76, 36, 30)
    s.aire(1, 2, 74, 29)
    s.aire(75, 26, 75, 29)                                             # boca este
    s.roca(0, 30, 75, 35)                                              # piso, 30
    s.roca(30, 27, 45, 29); s.rampa(24, 30, 3, True); s.rampa(46, 30, 3, False)   # loma, piso 27
    s.roca(2, 20, 12, 22); s.roca(2, 14, 9, 15)                        # madriguera oeste, piso 20
    s.roca(14, 25, 17, 29)                                             # escalón oeste, piso 25
    s.roca(61, 20, 70, 22); s.roca(63, 14, 70, 15)                     # madriguera este, piso 20 (deja libre la columna del salto)
    s.roca(56, 25, 59, 29)                                             # escalón este, piso 25
    isla(s, 33, 42, 14, 3)                                             # peña de la loba vieja, piso 14
    s.roca(1, 2, 18, 4); s.roca(56, 2, 74, 4)                          # techo
    s.aire(36, 0, 40, 1)                                               # boca de InteriorArbol2 (pendiente)
    s.cosa("jugador", 72, 29)
    s.cosa("hoguera", 38, 26)
    liana(s, 44, 2, 26, une=[((44, 26), (42, 13))], nombre="LianaPena")
    liana(s, 21, 2, 29, nombre="LianaAtajo")
    s.cosa("atajo", 21, 29, props=['TargetScenePath = "res://scenes/world/Mapas/Raices1.tscn"', "TargetSpawnPosition = Vector2(680, 229)",
                                   "RequireInteract = true", "Width = 80.0", "Height = 100.0"])
    s.cosa("pendiente", 38, 13, nombre="LobaVieja")
    s.cosa("pendiente", 38, 1, nombre="ConexionPendiente_InteriorArbol2")
    s.cosa("lobo_gris", 28, 29, props=["Neutral = true"])
    s.cosa("lobo_musgo", 50, 29, props=["Neutral = true"])
    s.cosa("lobo_gris", 64, 19, props=["Neutral = true"])
    s.salida("HaciaArenaLobo", "este", 75, 29, ruta("RaicesN14_ArenaLoboFuego"), (2, 20))
    return s


SALAS = [enredo, pozo, cuna, pantano, columpios, espinas, chimenea, arbol_hueco,
         rastro, antesala, arena, descanso, arena_lobo, comunidad]
