"""The three key branches before the spider boss (Cueva7 hatch), two rooms each.
Roja = west of Cueva7, Verde = east (ends at the Árbol), Violeta = up through Cueva7's ceiling (Árbol enters it)."""
from sala import Sala

CARPETA = "res://scenes/world/Mapas/Cueva1/Llaves/"
ZONA = ""
CUEVA7 = "res://scenes/world/Mapas/Cueva1/InteriorCueva7Esmeralda.tscn"
# Arte de la cueva esmeralda (2026-12-16): fondo, escalera de raíces, estalactitas verdes y los colores
# de las tapas, los mismos que las InteriorCueva*Esmeralda. Se visten con KIT=cueva vestir_sala.py.
from salas_esmeralda import EXTRA as _EXTRA_ESM, LUZ
from salas_esmeralda import (FONDO_RUTA, FONDO_ALTO, RES_EXTRA, ESCALERA_PROPS, ESCALERA_USA,
                             COLOR_TAPA, COLOR_PIEDRA_SECRETO)
ARBOL = "res://scenes/world/Mapas/Arbol1/InteriorArbolBosqueLobos2_7.tscn"


def ruta(n):
    return CARPETA + n + ".tscn"


def trinchera(s, x, fila_piso, hondo=2, ancho=3):
    """Trench in a corridor floor: duck in it and a lateral cube slides over you."""
    s.aire(x, fila_piso, x + ancho - 1, fila_piso + hondo - 1)


# ═════════════════════════════ ROJA ═════════════════════════════
# R1: the cube gallery. A low corridor swept by a cube (hide in the trenches), a high corridor with
# bandits as the other way round, and under both a shortcut tunnel back from R2 behind a gate.
EXTRA = {"luz": _EXTRA_ESM["luz"]}  # cave light for spots the deco leaves dark

def roja_galeria():
    s = Sala("LlaveRoja1_Galeria", 84, 34, 20)
    s.aire(72, 13, 83, 19); s.aire(77, 8, 83, 12)          # east chamber (entry from the crossing)
    s.roca(80, 18, 83, 19)                                   # step
    s.tablon(74, 77, 16); s.tablon(78, 81, 14)               # climb to the high corridor
    s.piso(12, 76, 12, 8)                                    # high corridor, floor 12
    s.roca(30, 11, 33, 11); s.roca(44, 11, 47, 11)           # mounds
    s.roca(56, 8, 62, 8)                                     # ceiling drop
    s.roca(20, 11, 21, 11); s.roca(64, 11, 66, 11)           # more mounds
    s.piso(12, 71, 21, 17)                                   # low corridor, floor 21 (one step under the chamber)
    for x in (22, 34, 48, 60):
        trinchera(s, x, 21)
    s.aire(2, 8, 11, 20)                                     # west chamber: both corridors meet
    s.aire(0, 17, 1, 20)                                     # mouth to the well (HaciaPozo)
    s.tablon(6, 8, 19); s.tablon(2, 4, 17)                   # logs, not rock: walkable through toward the well
    s.tablon(6, 10, 15); s.tablon(2, 5, 13); s.tablon(8, 11, 12)
    # shortcut tunnel (from R2's drop) with the gate and the ladder up to the chamber
    s.piso(1, 76, 27, 24)
    for x in (30, 54):
        trinchera(s, x, 27)
    s.aire(1, 22, 6, 26)                                     # pocket behind the charged wall
    # landing from R2's crack: a corridor one level down that comes in from the west edge,
    # with a short ladder up into the tunnel (same side and depth as R2's tunnel)
    s.aire(0, 29, 12, 31); s.aire(11, 27, 11, 28); s.escalera(11, 27, 31)
    s.roca(16, 26, 17, 26)                                   # rubble in the tunnel (stops the cube)
    s.aire(13, 23, 20, 23)                                   # headroom over the rubble: the body is exactly 2 cells
    s.aire(74, 20, 76, 23); s.tablon(74, 76, 20); s.escalera(75, 19, 26)
    s.cosa("jugador", 81, 17)
    s.cosa("hoguera", 77, 19)
    s.cosa("cubo", 40, 20, modo="lateral")                   # sweeps the low corridor
    s.cosa("cubo", 42, 26, modo="lateral")                   # sweeps the shortcut tunnel
    s.cosa("reja", 72, 26, alto=3, id="llave_roja_reja_atajo", nombre="RejaAtajo")
    s.cosa("palanca", 68, 26, nombre="PalancaAtajo", reja="RejaAtajo")
    s.llegadas = [(2, 31)]                                   # walked in from R2's crack tunnel
    s.cosa("muro", 7, 26, nombre="MuroGrieta")              # optional: charged attack
    s.cosa("cofre", 3, 26, oro=200, nombre="CofreGrieta", props=["SkinIndex = 2"])
    s.cosa("bandido4", 40, 11); s.cosa("murcielago", 60, 10); s.cosa("murcielago", 78, 15)
    s.cosa("arana", 16, 20)
    s.salida("HaciaCruce", "este", 83, 17, CUEVA7, mundo=(80, 568))
    s.salida("HaciaPozo", "oeste", 0, 20, ruta("LlaveRoja2_Pozo"), (68, 24))
    s.salida("HaciaTunelPozo", "oeste", 0, 31, ruta("LlaveRoja2_Pozo"), (69, 34))  # back into R2's crack tunnel
    return s


