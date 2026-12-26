"""El desierto entre CaminoDesierto1 y la Pirámide (2026-12-22): Linde, Oasis (hub), Cañón, Tormenta y Escalinata.
Se visten con KIT=desierto (piezas de PixelLab) y vestir_desierto.py pone fondo, losas y decoración.

Kit de este tramo: doble salto y guantes (después de Ullatorp). Caer a la arena lastima y te devuelve al
último piso firme (PozaArena); las arenas movedizas sí matan si te quedás.

usar: SALAS_MOD=salas_desierto DOBLE=1 py verificar.py <dir>
      SALAS_MOD=salas_desierto py exportar.py <dir>  &&  py vestir_desierto.py <dir>"""
from sala import Sala

CARPETA = "res://scenes/world/Mapas/Desierto/"
ZONA = "CAMINO DEL DESIERTO"
FONDO = "cueva"  # el fondo lo pone vestir_desierto.py
AIRE = "Color(0.98, 0.89, 0.71, 1)"
OSCURIDAD = "Color(1, 1, 1, 1)"
R = "res://scenes/world/"
RES_EXTRA = {"acido": ("PackedScene", R + "Rehusables/PozaArena.tscn"),
             "muro": ("PackedScene", R + "Rehusables/MuroCargadoDesierto.tscn"),
             "tx_reja_zona": ("Texture2D", "res://assets/sprites/deco/DesiertoKit/RejaDesierto.png")}
EXTRA = {
    "movediza": ("PackedScene", R + "Rehusables/ArenasMovedizas.tscn", "ArenasMovedizas", 0, "Trampas"),
    "hundible": ("PackedScene", R + "Rehusables/RaizHundible.tscn", "LosaHundible", 0, "Objetos"),
    "movil": ("PackedScene", R + "Rehusables/MovingPlatform.tscn", "PlataformaMovil", 0, "Objetos"),
    "termica": ("PackedScene", R + "Rehusables/CorrienteAire.tscn", "CorrienteTermica", 0, "Objetos"),
    "rafaga": ("PackedScene", R + "Rehusables/Rafaga.tscn", "Rafaga", 0, "Trampas"),
    "cascada": ("PackedScene", R + "Rehusables/CascadaDeArena.tscn", "CascadaDeArena", 0, "Trampas"),
    "roca": ("PackedScene", R + "Rehusables/RocaRodante.tscn", "RocaRodante", 44, "Trampas"),
    "escorpion": ("PackedScene", R + "Enemigos/Escorpion.tscn", "Escorpion", 30, "Enemigos"),
    "bicho": ("PackedScene", R + "Enemigos/BichoArena.tscn", "BichoArena", 30, "Enemigos"),
    "buitre": ("PackedScene", R + "Enemigos/Buitre.tscn", "Buitre", 0, "Enemigos"),
    "cactus": ("PackedScene", R + "Enemigos/BeduinoCactus.tscn", "BeduinoCactus", 40, "Enemigos"),
    "vidrio": ("PackedScene", R + "Enemigos/BeduinoVidrio.tscn", "BeduinoVidrio", 40, "Enemigos"),
    "camello": ("PackedScene", R + "Enemigos/JineteCamello.tscn", "JineteCamello", 56, "Enemigos"),
}
ARENA = "SandColor = Color(0.86, 0.66, 0.36, 1)"
LOSA = "RootColor = Color(0, 0, 0, 0)"  # el dibujo lo pone vestir_desierto.py


def ruta(n):
    return CARPETA + n + ".tscn"


def nueva(nombre, W, H, r0, piramide):
    s = Sala(nombre, W, H, r0)
    s.aire(0, 0, W - 1, H - 1)
    s.losas, s.deco = [], []          # losas: (x0, x1, fila) que se rompen al pisarlas y vuelven
    s.piramide = piramide             # escala de la Pirámide en el horizonte: crece sala a sala
    return s


def losa(s, x0, x1, fila):
    s.tablon(x0, x1, fila)
    s.losas.append((x0, x1, fila))


