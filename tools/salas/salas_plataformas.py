"""Cinco salas de plataformeo de interior de cueva (2026-12-23, pedido del autor: "5 salas sueltas para probar").
Aplican DisenoNiveles.md 6r (Celeste): una idea por sala = enseñar sin riesgo -> exigir -> giro -> premio opcional.
Todo el camino obligatorio sale con salto simple. No están conectadas al mundo: se encadenan 1-2-3-4-5-1.
usar: SALAS_MOD=salas_plataformas python exportar.py <dir> / verificar.py <dir>"""
from sala import Sala
import salas_esmeralda as E

CARPETA = "res://scenes/world/Mapas/Cueva1/Plataformas/"
ZONA = E.ZONA
FONDO_RUTA, FONDO_ALTO = E.FONDO_RUTA, E.FONDO_ALTO
RES_EXTRA = dict(E.RES_EXTRA)
ESCALERA_PROPS, ESCALERA_USA = E.ESCALERA_PROPS, E.ESCALERA_USA
COLOR_TAPA, COLOR_PIEDRA_SECRETO = E.COLOR_TAPA, E.COLOR_PIEDRA_SECRETO
EXTRA = dict(E.EXTRA)
EXTRA["quebradiza"] = ("PackedScene", E.R + "Rehusables/RaizQuebradiza.tscn", "RaizQuebradiza", 0, "Trampas")
EXTRA["trampolin"] = ("PackedScene", E.R + "Rehusables/Trampolin.tscn", "Trampolin", 0, "Objetos")
EXTRA["trampolin_raiz"] = ("PackedScene", E.R + "Rehusables/TrampolinRaiz.tscn", "TrampolinRaiz", 0, "Objetos")
EXTRA["hongo_tramp"] = ("PackedScene", E.R + "Rehusables/HongoTrampolin.tscn", "HongoTrampolin", 0, "Objetos")
EXTRA["hongo_movil"] = ("PackedScene", E.R + "Rehusables/HongoTrampolinMovil.tscn", "HongoTrampolinMovil", 0, "Objetos")
EXTRA["hoguera_medio"] = ("PackedScene", "res://scenes/world/SavePoint.tscn", "HogueraMedio", 6, ".")
EXTRA["espina"] = ("PackedScene", E.R + "Rehusables/ThornVine.tscn", "Espina", 0, "Trampas")
EXTRA["sombra"] = ("PackedScene", E.R + "Rehusables/SombraPerseguidora.tscn", "Sombra", 0, "Trampas")
# sala muy larga: el fondo pintado (1717 px) no alcanza con el parallax; se repite espejado a los dos lados
FONDO_EXTRA = {"CuevaSalto6_Sombra": ["texture_repeat = 3", "region_enabled = true", "region_rect = Rect2(-1717, 0, 5151, 916)"]}
N = ["CuevaSalto1_Quebradizas", "CuevaSalto2_Trampolines", "CuevaSalto3_RaizViajera", "CuevaSalto4_Pendulos", "CuevaSalto5_Vuelta"]


def ruta(n):
    return CARPETA + n + ".tscn"


def quebradiza(s, x0, fila, une=()):
    """3 celdas (96 px) desde x0, con la cara de arriba en el borde superior de `fila`."""
    c = x0 + 1
    s.cosa("quebradiza", c, fila - 1, une=[((c, fila - 1), p) for p in une])


def acido(s, x0, x1, fila, hondo, n=1):
    # daño bajo: son salas de probar, caerse cuesta segundos y no la vida
    s.cosa("acido", x0, fila, nombre=f"Acido{n}", hasta=x1, hondo=hondo, props=["Damage = 10"])


def trampolin(s, cx, cy, vel, une):
    s.cosa("trampolin", cx, cy, props=[f"BounceVelocity = {vel}.0", "Width = 56.0"], une_ida=[((cx, cy), p) for p in une])


def luces(s, *ps):
    for i, (x, y) in enumerate(ps):
        s.cosa("luz", x, y, nombre=f"LuzSala{i + 1}", props=E.LUZ)


def cofre(s, cx, cy, oro):
    s.cosa("cofre", cx, cy, oro=oro, nombre="CofreOpcional", dy=2, props=["SkinIndex = 2"])


