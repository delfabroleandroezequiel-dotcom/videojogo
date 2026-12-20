"""La Mina nueva, lote 3 (2026-12-09): de la N07 a la salida de BosqueLobos6.
Dos trampas nuevas (cangilones y contrapeso), un minijefe, una zona con jefe y cornisas de
doble salto para volver desde Ullatorp. Todo se pasa sin doble salto. Ver DisenoNiveles §6k.
usar: SALAS_MOD=salas_lote3 python exportar.py <dir> / verificar.py <dir>"""
from sala import Sala

CARPETA = "res://scenes/world/Mapas/MinaNueva/"


def ruta(n):
    return CARPETA + n + ".tscn"


# ───────────────────────────── MinaN09_Noria ─────────────────────────────
# Los cangilones en 4 tiempos. Presentación: un balde sube sobre piso firme a una cornisa que no se
# salta. Desarrollo: la noria horizontal cruza el ácido y vuelca al final (saltá a la cornisa antes);
# la vuelta es otra noria más abajo, hacia el oeste. Giro: noria alta en un pozo con murciélagos.
# Cierre: la galería de arriba con la hoguera antes del capataz.
def noria():
    s = Sala("MinaN09_Noria", 100, 34, 20)
    s.piso(0, 14, 26, 21)                                    # llegada desde la N07
    s.roca(8, 25, 11, 25)                                    # montículo
    s.aire(15, 10, 29, 25)                                   # cámara, piso 26
    s.piso(30, 44, 20, 15)                                   # cornisa, 6 filas arriba
    s.aire(45, 12, 66, 27)                                   # foso de ácido
    s.roca(45, 22, 45, 27); s.roca(46, 23, 46, 27)           # escalones oeste (vuelta)
    s.roca(65, 24, 66, 27)                                   # escalón este (subís a la noria de vuelta)
    s.roca(54, 15, 58, 15)                                   # repisa de doble salto sobre el ácido
    s.piso(67, 72, 19, 14)                                   # cornisa lejana
    s.aire(73, 3, 80, 18)                                    # pozo de la noria alta, piso 19
    s.piso(81, 99, 7, 2)                                     # galería de arriba
    s.cosa("cangilones", 29, 25, arriba=19, lado=1, baldes=4, vel=40, nombre="NoriaEntrada")
    s.cosa("cangilonesH", 45, 19, hasta=65, sentido=1, baldes=8, vel=60, nombre="NoriaAcido")
    s.cosa("cangilonesH", 47, 24, hasta=64, sentido=-1, baldes=7, vel=55, nombre="NoriaVuelta")
    s.cosa("acido", 47, 26, nombre="PozaAcido", hasta=64, hondo=2)
    s.cosa("cangilones", 80, 18, arriba=6, lado=1, baldes=8, vel=60, nombre="NoriaAlta")
    s.cosa("cofre", 56, 14, oro=300, nombre="CofreDobleSalto")
    s.cosa("cofre", 69, 18, oro=60, nombre="CofreCornisa")
    s.cosa("rata", 20, 25)
    s.cosa("murcielago", 76, 10); s.cosa("murcielago", 78, 5)
    s.cosa("hoguera", 88, 6)
    # secreto: al subir a la noria de vuelta, la pared de al lado está rajada -> cuarto del capataz
    s.aire(67, 21, 68, 23); s.aire(69, 21, 75, 23)
    s.cosa("secreto", 67, 23, alto=3, ancho=2, id="minan09_secreto", tapa=[(67, 21, 68, 23), (69, 21, 75, 23)])
    s.cosa("cofre", 73, 23, oro=450, nombre="CofreSecreto")
    s.cosa("jugador", 3, 25)
    s.salida("HaciaViaMuerta", "oeste", 0, 25, ruta("MinaN07_ViaMuerta"), mundo=(2800, -296))
    s.salida("HaciaCapataz", "este", 99, 6, ruta("MinaN10_Capataz"), (4, 21))
    return s


