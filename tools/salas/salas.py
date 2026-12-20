"""The four rooms of the new mine, batch 1. See diseno.md for the why of each piece."""
from sala import Sala

CARPETA = "res://scenes/world/Mapas/MinaNueva/"


def ruta(n):
    return CARPETA + n + ".tscn"


# ───────────────────────────── MinaN01_Bocamina ─────────────────────────────
# Two tunnels: the high timber gallery and the low rock gallery, joined at both ends.
def bocamina():
    s = Sala("MinaN01_Bocamina", 96, 30, 19)
    # high route, west → east
    s.piso(0, 11, 9, 3)                      # entry from the surface
    s.piso(12, 17, 11, 4)                    # step down 2
    s.piso(18, 21, 10, 4)                    # rubble mound
    s.piso(22, 27, 12, 5)                    # step down 2
    s.aire(28, 5, 33, 21); s.tablon(28, 33, 12)        # bridge 1 over the drop to the low gallery
    s.piso(34, 45, 12, 6)
    s.tablon(35, 39, 10)                     # plank, 2 up
    s.aire(38, 3, 45, 7); s.roca(40, 8, 44, 8)          # rock shelf, 2 more up (bandit with daggers)
    s.aire(46, 7, 51, 14); s.rampa(46, 15, 3, False)    # ramp down 12 → 15
    s.piso(52, 57, 15, 9)
    s.aire(58, 9, 63, 25)
    # bridge 2 (58-63, row 15): the whole bridge is one rotten plank (crumble), see cosa "podrido"
    s.piso(64, 82, 15, 9)
    s.roca(68, 14, 71, 14)                   # mound
    s.tablon(72, 76, 12)                     # plank 2 up from the mound
    s.aire(72, 5, 84, 8); s.roca(78, 10, 82, 10)        # high shelf with the chest
    # low route
    s.piso(24, 40, 22, 17)
    s.piso(41, 44, 21, 16)
    s.piso(45, 50, 23, 18)
    s.aire(51, 18, 56, 25); s.rampa(51, 26, 3, False)   # ramp down 23 → 26
    s.piso(57, 68, 26, 21)
    s.piso(69, 76, 25, 20)
    s.aire(77, 17, 88, 24); s.rampa(77, 25, 6, True)    # long ramp up 25 → 19 into the chamber
    # east chamber where both routes meet
    s.aire(83, 8, 95, 18); s.roca(89, 19, 95, 19)
    s.tablon(84, 87, 17)                     # from the chamber floor back up to the high route
    s.roca(91, 13, 94, 13)                   # shelf 4 rows over the plank: double jump (lock)
    # things
    s.cosa("jugador", 4, 8)
    s.cosa("pendiente", 0, 8, nombre="ConexionPendiente_Superficie")  # en la .tscn ya es HaciaCapulino (2026-12-16, a mano)
    s.cosa("cofre", 25, 21, oro=40, nombre="CofreMiga")             # seen from bridge 1
    s.cosa("rata", 33, 21)
    s.cosa("rata", 30, 21); s.cosa("rata", 37, 21)        # the rat nest: 3 rats in the low gallery
    # ...and a colony of 10 bats asleep on its low ceiling (row 17); they wake as you walk under them
    s.cosa("murcielago", 24, 21, dormido=True, techo=17, dx=10, dy=0)
    s.cosa("murcielago", 25, 21, dormido=True, techo=17, dx=-6, dy=4)
    s.cosa("murcielago", 26, 21, dormido=True, techo=17, dx=6, dy=-2)
    s.cosa("murcielago", 34, 21, dormido=True, techo=17, dx=8, dy=2)
    s.cosa("murcielago", 35, 21, dormido=True, techo=17, dx=-4, dy=0)
    s.cosa("murcielago", 36, 21, dormido=True, techo=17, dx=10, dy=5)
    s.cosa("murcielago", 37, 21, dormido=True, techo=17, dx=-2, dy=-1)
    s.cosa("murcielago", 38, 21, dormido=True, techo=17, dx=6, dy=3)
    s.cosa("murcielago", 39, 21, dormido=True, techo=17, dx=-8, dy=0)
    s.cosa("murcielago", 40, 21, dormido=True, techo=17, dx=4, dy=2)
    s.cosa("dagas", 42, 7)
    s.cosa("murcielago", 56, 11)
    s.cosa("podrido", 58, 15, ancho=6)
    s.cosa("pinchos", 59, 25, cantidad=1)   # under the rotten bridge: the fall costs something
    s.cosa("garrote", 64, 25)
    s.cosa("cofre", 80, 9, oro=120, nombre="CofreAlto")
    s.cosa("murcielago", 90, 11)
    s.cosa("cofre", 93, 12, oro=300, nombre="CofreDobleSalto")
    s.salida("HaciaMalacate", "este", 95, 18, ruta("MinaN02_Malacate"), (3, 11))
    return s


