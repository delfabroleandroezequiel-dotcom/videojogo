"""La carrera de vagoneta (2026-12-18, greybox): un solo mapa largo después del Capataz (N10) y antes
de los Contrapesos (N11). Todo horizontal, sin vías en diagonal: baja en tres escalones (la vía se
corta y la vagoneta cae en marcha sobre la de abajo). Velocidad constante 560 px/s ≈ 3 minutos.
  Escalón 1 (~1 min): vigas bajas (agacharse), escombros (saltar con la vagoneta), murciélagos.
  Escalón 2 (~1 min): debajo corre el veneno; géiseres que salen de él (saltar). En el medio, una
      cortina de veneno sobre tu vía: saltá a la vagoneta que corre en la vía de arriba y volvé a
      bajar antes de que esa vía se corte.
  Escalón 3 (~1 min): la serpiente sale del veneno y te persigue; pegale para alejarla. Si te
      alcanza te come.
Un punto de control al empezar cada escalón. Ver DisenoNiveles (carrera de vagoneta).
usar: SALAS_MOD=salas_carrera python exportar.py <dir>"""
import random
from sala import Sala, T

CARPETA = "res://scenes/world/Mapas/MinaNueva/"


def ruta(n):
    return CARPETA + n + ".tscn"


_R = "res://scenes/world/Rehusables/"
EXTRA = {
    "carrera": ("PackedScene", _R + "CarreraVagoneta.tscn", "Carrera", 0, "."),
    "control": ("PackedScene", _R + "PuntoControlVagoneta.tscn", "PuntoControl", 0, "Carrera"),
    "viga": ("PackedScene", _R + "ObstaculoCarrera.tscn", "Viga", 0, "Trampas"),
    "piedras": ("PackedScene", _R + "ObstaculoCarrera.tscn", "Escombro", 0, "Trampas"),
    "geiser": ("PackedScene", _R + "GeiserVeneno.tscn", "Geiser", 0, "Trampas"),
    "serpiente": ("PackedScene", "res://scenes/world/Enemigos/SerpienteCarrera.tscn", "Serpiente", 0, "Enemigos"),
}

# Filas: la vía de cada escalón apoya en el borde de arriba de su fila de piso.
F1, F2, F3 = 14, 24, 34
TECHO = 9                    # filas de aire sobre cada vía (288 px)
VENENO = 6                   # el veneno empieza 6 filas debajo de la vía (≈198 px)
VEL = 560                    # px/s (2026-12-19: más rápido, era 300; después 420, "más aún")
K = VEL / 300                # todo lo que va a lo largo de la vía se diseñó a 300 px/s: se estira
                             # por K para que los tiempos (ritmo de obstáculos, duración) sigan iguales


def c(n):
    return round(n * K)


ANCHO_ESCALON = c(560)       # ≈ 60 s por escalón
CAIDA = 10                   # celdas que dura cada caída (320 px; a esta velocidad, ~0.6 s en el aire)

X0 = 8                       # donde arranca la vagoneta
D1 = X0 + ANCHO_ESCALON      # fin del escalón 1 / empieza la caída
E2 = D1 + CAIDA              # empieza el escalón 2
D2 = E2 + ANCHO_ESCALON
E3 = D2 + CAIDA
FIN = E3 + ANCHO_ESCALON + 4  # fin de la vía (estación)
W = FIN + 30
H = F3 + VENENO + 3

VIA = "VagonetaCarrera"
VIGA_ALTO = TECHO * T - 74   # de la viga al techo


def x_px(cx):
    return cx * T + T // 2