# ───────────────────────────── MinaN10_Capataz ─────────────────────────────
# Minijefe: el capataz de los bandidos en la sala de los andamios. La niebla cierra las tres
# puertas hasta que cae. Andamios para pelear en altura; una repisa de doble salto con cofre.
def capataz():
    s = Sala("MinaN10_Capataz", 64, 26, 18)
    s.piso(0, 6, 22, 17)                                     # llegada oeste
    s.aire(7, 7, 56, 21)                                     # arena, piso 22
    s.roca(10, 20, 13, 21); s.tablon(15, 19, 18)             # andamios oeste
    s.tablon(23, 39, 16)                                     # andamio del medio
    s.roca(29, 11, 34, 11)                                   # repisa de doble salto
    s.roca(44, 20, 47, 21); s.tablon(49, 53, 18); s.tablon(54, 56, 16)   # andamios este, a la salida alta
    s.piso(57, 63, 14, 9)                                    # salida alta (a los contrapesos)
    s.piso(57, 63, 22, 17)                                   # salida baja (túnel de la reja de la N12)
    s.cosa("jefe", 40, 21, nombre="Capataz", id="minan10_capataz")
    s.cosa("niebla_jefe", 1, 21, x_px=48, alto=5, jefe="Capataz")
    s.cosa("niebla_jefe", 62, 13, x_px=62 * 32, alto=5, jefe="Capataz")
    s.cosa("niebla_jefe", 62, 21, x_px=62 * 32, alto=5, jefe="Capataz")
    s.cosa("cofre", 31, 10, oro=300, nombre="CofreDobleSalto")
    s.cosa("cofre", 60, 13, oro=150, nombre="CofreCapataz")
    s.cosa("jugador", 4, 21)
    s.salida("HaciaNoria", "oeste", 0, 21, ruta("MinaN09_Noria"), (96, 6))
    # La salida alta lleva a la carrera de vagoneta (salas_carrera.py), que termina en los Contrapesos.
    s.salida("HaciaContrapesos", "este", 63, 13, ruta("MinaN10b_Carrera"), mundo=(112, -40))
    s.salida("TunelAntesala", "este", 63, 21, ruta("MinaN12_Antesala"), (3, 29))
    return s


# ───────────────────────────── MinaN11_Contrapesos ─────────────────────────────
# Los contrapesos en 4 tiempos. Presentación: un par sobre un foso seco (si caés, escalera).
# Desarrollo: dos pares sobre el lago de ácido; parado te hundís y el otro sube: saltá rápido.
# Giro: un bandido de bombas desde una repisa alta te apura mientras cruzás. Cierre: la galería.
def contrapesos():
    s = Sala("MinaN11_Contrapesos", 96, 30, 20)
    s.piso(0, 8, 20, 15)                                     # llegada desde el capataz
    s.aire(9, 10, 26, 25)                                    # foso seco, piso 26
    s.escalera(9, 19, 25)
    s.piso(27, 32, 20, 15)                                   # cornisa entre foso y lago
    s.aire(33, 8, 57, 26)                                    # lago de ácido
    s.roca(36, 15, 39, 15)                                   # repisa de doble salto
    s.roca(46, 11, 49, 11)                                   # repisa del bandido de bombas
    s.piso(58, 95, 20, 15)                                   # galería de salida
    s.roca(64, 19, 69, 19); s.roca(76, 18, 82, 19)           # escalones de la galería
    s.cosa("contrapeso", 18, 19, x_px=576, sep=224, techo=12, rango=128, nombre="ContrapesoFoso")
    s.cosa("contrapeso", 40, 19, x_px=1280, sep=224, techo=12, rango=192, nombre="ContrapesoLago1")
    s.cosa("contrapeso", 52, 19, x_px=1672, sep=224, techo=12, rango=192, nombre="ContrapesoLago2")
    s.cosa("acido", 33, 25, nombre="LagoAcido", hasta=57, hondo=2)
    s.cosa("bombas", 47, 10)
    # secreto: al fondo del foso seco (donde caés si fallás el primer contrapeso), al lado de la escalera,
    # la pared oeste está rajada: hay un cuarto debajo de la llegada
    s.aire(7, 23, 8, 25); s.aire(1, 22, 6, 25)
    s.cosa("secreto", 7, 25, alto=3, ancho=2, cara=1, id="minan11_secreto", tapa=[(7, 23, 8, 25), (1, 22, 6, 25)])
    s.cosa("cofre", 3, 25, oro=400, nombre="CofreSecreto")
    s.cosa("murcielago", 44, 13)
    s.cosa("cofre", 37, 14, oro=300, nombre="CofreDobleSalto")
    s.cosa("cofre", 70, 19, oro=120, nombre="CofreGaleria")
    s.cosa("garrote", 88, 19)                                # al este del escalón (la roca lo aplastaba)
    # roca rodante (2026-12-10): cae del escalón alto y rueda al hueco del cofre; se rompe contra el escalón oeste
    s.cosa("roca_rodante", 81, 17, nombre="RocaRodanteGaleria", x_px=2610, y_px=-104,
           props=["Radius = 40.0", "Direction = -1", "RespawnDelay = 1.6", "InstantKill = false", "Damage = 40"])
    s.cosa("jugador", 3, 19)
    s.salida("HaciaCapataz", "oeste", 0, 19, ruta("MinaN10_Capataz"), (60, 13))
    s.salida("HaciaAntesala", "este", 95, 19, ruta("MinaN12_Antesala"), (3, 19))
    return s