# R2: the key well. A climb west on varied pieces while cubes drop from the ceiling; the key shelf
# drops through a crack into R1's shortcut tunnel. Optional: a Shadow plate opens a vault under the floor.
def roja_pozo():
    s = Sala("LlaveRoja2_Pozo", 72, 37, 25)
    s.piso(60, 71, 25, 20)                                   # entry corridor
    s.aire(6, 4, 59, 24)                                     # the well
    s.piso(22, 43, 27, 25)                                   # dip in the floor
    s.roca(56, 23, 59, 24)                                   # mound by the entry
    s.roca(48, 21, 53, 21)                                   # A
    s.tablon(39, 44, 19)                                     # B (cube drops on it)
    s.roca(30, 17, 35, 17)                                   # C
    s.roca(21, 15, 26, 24)                                   # D: pillar from the floor (cube drops on it)
    s.tablon(12, 17, 13)                                     # E
    s.escalera(18, 13, 24)                                   # vine out of the pit between the wall and pillar D
    s.aire(1, 5, 8, 10); s.roca(3, 11, 8, 11)                # F: key shelf
    s.aire(1, 11, 2, 34)                                     # crack down...
    s.aire(3, 32, 71, 34)                                    # ...into a tunnel that runs east, under the well, to R1
    s.roca(6, 5, 8, 7)                                       # overhang over the shelf
    # vault under the entry, behind a gate the Shadow opens
    s.aire(44, 25, 48, 27)                                   # one step down so the tunnel under the entry has headroom
    s.tablon(45, 47, 26)                                    # step back up to the entry: 3 cells is out of a plain jump
    s.aire(49, 26, 58, 29); s.roca(49, 29, 50, 29)
    s.cosa("jugador", 68, 24)
    s.cosa("cubo", 41, 9, modo="vertical", en_piso=False)
    s.cosa("cubo", 23, 6, modo="vertical", en_piso=False)
    s.cosa("cubo", 8, 24, modo="lateral")
    s.cosa("llave", 5, 10, item="llave_sello_rojo", nombre="LlaveRoja")
    s.cosa("reja", 49, 28, alto=3, id="llave_roja_reja_sombra", nombre="RejaSombra")
    s.cosa("placa", 40, 26, nombre="PlacaSombra", reja="RejaSombra")
    s.cosa("cofre", 56, 29, oro=300, nombre="CofreSombra", props=["SkinIndex = 2"])
    s.cosa("arana", 30, 26); s.cosa("aranaoscura", 36, 26)
    s.cosa("murcielago", 30, 10); s.cosa("murcielago", 50, 8)
    s.salida("HaciaGaleria", "este", 71, 24, ruta("LlaveRoja1_Galeria"), (3, 20))
    s.salida("Grieta", "este", 71, 34, ruta("LlaveRoja1_Galeria"), (2, 31))
    return s