# ───────────────────────────── MinaN02_Malacate ─────────────────────────────
# Vertical hub. You drop in from the top (no way back up on foot); the winch lift at the bottom
# is the shortcut up. Bonfire halfway; the gate opposite it opens from the far side (MinaN04).
def malacate():
    s = Sala("MinaN02_Malacate", 48, 62, 58)     # 48 de ancho: la galería secreta de la cornisa alta (2026-12-17)
    s.piso(0, 15, 12, 6)                     # L4: arrival from the Bocamina
    s.aire(16, 4, 23, 57)                    # the shaft
    s.piso(2, 15, 20, 14)                    # L3 west: bonfire
    s.piso(24, 47, 20, 14)                   # L3 east: gate + lever, exit to the double gallery
    # ledges going down, alternating sides, 4 rows apart: easy to drop, too high to climb back
    for fila, oeste in ((24, False), (28, True), (32, False), (36, True), (44, False), (48, True), (52, False)):
        x0 = 12 if oeste else 24
        s.aire(x0, fila - 3, x0 + 3, fila - 1); s.roca(x0, fila, x0 + 3, fila)
    s.piso(2, 15, 40, 34)                    # L1 west gallery: chest + bats
    s.aire(10, 52, 47, 57)                   # L0 bottom, floor 58
    s.roca(28, 57, 31, 57)                   # rubble mound by the lift
    s.aire(26, 8, 39, 11)                    # high east ledge: the Vía de vuelta comes out here
    s.aire(26, 12, 27, 13)                   # its lip: drop down to the gate side
    # 2026-12-17: the ledge can be climbed back with double jump only: a 2-cell plank in the mouth
    # of the lip, 192 px over the gate floor. Measured with the real Player (ledge grab included):
    # single jump reaches 176 px, double 224+; from the plank the ledge is 64 px up.
    s.tablon(26, 27, 14)
    # east end of the ledge: a cracked wall (one hit) hides a short gallery with a chest
    s.aire(40, 9, 41, 11); s.aire(42, 8, 46, 11)
    s.cosa("secreto", 40, 11, alto=3, ancho=2, cara=-1, id="minan02_secreto", tapa=[(40, 9, 41, 11), (42, 8, 46, 11)])
    s.cosa("cofre", 45, 11, oro=300, nombre="CofreDobleSalto")
    s.llegadas = [(37, 11)]
    s.cosa("jugador", 4, 11)
    s.cosa("hoguera", 8, 19)
    s.cosa("reja", 24, 19, alto=6, id="minan02_reja_atajo")
    s.cosa("palanca", 32, 19, nombre="PalancaReja")
    s.cosa("cofre", 4, 39, oro=80, nombre="CofreGaleria")
    s.cosa("murcielago", 20, 30)
    s.cosa("murcielago", 9, 37)
    s.cosa("murcielago", 21, 47)
    s.cosa("ascensor", 19, 57, hasta=12)     # car at the bottom, rides up to L4
    s.salida("HaciaBocamina", "oeste", 0, 11, ruta("MinaN01_Bocamina"), (90, 18))
    s.salida("HaciaDobleGaleria", "este", 39, 19, ruta("MinaN04_DobleGaleria"), (5, 13))
    s.salida("HaciaAndamios", "este", 39, 57, ruta("MinaN03_Andamios"), (4, 25))
    return s