# 1. "Las raíces se quiebran: no te quedes parado."
def quebradizas():
    s = Sala(N[0], 50, 20, 0)
    s.aire(0, 8, 6, 11); s.aire(7, 4, 42, 11); s.aire(43, 5, 49, 9)
    s.roca(39, 10, 49, 12)
    s.aire(9, 12, 15, 13)                                    # enseña: hoyo seco de 2, se sale saltando
    quebradiza(s, 11, 12, [(8, 11), (16, 11)])
    s.aire(20, 12, 38, 16)                                   # exige: tres seguidas sobre ácido, subiendo
    acido(s, 20, 38, 15, 2)
    quebradiza(s, 23, 12, [(19, 11)])
    quebradiza(s, 28, 11, [(24, 11)])
    quebradiza(s, 34, 10, [(29, 10), (39, 9), (31, 7)])
    s.tablon(29, 31, 8); cofre(s, 30, 7, 80)                 # opcional: volver hacia atrás desde la última
    s.cosa("jugador", 5, 11); s.cosa("hoguera", 3, 11)
    luces(s, (12, 11), (25, 9), (35, 8))
    s.salida("Atras", "oeste", 0, 11, ruta(N[4]), (52, 21))
    s.salida("Sigue", "este", 49, 9, ruta(N[1]), (5, 23))
    return s


# 2. "El trampolín te tira: elegí dónde y cuándo caer."
def trampolines():
    s = Sala(N[1], 50, 28, 0)
    s.aire(0, 20, 6, 23); s.aire(6, 11, 26, 23)
    s.aire(1, 14, 5, 16)                                     # nicho del cofre, del otro lado del primer trampolín
    s.roca(13, 18, 16, 23)
    s.aire(17, 4, 26, 23); s.aire(27, 1, 33, 11); s.aire(34, 1, 49, 5)
    trampolin(s, 10, 23, 700, [(13, 17), (5, 16)]); cofre(s, 2, 16, 80)
    acido(s, 17, 19, 22, 2); acido(s, 23, 26, 22, 2, 2)
    s.roca(20, 20, 22, 23); trampolin(s, 21, 19, 780, [(28, 11)])
    trampolin(s, 31, 11, 650, [(34, 5)])                     # giro: rebotá en el lugar hasta que la sierra se aleje
    s.cosa("sierra", 35, 5, nombre="SierraBorde", x_px=1168, y_px=184, props=["SawDiameter = 48.0", "TravelOffset = Vector2(128, 0)", "TravelSpeed = 80.0", "Damage = 10"])
    s.cosa("jugador", 5, 23); s.cosa("hoguera", 3, 23)
    luces(s, (10, 17), (4, 16), (21, 16), (30, 8), (37, 5))
    s.salida("Atras", "oeste", 0, 23, ruta(N[0]), (44, 9))
    s.salida("Sigue", "este", 49, 5, ruta(N[2]), (5, 13))
    return s


# 3. "La raíz sigue viaje: saltá lo que se te cruza y volvé a caerle encima."
def raiz_viajera():
    s = Sala(N[2], 62, 22, 0)
    s.aire(0, 10, 6, 13); s.aire(7, 5, 50, 13)
    s.aire(8, 14, 17, 15)                                    # enseña: viaje corto sobre un hoyo seco
    s.cosa("raiz", 9, 13, nombre="Raiz1", props=["PointBOffset = Vector2(224, 0)"], une=[((9, 13), (16, 13)), ((9, 13), (7, 13)), ((16, 13), (18, 13))])
    s.aire(22, 14, 39, 18); acido(s, 22, 39, 17, 2)          # exige: dos piedras cruzadas en el viaje largo
    s.cosa("raiz", 23, 13, nombre="Raiz2", props=["PointBOffset = Vector2(480, 0)"], une=[((23, 13), (38, 13)), ((38, 13), (38, 11)), ((38, 13), (40, 13)), ((23, 13), (21, 13))])
    s.roca(28, 13, 28, 13); s.roca(33, 13, 33, 13)
    s.tablon(37, 38, 12); s.tablon(33, 35, 10); cofre(s, 34, 9, 80)
    s.aire(45, 5, 50, 15)                                    # cierre: la raíz sube y del techo cae una estalactita
    s.aire(51, 3, 61, 7); s.aire(45, 3, 50, 5)
    s.cosa("raiz", 46, 13, nombre="Raiz3", props=["PointBOffset = Vector2(96, -192)"], une=[((46, 13), (51, 7)), ((46, 13), (44, 13))])
    s.cosa("estalactita", 48, 0, techo=3, dx=8, props=E.VERDE(1, 111), usa=["tx_estalactita1"])
    s.cosa("jugador", 5, 13); s.cosa("hoguera", 3, 13)
    luces(s, (12, 12), (25, 11), (31, 11), (37, 10), (48, 10))
    s.salida("Atras", "oeste", 0, 13, ruta(N[1]), (45, 5))
    s.salida("Sigue", "este", 61, 7, ruta(N[3]), (5, 12))
    return s