def movediza(s, x0, x1, fila):
    """Pozo de arenas movedizas de 3 filas; se camina por arriba, si te quedás te traga."""
    s.aire(x0, fila, x1, fila + 2)
    s.cosa("movediza", x0, 0, techo=fila, dx=-16, props=[f"Width = {(x1 - x0 + 1) * 32}.0", "Depth = 96.0", ARENA])


# ── 01 Linde: "la arena no es piso". Abajo, una arena movediza corta para aprender, losas que se hunden sobre
# un pozo y una movediza larga con un bicho esperando en la otra orilla. Arriba, el camino de rocas: evita la
# arena a cambio de saltos y un buitre, y tiene un cofre. Sobre la salida, un nicho con MURO CARGADO: se ve
# ahora y se abre apenas Ovre te da el cargado.
def linde():
    s = nueva("Desierto01_Linde", 90, 26, 20, 0.12)
    s.roca(0, 20, 13, 25); s.roca(14, 19, 33, 25)
    movediza(s, 20, 25, 19)
    s.cosa("acido", 34, 23, nombre="ArenaProfunda", hasta=44, hondo=3)
    for i, cx in enumerate((37, 41), 1):
        s.cosa("hundible", cx, 18, dx=16, nombre=f"LosaHundible{i}", props=["Width = 90.0", LOSA])
    s.cosas[-1]["une"] = [((33, 18), (45, 16))]
    s.roca(45, 17, 56, 25)
    s.rampa(57, 20, 3, False); s.roca(57, 20, 89, 25)
    movediza(s, 69, 76, 20)
    s.tablon(15, 18, 15); s.roca(22, 12, 30, 13); s.tablon(35, 38, 12); s.tablon(42, 44, 11); s.roca(48, 10, 54, 11)
    s.tablon(71, 74, 16)
    s.roca(77, 13, 89, 14); s.roca(80, 5, 89, 7); s.roca(88, 8, 89, 12)
    s.cosa("jugador", 6, 19)
    s.cosa("muro", 81, 12, nombre="MuroNicho")
    s.cosa("cofre", 86, 12, oro=300, nombre="CofreNicho", dy=2, props=["SkinIndex = 2"])
    s.cosa("cofre", 52, 9, oro=120, nombre="CofreAlto", dy=2)
    s.cosa("escorpion", 52, 16); s.cosa("bicho", 80, 19); s.cosa("buitre", 40, 7)
    s.deco = [("palma", 4, 19), ("mata", 11, 19), ("piedra", 68, 19), ("seca", 86, 19)]
    s.salida("HaciaBosque", "oeste", 0, 19, R + "Mapas/CaminoDesierto1.tscn", mundo=(1540, 229))
    s.salida("HaciaOasis", "este", 89, 19, ruta("Desierto02_Oasis"), (5, 19))
    return s


# ── 02 Oasis: el hub, sin enemigos, con la hoguera. La cornisa del este tiene una REJA que se ve desde abajo;
# la palanca está del otro lado y se llega volviendo desde la Tormenta. Mirador al oeste con cofre chico.
# Lugar marcado para la choza de Ovre.
def oasis():
    s = nueva("Desierto02_Oasis", 60, 28, 22, 0.2)
    s.roca(0, 20, 9, 27); s.rampa(10, 22, 2, False); s.roca(10, 22, 59, 27)
    s.tablon(9, 12, 15); s.roca(15, 12, 22, 13)
    s.tablon(32, 35, 17); s.tablon(37, 39, 14)
    s.roca(41, 10, 59, 11); s.roca(45, 0, 49, 5)
    s.cosa("jugador", 18, 21); s.cosa("hoguera", 23, 21)
    s.cosa("cofre", 18, 11, oro=80, nombre="CofreMirador", dy=2)
    s.cosa("reja", 47, 9, alto=4, id="desierto_atajo_oasis", nombre="RejaAtajo")
    s.cosa("palanca", 53, 9, nombre="PalancaAtajo", reja="RejaAtajo")
    s.cosa("pendiente", 45, 21, nombre="ConexionPendiente_ChozaDeOvre")
    s.deco = [("palma2", 19, 21), ("palma", 27, 21), ("palma", 36, 21), ("bloques2", 48, 21), ("mata", 56, 21), ("piedra2", 8, 19), ("seca", 17, 11)]
    s.salida("HaciaLinde", "oeste", 0, 19, ruta("Desierto01_Linde"), (84, 19))
    s.salida("HaciaCanon", "este", 59, 21, ruta("Desierto03_Canon"), (5, 21))
    s.salida("HaciaCanonAlto", "este", 59, 9, ruta("Desierto03_Canon"), (5, 9))
    return s