# ═════════════════════════════ VERDE ═════════════════════════════
# G1: the bandit camp. A wide cavern: the ground with the fire pit and the bandits, the walkways
# above, both ending at the climb up the east wall to the corridor towards the chimney.
def verde_campamento():
    s = Sala("LlaveVerde1_Campamento", 90, 30, 22)
    s.piso(0, 12, 22, 17)                                    # entry from the crossing
    s.aire(13, 4, 76, 21)                                    # cavern
    s.rampa(26, 24, 2, False)                                # down into the fire pit
    s.aire(30, 22, 43, 23)                                   # fire pit, floor 24
    s.rampa(44, 24, 2, True)
    s.roca(55, 20, 58, 21)                                   # crates
    s.roca(13, 20, 16, 21)                                   # ledge by the entry
    s.tablon(18, 25, 18)                                     # walkways
    s.tablon(28, 36, 16)
    s.roca(39, 14, 46, 14)                                   # rock shelf, lookout
    s.tablon(49, 56, 13)
    s.tablon(59, 66, 11)
    s.roca(66, 4, 76, 6)                                     # low ceiling at the east end
    s.roca(70, 20, 76, 21)                                   # east climb
    s.tablon(66, 69, 18)
    s.tablon(71, 75, 16)
    s.tablon(66, 70, 14)
    s.tablon(71, 76, 12)
    s.cosa("luz", 68, 17, props=LUZ); s.cosa("luz", 73, 11, props=LUZ)            # the east log climb has no lit deco
    s.piso(77, 89, 10, 6)                                    # corridor to the chimney (floor 10)
    s.cosa("jugador", 4, 21)
    s.cosa("cubo", 52, 9, modo="vertical", en_piso=False)    # over the walkway gap
    s.cosa("cubo", 38, 23, modo="lateral")                   # sweeps the fire pit
    s.cosa("bandido4", 34, 23); s.cosa("bandido5", 40, 23); s.cosa("bandido6", 60, 21)
    s.cosa("bandido7", 43, 13); s.cosa("murcielago", 24, 10)
    s.salida("HaciaCruce", "oeste", 0, 21, CUEVA7, mundo=(1584, 568))
    s.salida("HaciaChimenea", "este", 89, 9, ruta("LlaveVerde2_Chimenea"), (3, 39))
    return s


# G2: the chimney. A one-screen-wide shaft climbed on alternating ledges while lateral cubes
# cross it; key near the top, exit to the Árbol. Optional: a charged wall hides a side pocket.
def verde_chimenea():
    s = Sala("LlaveVerde2_Chimenea", 46, 44, 40)
    s.piso(0, 10, 40, 35)                                    # entry
    s.roca(16, 39, 19, 39)                                   # rubble at the foot of the shaft
    s.aire(11, 4, 34, 39)                                    # shaft
    for (x0, x1, fila, tabla) in ((30, 34, 38, False), (22, 27, 36, True), (14, 19, 34, False), (23, 28, 32, True),
                                  (30, 34, 30, False), (20, 26, 28, True), (12, 16, 26, False), (20, 25, 24, True),
                                  (28, 34, 22, False), (19, 24, 20, True), (11, 15, 18, False), (19, 25, 16, True),
                                  (28, 34, 14, False), (20, 25, 12, True), (11, 17, 10, False), (21, 30, 8, True)):
        (s.tablon(x0, x1, fila) if tabla else s.roca(x0, fila, x1, fila))
    s.piso(31, 45, 8, 4)                                     # exit corridor
    s.aire(5, 21, 10, 25)                                    # side pocket behind the charged wall
    s.cosa("jugador", 3, 39)
    s.cosa("cubo", 33, 21, modo="lateral")
    s.cosa("cubo", 12, 29, modo="lateral", en_piso=False)
    s.cosa("cubo", 33, 11, modo="lateral_agresivo", en_piso=False)
    s.cosa("llave", 13, 9, item="llave_sello_verde", nombre="LlaveVerde")
    s.cosa("luz", 14, 9, props=LUZ); s.cosa("luz", 24, 31, props=LUZ); s.cosa("luz", 22, 19, props=LUZ)  # key shelf and mid-shaft were near black
    s.cosa("muro", 11, 25, nombre="MuroChimenea")
    s.cosa("cofre", 7, 25, oro=250, nombre="CofreChimenea", props=["SkinIndex = 2"])
    s.cosa("murcielago", 22, 30); s.cosa("murcielago", 26, 14)
    s.salida("HaciaCampamento", "oeste", 0, 39, ruta("LlaveVerde1_Campamento"), (86, 9))
    s.salida("HaciaArbol", "este", 45, 7, ARBOL, mundo=(-1056, -352))
    return s