# 4. "Leé el péndulo antes de pisar: el puente no te deja esperar."
# Los saltos quedan siempre fuera del barrido (±4 celdas): saltando debajo de la bola no había ventana (medido).
def pendulos():
    s = Sala(N[3], 56, 19, 0)
    s.aire(0, 9, 5, 12); s.aire(6, 5, 48, 12); s.aire(49, 8, 55, 12)
    def pend(i, c, fase, ciclo=3.4):
        s.roca(c - 1, 5, c + 1, 6)                           # muñón del techo del que cuelga
        s.cosa("pendulo", c, 12, nombre=f"Pendulo{i}", x_px=c * 32 + 16, y_px=224,
               props=["ChainLength = 126.0", "BallDiameter = 48.0", "MaxAngleDegrees = 50.0", f"SwingPeriod = {ciclo}", f"StartPhase = {fase}", "Damage = 10"])
    s.aire(14, 13, 40, 16); acido(s, 14, 15, 15, 2); acido(s, 28, 40, 15, 2, 2)
    s.roca(16, 13, 27, 16); pend(1, 20, 0.0)                 # enseña: sobre piedra firme, con lugar para mirar a los dos lados
    for i, x0 in enumerate((30, 33, 36)):                    # exige: puente de tres raíces que se quiebran, se cruza corriendo
        une = [(x0 - 2, 12)] if i else [(27, 12)]
        quebradiza(s, x0, 13, une + ([(41, 12)] if i == 2 else []))
    pend(2, 34, 0.5, 4.2)
    s.tablon(47, 49, 11); s.tablon(43, 45, 9); cofre(s, 44, 8, 80)
    s.cosa("jugador", 5, 12); s.cosa("hoguera", 3, 12)
    luces(s, (11, 11), (20, 11), (26, 11), (34, 10), (44, 10))
    s.salida("Atras", "oeste", 0, 12, ruta(N[2]), (56, 7))
    s.salida("Sigue", "este", 55, 12, ruta(N[4]), (5, 21))
    return s


# 5. La mezcla, en forma de vuelta: la salida y el cofre se ven detrás de la reja al entrar.
def vuelta():
    s = Sala(N[4], 58, 26, 0)
    s.aire(0, 18, 57, 21)                                    # camino de abajo, piso 22, cortado por la reja
    s.cosa("reja", 15, 21, alto=4, id="cueva_salto5_reja", nombre="RejaVuelta")
    s.aire(8, 7, 12, 17)                                     # hueco del trampolín
    trampolin(s, 10, 21, 700, [(13, 14)])
    s.aire(13, 8, 52, 14)                                    # camino de arriba, piso 15
    s.aire(18, 15, 30, 16); acido(s, 18, 30, 16, 1)
    quebradiza(s, 20, 15, [(17, 14)]); quebradiza(s, 25, 14, [(21, 14), (31, 14)])
    s.aire(34, 15, 46, 16); acido(s, 34, 46, 16, 1, 2)
    s.cosa("raiz", 35, 14, nombre="Raiz1", props=["PointBOffset = Vector2(320, 0)"], une=[((35, 14), (45, 14)), ((33, 14), (35, 14)), ((45, 14), (47, 14))])
    s.roca(40, 14, 40, 14)
    s.aire(48, 8, 52, 21)                                    # caída detrás de la reja
    s.cosa("fin_reja", 50, 21, nombre="ZonaFinVuelta", ancho=6, alto=4, reja="RejaVuelta")
    cofre(s, 18, 21, 150)
    s.cosa("jugador", 5, 21); s.cosa("hoguera", 3, 21)
    luces(s, (10, 13), (18, 20), (24, 12), (33, 12), (42, 12), (50, 18))
    s.salida("Atras", "oeste", 0, 21, ruta(N[3]), (51, 12))
    s.salida("Sigue", "este", 57, 21, ruta(N[0]), (5, 11))
    return s


