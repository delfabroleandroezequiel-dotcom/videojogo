"""Planos de "Las 7 peleas del DLC de Silksong" (Bozz Killer). Párrafos [01]..[11] de Voz/tiempos.json.
Cada plano = (fuente, inicio_s); build.py reparte la duración del párrafo en partes iguales.
Fuentes: S = Sirloin y_038NYC5uM (todas las peleas), H = HarryNinetyFour t_k95EOymRM (pesca y Plasmidia), T = tráiler oficial.
Tiempos medidos en las hojas de BozzKiller/Descargas/<id>/. Evitar flashes blancos en S 1150 y S 1382."""

# Intro (cold open con el tráiler): planos (fuente, inicio, duración); audio del tráiler desde INTRO_AUDIO
INTRO = []  # 2026-12-15: el usuario la sacó, arranca directo con la voz
INTRO_AUDIO = 42.8

PARRAFOS = {
    # [01] gancho: hay que ir a pescar → las siete peleas
    1: [('H', 174), ('H', 177), ('H', 180), ('H', 199), ('H', 205.5), ('S', 100), ('S', 1035), ('S', 1290)],
    # [02] aviso y mapa
    2: [('T', 7.5), ('T', 11), ('S', 850), ('S', 1000)],
    # [03] Blueblood 1
    3: [('S', 502), ('S', 505), ('S', 508), ('S', 511), ('S', 514), ('S', 518), ('S', 522), ('S', 526), ('S', 530), ('S', 537)],
    # [04] Abersham 1 (The Salty Shell)
    4: [('S', 284), ('S', 288), ('S', 293), ('S', 298), ('S', 303), ('S', 308), ('S', 313), ('S', 318), ('S', 323), ('S', 330)],
    # [05] Plasmalax
    5: [('S', 50), ('S', 55), ('S', 62), ('S', 75), ('S', 92), ('S', 108), ('S', 128), ('S', 145), ('S', 168), ('S', 200),
        ('S', 228), ('S', 237)],
    # [06] Abersham 2 (The Pillars)
    6: [('S', 340), ('S', 349), ('S', 355), ('S', 362), ('S', 368), ('S', 375), ('S', 382), ('S', 390), ('S', 400),
        ('S', 410), ('S', 420), ('S', 428), ('S', 436)],
    # [07] Dreadclaw (tanda de enemigos y pelea)
    7: [('S', 630), ('S', 640), ('S', 650), ('S', 671), ('S', 682), ('S', 695), ('S', 710), ('S', 730), ('S', 750),
        ('S', 770), ('S', 800)],
    # [08] Blueblood 2, jefe final
    8: [('S', 953), ('S', 962), ('S', 975), ('S', 990), ('S', 1005), ('S', 1020), ('S', 1032), ('S', 1045), ('S', 1055),
        ('S', 1065), ('S', 1080)],
    # [09] Plasmidia
    9: [('H', 176), ('H', 181), ('S', 1256), ('S', 1262), ('S', 1275), ('S', 1290), ('S', 1305), ('S', 1320), ('S', 1340),
        ('S', 1360), ('S', 1395), ('S', 1410), ('S', 1440)],
    # [10] comparación: montaje de todo el DLC
    10: [('S', 70), ('S', 300), ('S', 520), ('S', 360), ('S', 700), ('S', 1000), ('S', 1050), ('S', 1270), ('S', 1300),
         ('S', 1330), ('S', 1425)],
    # [11] cierre: la caña de pescar
    11: [('H', 175), ('H', 179), ('H', 183), ('S', 1452), ('H', 197), ('T', 53)],
}

# Respiros: (antes del párrafo, fuente, inicio, duración) con el audio del juego: el cartel con el nombre de cada jefe
RESPIROS = [
    (3, 'S', 499.3, 3.0),
    (4, 'S', 280.0, 3.0),
    (5, 'S', 44.0, 3.5),
    (6, 'S', 344.5, 3.0),
    (7, 'S', 666.5, 3.0),
    (8, 'S', 950.0, 3.0),
    (9, 'H', 195.0, 3.5),
]

# Cama de música = audio del juego de cada pelea: (fuente, desde_párrafo, hasta_párrafo, inicio)
MUSICA = [('S', 1, 2, 1262), ('S', 3, 3, 505), ('S', 4, 4, 285), ('S', 5, 5, 50), ('S', 6, 6, 350), ('S', 7, 7, 670),
          ('S', 8, 8, 955), ('S', 9, 9, 1258), ('S', 10, 11, 1290)]

# [TEXTO]: (párrafo, palabra de la frase donde aparece, texto)
TEXTOS = [(1, 'pescar', 'IR A PESCAR'), (3, 'tocarlo', 'SIN TOCARLO'), (4, 'Beastfly otra', '¿OTRA VEZ?'), (5, 'pobo', 'POGO'),
          (6, 'otra vez', 'OTRA VEZ'), (7, 'tu bot', 'TE LEE'), (8, 'cielo', 'DEL CIELO'), (9, 'scaras de golpe', '3 MÁSCARAS'),
          (10, 'parejas', '6 PAREJAS, 1 MONSTRUO'), (11, 'buscas', 'SOLO SI LO BUSCAS')]