# ═════════════════════════════ VIOLETA ═════════════════════════════
# V1: the cube switchback. Three stacked corridors, each swept by a cube (lateral in the two low
# ones, dropping from ceiling niches in the top one); a hole by the arrival drops back to Cueva7.
def violeta_cubos():
    s = Sala("LlaveVioleta1_Cubos", 80, 32, 27)
    s.piso(5, 70, 27, 23)                                    # T1, floor 27
    for x in (18, 30, 44):
        trinchera(s, x, 27)
    s.aire(1, 23, 4, 31)                                     # hole back to the crossing
    s.aire(61, 14, 70, 26)                                   # east chamber T1 → T2
    s.roca(67, 25, 70, 26); s.tablon(62, 65, 23); s.tablon(66, 69, 21); s.tablon(61, 63, 19)
    s.piso(14, 60, 20, 16)                                   # T2, floor 20
    for x in (26, 40, 52):
        trinchera(s, x, 20)
    s.aire(4, 6, 13, 19)                                     # west chamber T2 → T3
    s.tablon(9, 12, 18); s.tablon(4, 7, 16); s.tablon(9, 12, 14)
    s.piso(14, 79, 13, 9)                                    # T3, floor 13
    s.aire(38, 5, 42, 8); s.aire(56, 5, 60, 8)               # ceiling niches for the dropping cubes
    s.roca(24, 12, 27, 12); s.roca(47, 12, 50, 12); s.roca(66, 12, 69, 12)  # mounds
    s.cosa("luz", 64, 12, props=LUZ); s.cosa("luz", 75, 12, props=LUZ)            # T3's east end, toward the exit, was black
    s.cosa("jugador", 8, 26)
    s.cosa("hoguera", 11, 26)
    s.cosa("cubo", 59, 26, modo="lateral")
    s.cosa("cubo", 15, 19, modo="lateral_agresivo")
    s.cosa("cubo", 40, 6, modo="vertical", en_piso=False)
    s.cosa("cubo", 58, 6, modo="vertical_agresivo", en_piso=False)
    s.cosa("arana", 34, 19); s.cosa("aranaoscura", 48, 19)
    s.cosa("murcielago", 66, 17); s.cosa("murcielago", 28, 11)
    s.salida("BajadaCruce", "abajo", 2, 31, CUEVA7, mundo=(1296, 280))
    s.salida("HaciaRaices", "este", 79, 12, ruta("LlaveVioleta2_Raices"), (3, 14))
    return s


# V2: the key cavern. Walkway over a cavern, the key on an altar guarded by cubes, the climb up the
# east wall to the Árbol. Optional: Shadow plate opens a gate, a charged wall behind it, then the vault.
def violeta_raices():
    s = Sala("LlaveVioleta2_Raices", 70, 30, 15)
    s.piso(0, 14, 15, 10)                                    # entry corridor
    s.aire(15, 4, 54, 24)                                    # cavern, floor 25
    s.roca(15, 15, 26, 15)                                   # walkway
    s.roca(33, 21, 38, 24)                                   # altar
    s.roca(17, 23, 20, 24); s.tablon(22, 25, 21); s.tablon(28, 31, 19); s.tablon(27, 30, 17)   # west climb back to the walkway
    s.roca(47, 21, 54, 24); s.tablon(42, 46, 19); s.tablon(48, 52, 17)   # east climb
    s.piso(55, 69, 15, 10)                                   # exit corridor to the Árbol
    s.roca(42, 23, 44, 24)                                   # rubble
    s.aire(4, 21, 14, 24)                                    # vault: gate, then charged wall
    s.cosa("jugador", 3, 14)
    s.cosa("llave", 35, 20, item="llave_sello_violeta", nombre="LlaveVioleta")
    s.cosa("cubo", 35, 7, modo="vertical", en_piso=False)    # drops on the altar
    s.cosa("cubo", 28, 24, modo="bi")
    s.cosa("cubo", 46, 12, modo="multi", en_piso=False)
    s.cosa("reja", 14, 24, alto=4, id="llave_violeta_reja_sombra", nombre="RejaSombra")
    s.cosa("placa", 16, 24, nombre="PlacaSombra", reja="RejaSombra")
    s.cosa("muro", 9, 24, nombre="MuroBoveda")
    s.cosa("cofre", 5, 24, oro=400, nombre="CofreBoveda", props=["SkinIndex = 2"])
    s.cosa("aranaoscura", 40, 24); s.cosa("arana", 24, 24); s.cosa("murcielago", 30, 9)
    s.salida("HaciaCubos", "oeste", 0, 14, ruta("LlaveVioleta1_Cubos"), (76, 12))
    s.salida("HaciaArbol", "este", 69, 14, ARBOL, mundo=(-1056, -352))
    return s


SALAS = [roja_galeria, roja_pozo, verde_campamento, verde_chimenea, violeta_cubos, violeta_raices]