# ───────────────────────────── MinaN03_Andamios ─────────────────────────────
# A tall cavern climbed by a three-floor scaffold under a bomb thrower. The only way to the
# high east ledge is the rubble of a rotten beam that you make fall yourself.
def andamios():
    s = Sala("MinaN03_Andamios", 80, 30, 26)
    s.piso(0, 20, 26, 20)                    # entry corridor
    s.roca(10, 24, 13, 25)                   # mound
    s.aire(21, 6, 59, 25)                    # the cavern
    s.roca(21, 6, 29, 11)                    # west overhang (cavern is not a box)
    s.roca(30, 25, 34, 25)                   # ground mound
    s.roca(48, 25, 50, 25); s.roca(55, 24, 56, 25)  # more rubble and a crate stack on the ground
    s.tablon(36, 46, 22); s.escalera(37, 21, 25)        # scaffold F1 + ladder
    s.tablon(40, 52, 18); s.escalera(45, 17, 21)        # F2
    s.tablon(34, 46, 14); s.escalera(41, 13, 17)        # F3 (bomb thrower)
    s.roca(51, 14, 59, 15)                   # rock outcrop, same level as F3 (4-cell gap)
    s.aire(60, 4, 79, 10); s.roca(60, 11, 79, 13)       # high east ledge, 3 rows over the outcrop
    s.roca(66, 10, 69, 10)                   # step on the ledge
    s.aire(75, 0, 77, 3); s.escalera(76, 0, 10)          # ladder up to the double gallery
    s.aire(61, 21, 72, 25)                   # pocket behind the charged wall (lock)
    s.cosa("jugador", 3, 25)
    s.cosa("garrote", 31, 24)
    s.cosa("dagas", 49, 17)
    s.cosa("bombas", 40, 13)
    s.cosa("murcielago", 55, 9)
    s.cosa("derrumbe", 58, 13, techo=6, ancho=3, escombro=64, id="minan03_derrumbe")
    s.cosa("muro", 61, 25)
    s.cosa("cofre", 70, 25, oro=250, nombre="CofreMuro")
    s.salida("HaciaMalacate", "oeste", 0, 25, ruta("MinaN02_Malacate"), (34, 57))
    s.salida("SubidaGaleria", "arriba", 76, 0, ruta("MinaN04_DobleGaleria"), (72, 21))
    return s


# ───────────────────────────── MinaN04_DobleGaleria ─────────────────────────
# Two stacked tunnels over the Andamios. The low one goes west through the firedamp dome; at its
# end a ladder climbs to the high one, which opens the gate back to the bonfire. The high tunnel
# carries on east to the next zone, behind a ledge you can't reach yet.
def doble_galeria():
    s = Sala("MinaN04_DobleGaleria", 80, 26, 22)
    # low tunnel (floor 22 by default)
    s.piso(4, 31, 22, 16)
    s.roca(18, 16, 26, 17)                   # low ceiling stretch
    s.roca(14, 21, 16, 21); s.roca(28, 20, 29, 21)  # mound and a fallen prop to hop
    s.aire(32, 18, 35, 23); s.rampa(32, 24, 2, False)   # ramp down 22 → 24
    s.piso(36, 47, 24, 18)                   # the dip under the gas dome
    s.aire(48, 18, 51, 23); s.rampa(48, 24, 2, True)    # ramp up 24 → 22
    s.piso(52, 78, 22, 16)                   # col 79 stays rock: closes the east edge
    s.roca(60, 21, 63, 21)                   # mound
    s.aire(75, 22, 77, 25); s.escalera(76, 21, 25)      # hole down to the Andamios
    # high tunnel (floor 14)
    s.piso(0, 77, 14, 8)
    s.aire(9, 14, 11, 15); s.escalera(10, 13, 21)        # ladder between the tunnels (west end)
    s.roca(20, 13, 23, 13)                   # mound
    s.tablon(28, 33, 11)
    s.roca(38, 13, 41, 13)                   # mound
    s.aire(28, 4, 36, 7); s.roca(34, 9, 37, 9)          # shelf over the plank
    s.rampa(46, 14, 2, True)                 # rise 14 → 12 ...
    s.roca(50, 12, 60, 13)                   # ... a raised stretch, then a 2-row step back down
    s.aire(70, 3, 79, 8); s.roca(74, 10, 79, 13)        # ledge up to the Cocheras
    s.tablon(68, 71, 12)                     # step to it
    s.cosa("jugador", 72, 21)
    s.cosa("rata", 58, 21)
    s.cosa("grisu", 41, 20, ancho=10, alto=6)
    s.cosa("murcielago", 42, 19)
    s.cosa("rata", 21, 21)
    s.cosa("dagas", 30, 13)
    s.cosa("murcielago", 45, 10)
    s.salida("HaciaCocheras", "este", 79, 9, ruta("MinaN05_Cocheras"), (2, 12))
    s.salida("HaciaMalacate", "oeste", 0, 13, ruta("MinaN02_Malacate"), (34, 19))
    s.salida("BajadaAndamios", "abajo", 76, 25, ruta("MinaN03_Andamios"), (76, 3), en_escalera=True)
    return s