# ── 03 Cañón: vertical. La ida baja por pilares y una plataforma móvil hasta el fondo y sube por una corriente
# térmica pegada a la pared este. En la pared oeste, abajo, una cueva con cofre para el que mira hacia atrás.
# Arriba, sobre el vacío, el camino de vuelta (este -> oeste): losas que se rompen. Desde abajo no se llega.
def canon():
    s = nueva("Desierto03_Canon", 80, 46, 14, 0.3)
    s.roca(0, 22, 13, 45); s.roca(0, 10, 11, 12)
    s.tablon(16, 19, 25)
    s.roca(22, 28, 26, 45)
    s.cosa("movil", 29, 27, nombre="PlataformaMovil", ajuste_y=8, props=["PointBOffset = Vector2(192, 0)", "Speed = 70.0", "WaitTimeAtPoints = 0.6"],
           une=[((26, 27), (39, 30))])
    s.roca(39, 31, 44, 45); s.roca(47, 36, 55, 45); s.roca(56, 24, 79, 45)
    s.cosa("termica", 52, 35, props=["Width = 96.0", "Height = 430.0", "NeonColor = Color(1, 0.86, 0.55, 1)"], une=[((52, 35), (56, 23))])
    s.roca(14, 37, 19, 45); s.aire(5, 33, 13, 36); s.tablon(17, 20, 32)
    s.cosa("cofre", 7, 36, oro=200, nombre="CofreCueva", dy=2)
    s.cosa("acido", 20, 43, nombre="FondoDeArena1", hasta=21, hondo=3)
    s.cosa("acido", 27, 43, nombre="FondoDeArena2", hasta=38, hondo=3)
    s.cosa("acido", 45, 43, nombre="FondoDeArena3", hasta=46, hondo=3)
    s.roca(66, 8, 79, 10); s.roca(56, 9, 61, 10); losa(s, 48, 51, 10); s.roca(37, 10, 43, 12)
    losa(s, 29, 32, 10); s.tablon(22, 25, 9); s.tablon(15, 18, 10)
    s.cosa("jugador", 6, 21)
    s.cosa("bicho", 42, 30); s.cosa("escorpion", 68, 23); s.cosa("buitre", 33, 21); s.cosa("buitre", 58, 16)
    s.deco = [("piedra", 12, 21), ("mata", 16, 36), ("bloques", 50, 35), ("seca", 66, 7)]
    s.salida("HaciaOasis", "oeste", 0, 21, ruta("Desierto02_Oasis"), (54, 21))
    s.salida("HaciaOasisAlto", "oeste", 0, 9, ruta("Desierto02_Oasis"), (55, 9))
    s.salida("HaciaTormenta", "este", 79, 23, ruta("Desierto04_Tormenta"), (5, 23))
    s.salida("HaciaTormentaAlta", "este", 79, 7, ruta("Desierto04_Tormenta"), (5, 7))
    return s