# ───────────────────────────── MinaN12_Antesala ─────────────────────────────
# Hoguera antes del jefe. Abajo, el túnel que vuelve a la arena del capataz con una reja que se abre
# desde este lado (atajo: no repetís los contrapesos). Arriba, una bóveda solo con doble salto.
def antesala():
    s = Sala("MinaN12_Antesala", 70, 34, 24)
    s.piso(0, 10, 20, 15)                                    # llegada desde los contrapesos
    s.aire(11, 6, 39, 19)                                    # sala de la hoguera, piso 20
    s.roca(33, 19, 36, 19)                                   # montículo
    s.piso(0, 30, 30, 25)                                    # túnel bajo
    s.roca(14, 29, 16, 29)                                   # escombro en el túnel
    s.aire(20, 20, 20, 24); s.escalera(20, 19, 29)           # escalera de la sala al túnel
    s.roca(30, 15, 33, 15); s.roca(25, 10, 28, 10)           # repisas de doble salto
    s.aire(25, 1, 28, 9)                                     # chimenea a la bóveda
    s.piso(11, 24, 5, 1)                                     # bóveda
    s.piso(40, 69, 20, 15)                                   # pasillo al jefe
    s.roca(48, 19, 53, 19)                                   # montículo
    s.cosa("hoguera", 15, 19)
    # secreto: el túnel sigue de largo pasando la escalera y muere en una pared rajada -> depósito
    s.aire(31, 27, 32, 29); s.aire(33, 25, 39, 29)
    s.cosa("secreto", 31, 29, alto=3, ancho=2, id="minan12_secreto", tapa=[(31, 27, 32, 29), (33, 25, 39, 29)])
    s.cosa("cofre", 37, 29, oro=500, nombre="CofreSecreto")
    s.cosa("reja", 6, 29, alto=5, nombre="RejaTunel", id="minan12_reja_tunel")
    s.cosa("palanca", 10, 29, nombre="PalancaTunel", reja="RejaTunel")
    s.cosa("cofre", 14, 4, oro=500, nombre="CofreBoveda")
    s.cosa("dagas", 55, 19)
    # trampas (2026-12-10): dos baldes colgados en el pasillo al jefe, desfasados, y una trituradora
    # que cuida el túnel del secreto (cae sola cada tanto)
    s.cosa("pendulo", 44, 15, nombre="PenduloPasillo1", x_px=1424, y_px=-288,
           props=["ChainLength = 118.0", "BallDiameter = 48.0", "MaxAngleDegrees = 55.0", "StartPhase = 0.0"])
    s.cosa("pendulo", 62, 15, nombre="PenduloPasillo2", x_px=2000, y_px=-288,
           props=["ChainLength = 118.0", "BallDiameter = 48.0", "MaxAngleDegrees = 55.0", "StartPhase = 0.5"])
    s.cosa("aplastante", 26, 25, nombre="TrituradoraTunel", x_px=848, y_px=64,
           props=["Trigger = 1", "IdleDuration = 1.4", "InstantKill = false", "Damage = 40"])
    s.cosa("jugador", 3, 19)
    s.salida("HaciaContrapesos", "oeste", 0, 19, ruta("MinaN11_Contrapesos"), (92, 19))
    s.salida("TunelCapataz", "oeste", 0, 29, ruta("MinaN10_Capataz"), (60, 21))
    s.salida("HaciaJefe", "este", 69, 19, ruta("MinaN13_Jefe"), (4, 19))
    return s