# ═════════════════════════════ LOTE 2: las vagonetas ═════════════════════════════
# The cart is a tool inside each room, never a hazard coming head-on.

# MinaN05_Cocheras: the cart yard over the acid lake. The only way across is the cart; the switch
# lever picks the branch: low (dives past the bank that leads to the Rampa) or high (passes under a
# plank with a chest). Both rejoin at the east station (→ Vía muerta); a ladder there drops to the bank.
def cocheras():
    s = Sala("MinaN05_Cocheras", 86, 34, 13)
    s.piso(0, 10, 13, 8)                                     # entry from the Doble Galería
    s.aire(11, 5, 24, 12)                                    # west station
    s.roca(15, 12, 17, 12)                                   # buffer stop / crates
    s.aire(25, 4, 70, 28)                                    # the lake cavern
    s.aire(30, 29, 62, 30)                                   # acid pit (floor 31)
    s.roca(25, 29, 29, 33); s.roca(63, 29, 70, 33)           # banks, floor 29
    s.roca(25, 14, 27, 28)                                   # west wall under the station lip
    s.escalera(28, 13, 28)                                   # bank → station (jump off the low branch for the chest, climb back)
    s.aire(71, 5, 85, 12)                                    # east station, floor 13
    s.aire(72, 13, 72, 23); s.escalera(72, 12, 28)           # ladder down to the bank
    s.piso(71, 85, 29, 24)                                   # lower corridor → Rampa
    s.aire(66, 24, 70, 28)
    s.tablon(44, 50, 10)                                     # plank over the high branch
    s.roca(30, 4, 40, 6); s.roca(55, 4, 70, 7)               # ceiling shape
    via = [(13, 13), (24, 13), (28, 13), (34, 18), (40, 24), (46, 26), (58, 26), (62, 22), (66, 16), (70, 13), (82, 13)]
    s.cosa("via", 13, 12, nombre="VagonetaCocheras", puntos=via, desvio=[(40, 13), (58, 13)], desde=2, hasta=9)
    s.cosa("palanca", 20, 12, nombre="PalancaCambio", objetivo="Objetos/VagonetaCocheras", metodo="CambiarVia")
    s.cosa("palanca", 79, 12, nombre="PalancaLlamar", objetivo="Objetos/VagonetaCocheras", metodo="CallToEnd")
    s.cosa("palanca", 22, 12, nombre="PalancaLlamarOeste", objetivo="Objetos/VagonetaCocheras", metodo="CallToStart")
    s.cosa("acido", 30, 29, nombre="LagoAcido", hasta=62, hondo=2)
    s.cosa("cofre", 47, 9, oro=180, nombre="CofreTablon")
    s.cosa("cofre", 27, 28, oro=60, nombre="CofreOrilla")
    s.cosa("emboscada", 36, 20, nombre="Murcielagos", via="VagonetaCocheras", enemigo="murcielago", delante=True, cuantos=2)
    s.cosa("jugador", 4, 12)
    s.cosa("hoguera", 8, 12)
    s.cosa("rata", 78, 28); s.cosa("murcielago", 77, 9)
    s.salida("HaciaDobleGaleria", "oeste", 0, 12, ruta("MinaN04_DobleGaleria"), (76, 9))
    s.salida("HaciaViaMuerta", "este", 85, 12, ruta("MinaN07_ViaMuerta"), (3, 19))
    s.salida("HaciaRampa", "este", 85, 28, ruta("MinaN06_Rampa"), (3, 30))
    return s


