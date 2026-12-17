"""La guarida de la araña y la sala de Capulino, rehechas con la grilla de la Mina Nueva (2026-12-16).
La geometría sale de acá; la pelea, la cinemática, el derrumbe y los NPC se injertan de las salas
viejas con tools/salas/injertar_arana.py (que también traslada sus posiciones). Ver DisenoNiveles §6l.
usar: SALAS_MOD=salas_arana python exportar.py <dir> / verificar.py <dir>"""
from sala import Sala

CARPETA = "res://scenes/world/Mapas/"
ZONA = "GUARIDA DE LA ARAÑA"


def ruta(n):
    return CARPETA + n + ".tscn"


# ───────────────────────────── AntesalaArana ─────────────────────────────
# Abrís la compuerta de los candados en InteriorCueva7 y caés por el pozo: 40 filas sin una luz,
# a oscuras. Abajo, una galería cuadrada y vacía con la hoguera (el último descanso antes de la
# araña) y, al este, el túnel que entra a la arena. No se vuelve a subir: el pozo es de ida.
def antesala():
    s = Sala("AntesalaArana", 24, 40, 28)
    s.aire(4, 0, 7, 17)                                      # el pozo, a oscuras (~3,5 s de caída)
    s.aire(2, 18, 21, 27)                                    # la galería, piso 28 (320 px de alto: entra un marco de mina)
    s.piso(22, 23, 28, 23)                                   # túnel a la arena
    s.cosa("hoguera", 13, 27)
    s.cosa("jugador", 6, 1)
    s.llegadas = [(6, 27)]                                   # donde se cae desde la compuerta
    s.salida("HaciaArena", "este", 23, 27, ruta("SpiderBossArena"), (4, 11))  # al este de la niebla
    return s


# ───────────────────────────── SpiderBossArena ─────────────────────────────
# Túnel alto desde la antesala (hoguera) → cornisa de Alathea sobre la caverna → dos tablones al piso
# de la arena. La araña está enterrada bajo el derrumbe del este, que tapa el túnel a la sala de
# Capulino. Piso plano (es arena) y techo alto con voladizos: en la fase 3 se tira desde arriba.
# Secreto: el muro rajado bajo la cornisa, al pie de los tablones.
def arena():
    s = Sala("SpiderBossArena", 84, 26, 9)
    s.piso(0, 11, 12, 7)                                     # túnel desde la antesala
    s.piso(12, 19, 16, 9)                                    # la cornisa (Alathea)
    s.roca(12, 14, 13, 15)                                   # escalón de vuelta al túnel
    s.aire(20, 5, 60, 21)                                    # la caverna, piso 22
    s.roca(20, 5, 25, 8)                                     # voladizo sobre la cornisa
    s.roca(34, 5, 37, 6); s.roca(45, 5, 47, 7); s.roca(53, 5, 57, 6)   # techo con forma
    s.tablon(20, 23, 18); s.tablon(24, 27, 20)               # de la arena a la cornisa
    s.aire(61, 10, 66, 21)                                   # detrás del derrumbe (techo bajo: no se salta)
    s.aire(67, 15, 71, 21)
    s.piso(72, 83, 22, 17)                                   # túnel a la sala de Capulino
    # secreto: bajo la cornisa, cara al este
    s.aire(18, 19, 19, 21); s.aire(15, 19, 17, 21)
    s.cosa("secreto", 18, 21, alto=3, ancho=2, cara=1, id="arana_secreto", tapa=[(18, 19, 19, 21), (15, 19, 17, 21)])
    s.cosa("cofre", 15, 21, oro=250, nombre="CofreSecreto")
    s.cosa("jugador", 2, 11)
    s.salida("HaciaAntesala", "oeste", 0, 11, ruta("AntesalaArana"), (20, 27))
    s.salida("ToHabitacionRecompensaSpider", "este", 83, 21, ruta("HabitacionRecompensaSpider"), (3, 25))
    return s


# ───────────────────────────── HabitacionRecompensaSpider ─────────────────────────────
# La despensa de la araña, donde estaba Capulino. Abajo, la caverna con Capulino junto a la salida
# este (a la mina). La subida al Árbol 2_7 va en escalera por piezas distintas (repisa, tablón,
# montículo, losa, tablón, cornisa) y sigue por la escalera de mina del pozo. Quien baja del Árbol
# cae al pozo. Secreto: la pared rajada del pozo, con un cofre.
def recompensa():
    s = Sala("HabitacionRecompensaSpider", 48, 32, 26)
    s.piso(0, 7, 26, 21)                                     # túnel desde la arena
    s.aire(8, 8, 43, 25)                                     # la caverna, piso 26
    s.piso(44, 47, 26, 21)                                   # túnel a la mina
    s.aire(38, 0, 43, 7)                                     # pozo al Árbol 2_7
    s.roca(8, 8, 20, 10); s.roca(24, 8, 28, 9)               # techo bajo al oeste
    s.roca(8, 20, 13, 21)                                    # repisa oeste
    s.tablon(15, 18, 22)
    s.roca(20, 24, 23, 25)                                   # montículo
    s.roca(30, 25, 32, 25)                                   # lomo
    s.tablon(15, 20, 18)
    s.roca(22, 16, 30, 17)                                   # losa del medio
    s.tablon(31, 35, 14)
    s.roca(36, 12, 43, 13)                                   # cornisa al pie del pozo
    s.escalera(40, 0, 11)                                    # escalera de mina por el pozo
    s.roca(42, 6, 43, 6)                                     # repisa del secreto, al lado de la escalera
    # secreto: pared rajada al este del pozo, a la altura de la repisa de la fila 6
    s.aire(44, 3, 45, 5); s.aire(46, 3, 47, 5)
    s.cosa("secreto", 44, 5, alto=3, ancho=2, id="recompensa_arana_secreto", tapa=[(44, 3, 45, 5), (46, 3, 47, 5)])
    s.cosa("cofre", 46, 5, oro=300, nombre="CofreSecreto")
    s.cosa("jugador", 3, 25)
    s.salida("ToSpiderBossArena", "oeste", 0, 25, ruta("SpiderBossArena"), (81, 21))
    s.salida("ToNixTest", "arriba", 40, 0, "res://scenes/world/Mapas/Arbol1/InteriorArbolBosqueLobos2_7.tscn", mundo=(-661.376, -408))
    s.salida("HaciaBocamina", "este", 47, 25, "res://scenes/world/Mapas/MinaNueva/MinaN01_Bocamina.tscn", mundo=(144, -360))  # boca de la Mina Nueva
    return s


SALAS = [antesala, arena, recompensa]