def carrera():
    s = Sala("MinaN10b_Carrera", W, H, F1)
    # ── escalón 1: galería con techo, la vía sobre el piso ──
    s.piso(0, D1 - 1, F1, F1 - TECHO)
    # ── caída 1 + escalón 2: la vía va sobre el veneno ──
    s.aire(D1, F1 - TECHO, E2 + 1, F2 - TECHO - 1)
    s.aire(D1, F2 - TECHO, D2 - 1, F2 + VENENO + 1)
    s.roca(D1, F2 + VENENO + 2, D2 - 1, F2 + VENENO + 2)
    s.cosa("acido", D1, F2 + VENENO, nombre="Veneno2", hasta=D2 - 1, hondo=2)
    # ── caída 2 + escalón 3 ──
    s.aire(D2, F2 - TECHO, E3 + 1, F3 - TECHO - 1)
    s.aire(D2, F3 - TECHO, W - 1, F3 + VENENO + 1)
    s.roca(D2, F3 + VENENO + 2, W - 1, F3 + VENENO + 2)
    s.cosa("acido", D2, F3 + VENENO, nombre="Veneno3", hasta=FIN - 6, hondo=2)
    # estación de llegada: piso firme al final de la vía
    s.roca(FIN - 5, F3, W - 1, F3 + VENENO + 2)

    puntos = [(X0, F1), (D1, F1), (E2, F2), (D2, F2), (E3, F3), (FIN, F3)]
    s.cosa("via", X0, F1 - 1, nombre=VIA, puntos=puntos, extra=[
        f"StartSpeed = {VEL}.0", f"MinSpeed = {VEL}.0", f"MaxSpeed = {VEL}.0", "Friction = 0.0", "BoardDelay = 0.8",
        "SaltaConJinete = true", "ImpulsoSaltoJinete = 470.0", "ReturnWhenEmpty = false", "JineteFijo = true",
        "TramosCaida = PackedInt32Array(1, 3)"])

    # El controlador va antes que sus puntos de control (son sus hijos).
    s.cosa("carrera", 0, F1 - 1, dx=-T // 2, nombre="Carrera", props=[
        f'Vagoneta = NodePath("../Objetos/{VIA}")', 'Paralela = NodePath("../Objetos/VagonetaParalela")',
        'Cortina = NodePath("../Trampas/Cortina")'])
    for i, (cx, fila) in enumerate([(X0 + 6, F1), (E2 + 2, F2), (E3 + 2, F3)], 1):
        s.cosa("control", cx, fila - 1, nombre=f"PuntoControl{i}")

    rng = random.Random(18122026)
    viga = lambda cx, fila: s.cosa("viga", cx, fila - 1, props=["Tipo = 0", f"AltoTecho = {VIGA_ALTO}"])
    piedras = lambda cx, fila: s.cosa("piedras", cx, fila - 1, props=["Tipo = 1"])

    def geiser(cx, fila, nombre=None, **p):
        # La columna ya está arriba ~0.8 s antes de que llegues y queda hasta que pasaste: se lee como
        # un obstáculo parado que saltás a tiempo (subiendo justo al llegar no había tiempo de reacción).
        q = dict(Aviso=1.0, Adelanto=round(0.8 * VEL), Duracion=1.4)
        q.update(p)
        props = [f"Profundidad = {VENENO * T + 6}", f"VelocidadCarrera = {VEL}"]
        props += [f"{k} = {v}" for k, v in q.items()]
        s.cosa("geiser", cx, fila - 1, props=props, **({"nombre": nombre} if nombre else {}))

    # ── escalón 1: aprender a agacharse y a saltar, después más seguido ──
    x = X0 + c(40)
    tipo = 0
    while x < X0 + c(160):                                  # de a uno, alternados
        (viga if tipo == 0 else piedras)(x, F1); tipo ^= 1; x += c(24)
    while x < X0 + c(330):                                  # más seguido, mezclados
        (viga if rng.random() < 0.5 else piedras)(x, F1); x += c(rng.choice((14, 16, 18)))
    while x < X0 + c(460):                                  # combinaciones: viga y enseguida escombro
        viga(x, F1); piedras(x + c(8), F1); x += c(22)
    while x < D1 - c(12):                                   # el final, rápido
        (viga if rng.random() < 0.5 else piedras)(x, F1); x += c(rng.choice((10, 11, 12)))
    for cx in (X0 + c(230), X0 + c(250), X0 + c(390), X0 + c(410), X0 + c(520)):
        s.cosa("murcielago", cx, F1 - 6)

    # ── escalón 2: géiseres desde el veneno ──
    x = E2 + c(24)
    while x < E2 + c(200):                                  # de a uno
        geiser(x, F2); x += c(rng.choice((15, 17, 19)))
    # Cambio de vía: la vía de arriba (3 filas más alta) con su vagoneta, que corre a la par; sobre
    # la tuya, una cortina de veneno que no se salta. La de arriba se corta: volvé a bajar antes.
    ya, yb = E2 + c(215), E2 + c(335)
    s.cosa("via", ya, F2 - 4, nombre="VagonetaParalela", puntos=[(ya, F2 - 3), (yb, F2 - 3)], extra=[
        f'Acompanar = NodePath("../{VIA}")', f"StartSpeed = {VEL}.0", f"MinSpeed = {VEL}.0", f"MaxSpeed = {VEL}.0",
        "Friction = 0.0", "SaltaConJinete = true", "ReturnWhenEmpty = false", "CaeAlFinal = true"])
    ca, cb = ya + c(30), yb - c(30)
    geiser((ca + cb) // 2, F2, nombre="Cortina", Ancho=(cb - ca) * T, Alto=110, Aviso=2.0, Duracion=(cb - ca) * T / VEL + 1.5,
           Adelanto=(cb - ca) * T // 2 + 150)
    x = yb + c(15)
    while x < D2 - c(14):                                   # de a dos
        geiser(x, F2)
        if rng.random() < 0.6:
            geiser(x + 4, F2)                               # pegados: se pasan los dos de un salto
        x += c(rng.choice((18, 20, 22)))
    for cx in (E2 + c(120), E2 + c(140), E2 + c(400), E2 + c(470)):
        s.cosa("murcielago", cx, F2 - 6)

    # ── escalón 3: la serpiente, y algo para esquivar mientras le pegás ──
    s.cosa("serpiente", E3 + 10, F3 - 1, props=[
        f'Vagoneta = NodePath("../../Objetos/{VIA}")', f"ActivarEnX = {x_px(E3 + c(20))}", f"RetirarEnX = {x_px(FIN - c(25))}",
        f"ProfundidadVeneno = {VENENO * T + 6}"])
    x = E3 + c(60)
    while x < FIN - c(30):
        r = rng.random()
        if r < 0.45:
            geiser(x, F3)
        elif r < 0.75:
            piedras(x, F3)
        else:
            viga(x, F3)
        x += c(rng.choice((24, 28, 32)))

    s.cosa("jugador", 3, F1 - 1)
    s.salida("HaciaCapataz", "oeste", 0, F1 - 1, ruta("MinaN10_Capataz"), mundo=(1936, -168))
    s.salida("HaciaContrapesos", "este", W - 1, F3 - 1, ruta("MinaN11_Contrapesos"), mundo=(112, -40))
    return s


SALAS = [carrera]