# 6. "Tu sombra repite tus rebotes: nunca dos veces en el mismo." (2026-12-24, versión muy difícil de la 2)
# Las medidas están en px relativos al piso de entrada: x del mundo, y hacia arriba negativa.
def sombra():
    s = Sala("CuevaSalto6_Sombra", 182, 37, 0)
    F0 = 32                                                  # fila del piso de entrada (y = 1024)
    s.aire(0, 28, 5, 31); s.aire(6, 16, 8, 31)
    s.aire(9, 16, 34, 34); acido(s, 9, 34, 33, 2)
    s.aire(35, 3, 39, 24)                                    # la piedra del medio (piso fila 25) y, arriba, la repisa del cofre
    s.aire(40, 3, 57, 29); acido(s, 40, 57, 28, 2, 2)
    s.aire(58, 3, 67, 10)                                    # descanso con hoguera, piso fila 11

    def tr(nom, x, filas, une, movil=None, **kw):            # movil = (dx, dy, velocidad[, demora])
        cx = x // 32
        if movil:
            kw["props"] = [f"PointBOffset = Vector2({movil[0]}, {movil[1]})", f"Speed = {movil[2]}.0"] + ([f"StartOffset = {movil[3]}"] if len(movil) > 3 else [])
        s.cosa("hongo_movil" if movil else "hongo_tramp", cx, F0 - filas - 1, nombre=nom, dx=x - cx * 32 - 16, une_ida=[((cx, F0 - filas - 1), p) for p in une], **kw)
        return (cx, F0 - filas - 1)

    def espina(nom, x, y0, y1):                              # vertical, de y0 a y1
        cx, fy = x // 32, (1024 + y0) // 32
        s.cosa("espina", cx, fy - 1, nombre=nom, dx=x - cx * 32 - 16,
               props=["rotation = 1.5708", f"ShapePoints = PackedVector2Array({y0 % 32}, 0, {y0 % 32 + y1 - y0}, 0)", "VineScale = 0.1", "InstantKill = false", "Damage = 10"])

    # primera mitad: dos limpios, ventana de espinas en lo alto del arco, péndulo
    tr("T1", 376, 0, [(17, 29)]); tr("T2", 568, 2, [(23, 27)]); tr("T3", 760, 4, [(29, 25)]); tr("T4", 952, 6, [(35, 24)])
    espina("Espina1Alta", 664, -512, -384); espina("Espina1Baja", 664, -238, 32)
    s.roca(25, 16, 27, 16)
    s.cosa("pendulo", 26, 24, nombre="Pendulo", x_px=856, y_px=544,
           props=["ChainLength = 126.0", "BallDiameter = 48.0", "MaxAngleDegrees = 50.0", "SwingPeriod = 2.6", "Damage = 10"])
    # segunda mitad: el que se mueve, zigzag hacia arriba (te cruzás con la sombra) y ventana angosta
    tr("T5Movil", 1376, 6, [(53, 22)], movil=(160, 0, 100))
    tr("T6", 1680, 9, [(47, 17)]); tr("T7", 1520, 14, [(53, 13), (42, 14)]); tr("T8", 1712, 18, [(58, 10)])
    espina("Espina2Alta", 1790, -928, -896); espina("Espina2Baja", 1790, -760, -576)
    tr("T9Cofre", 1376, 17, [(39, 12)])
    s.tablon(36, 39, 13); cofre(s, 37, 12, 200)

    def sierra(nom, x, y0, y1, vel, inicio=0.0):             # sierra que sube y baja; y del mundo
        s.cosa("sierra", x // 32, 0, nombre=nom, x_px=x, y_px=y0,
               props=["SawDiameter = 48.0", f"TravelOffset = Vector2(0, {y1 - y0})", f"TravelSpeed = {vel}.0", f"StartProgress = {inicio}", "Damage = 10"])

    s.cosa("hoguera_medio", 63, 10)
    # 3. sierras que suben y bajan justo por donde pasa el arco
    s.aire(68, 3, 92, 19); acido(s, 68, 92, 18, 2, 3)
    s.aire(93, 3, 97, 13)                                    # piedra, piso fila 14
    tr("T10", 2272, 18, [(76, 13)]); tr("T11", 2456, 18, [(82, 13)]); tr("T12", 2640, 18, [(88, 13)]); tr("T13", 2824, 18, [(93, 13)])
    sierra("Sierra1", 2364, 112, 300, 130); sierra("Sierra2", 2548, 112, 300, 130, 0.5); sierra("Sierra3", 2732, 112, 300, 130, 0.9)
    # 4. la bajada: se cae más de lo que se sube; espina que obliga a esperar la caída, y un hongo que se mueve
    s.aire(98, 3, 122, 34); acido(s, 98, 122, 33, 2, 4)
    s.aire(123, 20, 127, 30)                                 # piedra, piso fila 31
    tr("T14", 3256, 14, [(109, 23)]); tr("T15", 3496, 8, [(117, 28)]); tr("T16Movil", 3700, 3, [(123, 30)], movil=(120, 0, 70))
    espina("Espina3", 3400, -928, -648)
    # 5. la chimenea: zigzag cruzándose con la sombra, con una sierra que la recorre entera por el medio
    s.aire(128, 6, 139, 34); acido(s, 128, 139, 33, 2, 5)
    s.aire(140, 6, 145, 13)                                  # piedra, piso fila 14
    tr("T17", 4192, 3, [(136, 24)]); tr("T18", 4368, 7, [(131, 20)]); tr("T19", 4192, 11, [(136, 16)]); tr("T20", 4368, 15, [(140, 13)])
    sierra("SierraChimenea", 4280, 260, 860, 170)
    # 6. el final: dos hongos que se mueven a destiempo y la ventana angosta
    s.aire(146, 3, 171, 20); acido(s, 146, 171, 19, 2, 6)
    s.aire(172, 3, 181, 10)                                  # llegada, piso fila 11
    tr("T21Movil", 4784, 16, [(160, 15)], movil=(120, 0, 80)); tr("T22Movil", 5044, 16, [(167, 13)], movil=(120, 0, 80, 1.5)); tr("T23", 5344, 18, [(172, 10)])
    espina("Espina4Alta", 5430, -928, -896); espina("Espina4Baja", 5430, -748, -540)
    s.cosa("hoguera_medio", 176, 10, nombre="HogueraFinal")
    # la sombra vive en zonas que dejan afuera las piedras y los pisos: ahí se descansa, y al caer arranca de cero
    # en la chimenea va 1,4 s atrás: con 1,15 te cruzaba siempre a la misma altura y no había forma de pasar (medido)
    # modulate 0: esconde el rectángulo violeta de la zona; la sombra es top_level y se sigue viendo
    for i, (x0, x1) in enumerate(((304, 1094), (1304, 1848), (2200, 2952), (3160, 3912), (4120, 4456), (4696, 5480))):
        s.cosa("sombra", x0 // 32, 2, nombre=f"Sombra{i + 1}", dx=x0 % 32 - 16,
               props=[f"Size = Vector2({x1 - x0}, 1060)", f"Delay = {1.4 if i == 4 else 1.15}", "Damage = 10", "HitRadius = 30.0", "modulate = Color(1, 1, 1, 0)",
                      "GlowColor = Color(1.5, 0.8, 2.6, 1)", "ShadowTint = Color(0.5, 0.25, 0.85, 1)"])
    s.cosa("jugador", 5, 31); s.cosa("hoguera", 3, 31)
    luces(s, (11, 28), (17, 24), (23, 22), (31, 21), (37, 22), (45, 23), (52, 19), (47, 13), (53, 9), (38, 9), (62, 9),
          (74, 10), (83, 10), (95, 11), (102, 15), (109, 20), (117, 25), (125, 28), (133, 26), (133, 18), (133, 11), (143, 11), (151, 12), (160, 12), (168, 10), (176, 9))
    s.salida("Atras", "oeste", 0, 31, ruta(N[1]), (44, 5))
    s.salida("Sigue", "este", 181, 10, ruta("CuevaSalto7_Galeria"), (3, 17))
    return s