# ───────────────────────────── MinaN13_Jefe ─────────────────────────────
# Arena del jefe de la mina (de relleno: la calavera grande hasta que tengamos el jefe de verdad).
# Dos tablones para esquivar y un punto alto para Alathea.
def jefe():
    s = Sala("MinaN13_Jefe", 60, 24, 18)
    s.piso(0, 59, 20, 7)
    s.roca(6, 11, 8, 12); s.roca(51, 11, 53, 12)             # atalayas (Alathea)
    s.tablon(17, 22, 16); s.tablon(37, 42, 16)
    s.cosa("calavera", 30, 19, nombre="JefeMina", id="minan13_jefe", min_cx=4, max_cx=56)
    s.cosa("niebla_jefe", 1, 19, x_px=48, alto=6, jefe="JefeMina")
    s.cosa("niebla_jefe", 58, 19, x_px=58 * 32, alto=6, jefe="JefeMina")
    s.cosa("alathea", 7, 10, id="minan13_jefe")
    s.cosa("jugador", 4, 19)
    s.salida("HaciaAntesala", "oeste", 0, 19, ruta("MinaN12_Antesala"), (66, 19))
    s.salida("HaciaMontacargas", "este", 59, 19, ruta("MinaN14_Montacargas"), (3, 43))
    return s


# ───────────────────────────── MinaN14_Montacargas ─────────────────────────────
# El montacargas mayor: sube a la entrada de mina de BosqueLobos6, camino a Ullatorp. Al pie del
# pozo, una repisa de doble salto.
def montacargas():
    s = Sala("MinaN14_Montacargas", 40, 50, 44)
    s.piso(0, 10, 44, 39)                                    # llegada desde el jefe
    s.roca(8, 43, 10, 43)                                    # escalón
    s.aire(11, 3, 28, 43)                                    # el pozo, piso 44
    s.piso(29, 39, 8, 3)                                     # galería de arriba
    s.roca(11, 39, 14, 39)                                   # repisa de doble salto
    s.cosa("ascensor", 27, 43, hasta=8, abajo_dx=-3, arriba_dx=4)
    s.cosa("cofre", 12, 38, oro=300, nombre="CofreDobleSalto")
    s.cosa("murcielago", 18, 20)
    # trampas (2026-12-10): chorro de veneno al pie del pozo y una sierra en la galería de arriba
    s.cosa("veneno", 19, 43, nombre="VenenoPozo", x_px=624, y_px=-25)
    s.cosa("sierra", 33, 7, nombre="SierraGaleria", x_px=1056, y_px=-1172,
           props=["TravelOffset = Vector2(128, 0)", "TravelSpeed = 110.0", "EndPause = 0.5"])
    s.cosa("jugador", 3, 43)
    s.salida("HaciaJefe", "oeste", 0, 43, ruta("MinaN13_Jefe"), (56, 19))
    s.salida("HaciaBosqueLobos6", "este", 39, 7, "res://scenes/world/Mapas/BosqueLobos6.tscn", mundo=(482, 260))
    return s


SALAS = [noria, capataz, contrapesos, antesala, jefe, montacargas]