# MinaN06_Rampa: a gas-filled gallery plugged by rubble. Climb the west cavern (steps, then a
# ladder, then the planks) to the ore dock; the brake lever sends a loose cart down the ramp into the
# gas: the crash lights it and the blast clears the plug (and the bandits guarding it).
def rampa():
    s = Sala("MinaN06_Rampa", 70, 36, 31)
    s.piso(0, 8, 31, 26)                                     # entry from the Cocheras
    s.aire(9, 4, 55, 30)                                     # west cavern + ramp shaft (floor 31)
    s.piso(56, 69, 31, 26)                                   # gallery tunnel behind the plug
    s.aire(64, 31, 66, 35)                                   # hole down to the Vía de vuelta
    s.roca(30, 29, 33, 30)                                   # s28
    s.tablon(23, 27, 27)                                     # s26
    s.roca(16, 25, 20, 25)                                   # s24
    s.tablon(23, 27, 23)                                     # s22
    s.roca(29, 21, 33, 22)                                   # s20
    s.tablon(22, 26, 19)                                     # s18
    s.roca(12, 17, 18, 17)                                   # s16
    s.escalera(13, 8, 16)
    s.roca(10, 9, 17, 9)                                     # top shelf, s8
    s.aire(13, 9, 13, 9)                                     # the ladder comes up through the shelf
    s.tablon(18, 26, 9)
    s.roca(28, 9, 42, 9)                                     # the ore dock, s8
    s.roca(9, 4, 22, 5)                                      # ceiling over the ladder
    s.roca(36, 29, 40, 30)                                   # rubble heap in the shaft
    rail = [(41, 9), (44, 9), (52, 22), (55, 31)]
    s.cosa("suelta", 41, 8, nombre="VagonetaMineral", puntos=rail, respawn=3)
    s.cosa("palanca", 38, 8, nombre="PalancaFreno", objetivo="Trampas/VagonetaMineral", metodo="Activate")
    s.cosa("grisu", 55, 30, ancho=12, alto=5, lleno=True, radio=280)
    s.cosa("escombro", 57, 30, nombre="TaponEscombro", alto=5, ancho=2, id="minan06_escombro")
    s.cosa("cofre", 31, 8, oro=150, nombre="CofreMuelle")
    s.cosa("jugador", 3, 30)
    s.cosa("garrote", 50, 30); s.cosa("dagas", 53, 30)
    s.cosa("bombas", 21, 8); s.cosa("murcielago", 30, 14)
    s.salida("HaciaCocheras", "oeste", 0, 30, ruta("MinaN05_Cocheras"), (82, 28))
    s.salida("BajadaVuelta", "abajo", 65, 35, ruta("MinaN08_ViaDeVuelta"), (84, 24))
    return s