# 7. La galería del jefe (pendiente). Sala aparte: la niebla de los jefes se cierra al cargar la escena.
def galeria():
    s = Sala("CuevaSalto7_Galeria", 58, 22, 0)
    s.aire(0, 13, 7, 17)                                     # túnel de entrada, piso fila 18
    s.aire(8, 3, 49, 17)                                     # la galería: 42 celdas de piso plano
    s.roca(8, 3, 12, 7); s.roca(13, 3, 16, 5); s.roca(17, 3, 20, 3)          # bóveda: el techo sube hacia el centro
    s.roca(45, 3, 49, 7); s.roca(41, 3, 44, 5); s.roca(37, 3, 40, 3)
    s.tablon(13, 17, 15); s.tablon(40, 44, 15); s.tablon(25, 32, 13)         # repisas para esquivar por arriba
    s.tablon(20, 22, 14); s.tablon(35, 37, 14)
    s.aire(50, 13, 57, 17)                                   # túnel de salida
    s.cosa("jugador", 3, 17)
    luces(s, (5, 16), (12, 13), (20, 12), (28, 9), (37, 12), (45, 13), (53, 16))
    s.salida("Atras", "oeste", 0, 17, ruta("CuevaSalto6_Sombra"), (178, 10))
    s.salida("Sigue", "este", 57, 17, ruta(N[2]), (5, 13))
    return s


SALAS = [quebradizas, trampolines, raiz_viajera, pendulos, vuelta, sombra, galeria]