# ── 04 Tormenta: viento en contra. Abajo se cruza el pozo entre ráfaga y ráfaga, las ruinas dan reparo (con un
# beduino que tira espinas) y dos cascadas de arena alternadas tapan el segundo pozo. Pasado eso, se trepa al
# dintel y el MISMO viento te empuja a favor por el camino alto: vuelta al Cañón y a la palanca del Oasis.
def tormenta():
    s = nueva("Desierto04_Tormenta", 96, 34, 24, 0.42)
    s.roca(0, 24, 14, 33)
    s.roca(18, 23, 21, 33); s.roca(25, 22, 29, 33); s.roca(34, 24, 37, 33)
    s.roca(41, 22, 60, 33)
    s.tablon(64, 66, 22); s.tablon(69, 71, 21)
    s.roca(75, 20, 95, 33)
    for i, (a, b) in enumerate(((15, 17), (22, 24), (30, 33), (38, 40), (61, 74)), 1):
        s.cosa("acido", a, 30, nombre=f"ArenaProfunda{i}", hasta=b, hondo=4)
    s.cosa("rafaga", 14, 0, techo=13, nombre="VientoBajo", props=["Size = Vector2(864, 700)", "Direction = -1", "Strength = 170.0", "CalmTime = 2.2", "GustTime = 1.4", "WindColor = Color(1, 0.86, 0.6, 1)"])
    s.cosa("rafaga", 17, 0, techo=1, nombre="VientoAlto", props=["Size = Vector2(1344, 300)", "Direction = -1", "Strength = 120.0", "CalmTime = 2.2", "GustTime = 1.4", "WindColor = Color(1, 0.86, 0.6, 1)"])
    s.roca(59, 10, 76, 12)
    s.cosa("cascada", 62, 0, techo=13, dx=16, props=["Width = 56.0", "Height = 560.0"])
    s.cosa("cascada", 67, 0, techo=13, dx=16, props=["Width = 56.0", "Height = 560.0", "StartOffset = 2.5"])
    s.tablon(83, 87, 16); s.tablon(78, 81, 13)
    s.roca(46, 10, 53, 11); losa(s, 37, 41, 10); s.roca(28, 9, 33, 10); losa(s, 21, 24, 8); s.roca(0, 8, 16, 9)
    s.cosa("jugador", 6, 23)
    s.cosa("vidrio", 78, 19); s.cosa("bicho", 46, 21); s.cosa("buitre", 50, 5)
    s.deco = [("bloques", 44, 21), ("bloques2", 57, 21), ("mata", 11, 23), ("piedra", 27, 21), ("seca", 78, 19)]
    s.salida("HaciaCanon", "oeste", 0, 23, ruta("Desierto03_Canon"), (74, 23))
    s.salida("HaciaCanonAlto", "oeste", 0, 7, ruta("Desierto03_Canon"), (74, 7))
    s.salida("HaciaEscalinata", "este", 95, 19, ruta("Desierto05_Escalinata"), (5, 28))
    return s


# ── 05 Escalinata: la subida a la Pirámide. Rocas que ruedan por la rampa (se rompen en el escalón de la
# entrada; repisas para dejarlas pasar), un pozo con losas que se rompen y, debajo, una cripta con cofre para
# el que se anima a bajar. Arriba, llano y un jinete de camello que cuida la puerta.
def escalinata():
    s = nueva("Desierto05_Escalinata", 94, 40, 29, 0.62)
    s.roca(0, 29, 9, 39); s.roca(10, 30, 47, 39)
    s.rampa(12, 30, 5); s.roca(22, 25, 47, 39)
    s.rampa(28, 25, 5); s.roca(38, 20, 47, 39)
    s.tablon(22, 25, 21); s.tablon(15, 17, 23); s.tablon(36, 39, 16)
    s.roca(48, 16, 60, 39)
    losa(s, 63, 65, 16); losa(s, 68, 70, 15)
    s.roca(73, 14, 93, 39)
    s.roca(61, 27, 64, 39); s.aire(52, 23, 60, 26); s.tablon(66, 68, 23); s.tablon(70, 71, 19)
    s.cosa("acido", 65, 36, nombre="ArenaProfunda", hasta=72, hondo=4)
    s.cosa("cofre", 54, 26, oro=250, nombre="CofreCripta", dy=2, props=["SkinIndex = 2"])
    s.cosa("roca", 45, 19, props=["Direction = -1", "Speed = 230.0", "RespawnDelay = 2.6", "InstantKill = false", "Damage = 40"])
    s.cosa("jugador", 5, 28)
    s.cosa("escorpion", 58, 26); s.cosa("vidrio", 54, 15); s.cosa("camello", 77, 13)
    s.deco = [("bloques", 50, 15), ("bloques2", 80, 13), ("mata", 58, 15), ("piedra2", 86, 13), ("palma", 3, 28)]
    s.salida("HaciaTormenta", "oeste", 0, 28, ruta("Desierto04_Tormenta"), (90, 19))
    s.salida("HaciaPiramide", "este", 93, 13, R + "Mapas/CaminoDesierto.tscn", mundo=(360, 228))
    return s


SALAS = [linde, oasis, canon, tormenta, escalinata]