# MinaN07_ViaMuerta: a short ride over acid. On the slow climb bandits drop onto the cart; at the
# crest a plank passes overhead: jump off there to reach the high corridor onward. Stay aboard and the
# rail ends at a dead-end station (a chest, and the cart takes you back).
def via_muerta():
    s = Sala("MinaN07_ViaMuerta", 90, 28, 20)
    s.piso(0, 14, 20, 14)                                    # west station
    s.aire(15, 4, 74, 24)                                    # chasm
    s.aire(15, 25, 74, 26)                                   # acid pit, floor 27
    s.piso(75, 88, 20, 15)                                   # dead-end station (col 89 stays rock: east edge)
    s.tablon(48, 62, 12)                                     # plank over the crest
    s.roca(63, 12, 74, 13)                                   # high ledge
    s.piso(75, 89, 12, 7)                                    # high corridor onward
    s.roca(15, 4, 30, 8); s.roca(76, 13, 89, 14)             # ceiling / separation
    via = [(10, 20), (16, 20), (26, 23), (36, 23), (50, 15), (56, 15), (62, 18), (74, 20), (84, 20)]
    s.cosa("via", 10, 19, nombre="VagonetaVia", puntos=via)
    s.cosa("acido", 15, 25, nombre="PozaAcido", hasta=74, hondo=2)
    s.cosa("emboscada", 42, 18, nombre="Emboscada", via="VagonetaVia", enemigo="dagas", cuantos=2)
    s.cosa("emboscada", 22, 18, nombre="Murcielagos", via="VagonetaVia", enemigo="murcielago", delante=True, cuantos=2)
    s.cosa("cofre", 86, 19, oro=150, nombre="CofreViaMuerta")
    s.cosa("palanca", 80, 19, nombre="PalancaLlamar", objetivo="Objetos/VagonetaVia", metodo="CallToEnd")
    s.cosa("palanca", 4, 19, nombre="PalancaLlamarOeste", objetivo="Objetos/VagonetaVia", metodo="CallToStart")
    s.cosa("jugador", 3, 19)
    s.cosa("dagas", 68, 11)
    s.cosa("pendiente", 89, 11, nombre="ConexionPendiente_MinaN09")
    s.salida("HaciaCocheras", "oeste", 0, 19, ruta("MinaN05_Cocheras"), (82, 12))
    return s


# MinaN08_ViaDeVuelta: you drop in at the deep east station; the cart climbs back west over the acid
# trench up to the high station, and the gate side of the Malacate (bonfire). The shortcut of the lot.
def via_de_vuelta():
    s = Sala("MinaN08_ViaDeVuelta", 90, 30, 24)
    s.aire(76, 17, 89, 24)                                   # east station (floor 25)
    s.aire(2, 3, 75, 24)                                     # the trench cavern
    s.aire(13, 25, 75, 27)                                   # acid trench (floor 28)
    s.piso(0, 12, 9, 4)                                      # west station (floor 9)
    s.roca(2, 10, 12, 24)                                    # under the west station
    s.roca(30, 3, 50, 7); s.roca(60, 3, 75, 10)              # ceiling shape
    s.roca(40, 20, 44, 27); s.roca(58, 22, 61, 27)           # rock teeth in the trench
    s.aire(0, 3, 12, 8)                                      # west station headroom
    via = [(86, 25), (76, 25), (66, 21), (56, 21), (46, 16), (36, 16), (26, 12), (16, 12), (10, 9), (6, 9)]
    s.cosa("via", 86, 24, nombre="VagonetaVuelta", puntos=via)
    s.cosa("palanca", 80, 24, nombre="PalancaLlamar", objetivo="Objetos/VagonetaVuelta", metodo="CallToStart")
    s.cosa("palanca", 9, 8, nombre="PalancaLlamarOeste", objetivo="Objetos/VagonetaVuelta", metodo="CallToEnd")
    s.cosa("acido", 13, 25, nombre="ZanjaAcido", hasta=75, hondo=3)
    s.cosa("emboscada", 52, 19, nombre="Murcielagos", via="VagonetaVuelta", enemigo="murcielago", delante=True, cuantos=3, dir=-1)
    s.cosa("emboscada", 32, 14, nombre="Emboscada", via="VagonetaVuelta", enemigo="garrote", cuantos=1, dir=-1)
    s.cosa("cofre", 2, 8, oro=220, nombre="CofreEstacion")
    s.cosa("jugador", 84, 24)
    s.salida("HaciaMalacate", "oeste", 0, 8, ruta("MinaN02_Malacate"), (37, 11))
    return s


SALAS = [bocamina, malacate, andamios, doble_galeria, cocheras, rampa, via_muerta, via_de_vuelta]
