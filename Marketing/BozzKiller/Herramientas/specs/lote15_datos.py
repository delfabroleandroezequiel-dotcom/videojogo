"""Lote 2026-12-21: 5 Mario (Short10-14), 5 Cuphead (Short37-41), 5 Silksong (Short04-08).
Guiones + planos. Fuentes EN INGLES. Las duraciones y subtitulos se ajustan cuando esten las voces.
  G Llennox G98T8f-IWpc (ventana 4:3 x385-1540, "#N" arriba-der) | N longplay K5yqXTh1IUw 512x480
  L The Leaderboard 1xwGjvpAP4Y (escudo arriba-izq x<230) | D DYKG 8PFg7zrFz34 (bordes de sprites x<135, x>1790)
  A Thienna "25 Amazing Details" FHOds2x3q4o | B Thienna "Another 33" Ewk0cTwAD34 (titulos propios arriba y<360,
    comentarios de YouTube pegados: esquivar) | M GameXplain MK8D -iD584Qxr5I (marca abajo-der)
  T miniatura PROPIA (Jefes olvidados de Mario)"""
P = r"C:\Users\delfa\Desktop\Videojogo\Marketing"
_d = lambda i: P + rf"\BozzKiller\Descargas\{i}\fuente.mp4"
G, N, L, A, B, M = map(_d, ("G98T8f-IWpc", "K5yqXTh1IUw", "1xwGjvpAP4Y", "FHOds2x3q4o", "Ewk0cTwAD34", "iD584Qxr5I"))
D = P + r"\BozzKiller\Descargas\8PFg7zrFz34\fuente1080.mp4"
T = P + r"\Canal\JefesOlvidadosMario\mini\Miniatura_Olvidados_A.jpg"
box = lambda s, t, x, y, w, h: dict(src=s, t=t, mode="box", x=x, y=y, w=w, h=h)
fit = lambda s, t, x, y, w, h, off=-250: dict(src=s, t=t, mode="fit", x=x, y=y, w=w, h=h, off=off)
nes = lambda t, x: box(N, t, x, 40, 248, 440)

S = {
# ---- MARIO ----
"m10": ("Short10_PesaMenosQueUnaFoto", "¿Sabías que Super Mario Bros pesa solo cuarenta kilobytes? Una miniatura de YouTube puede pesar cincuenta veces más que el juego entero.",
  [nes(20.0, 100), nes(38.5, 60), nes(1120.0, 200), fit(T, 0, 0, 0, 1280, 720), nes(260.0, 130), nes(440.0, 130)]),
"m11": ("Short11_DosMillones", "¿Sabías que una copia sellada de Mario Bros se vendió por dos millones de dólares en 2021? Y la tuya la tiró tu mamá.",
  [nes(60.0, 130), box(G, 541.0, 830, 90, 510, 740), fit(G, 542.5, 450, 60, 1010, 960), nes(320.0, 180), nes(1130.0, 190)]),
"m12": ("Short12_SaltarBandera", "¿Sabías que en Mario Bros hay un truco para saltar la bandera? Pero Mario queda corriendo para siempre, hasta que se acaba el tiempo.",
  [nes(320.0, 0), fit(G, 283.6, 385, 0, 1155, 1080), box(G, 285.0, 480, 100, 540, 960), box(G, 287.0, 640, 120, 540, 960), box(G, 290.5, 640, 120, 540, 960)]),
"m13": ("Short13_NivelesRepetidos", "¿Sabías que Mario Bros tiene niveles repetidos? El castillo cinco cuatro es el mismo que el dos cuatro, pero con más fuego. Copiar y pegar.",
  [nes(440.0, 130), nes(1108.0, 130), box(G, 233.0, 680, 100, 540, 960), nes(1109.0, 130), fit(G, 238.0, 200, 555, 1520, 490)]),
"m14": ("Short14_TresPiernas", "¿Sabías que con un control especial, si aprietas izquierda y derecha a la vez bajo el agua, a Mario le salen tres piernas?",
  [nes(340.0, 130), nes(360.0, 130), box(G, 370.5, 640, 120, 540, 960), box(G, 365.6, 712, 130, 490, 871)]),
# ---- CUPHEAD ----
"c37": ("Short37_QueHayEnLaTaza", "¿Sabías qué hay adentro de la taza de Cuphead? No es leche, ni café. Sus creadores dijeron que es la esencia de su alma.",
  [box(L, 1157.5, 380, 60, 574, 1020), box(L, 1154.2, 560, 0, 608, 1080), box(L, 470.0, 750, 400, 380, 676), box(L, 464.0, 330, 90, 380, 676), box(L, 1152.0, 1120, 90, 400, 711)]),
"c38": ("Short38_FinalMalo", "¿Sabías que Cuphead tiene un final malo? Si le entregas las almas al diablo, Cuphead y Mugman se vuelven sus sirvientes para siempre.",
  [box(L, 464.0, 330, 90, 380, 676), box(L, 875.0, 660, 150, 370, 658), box(L, 880.0, 260, 160, 400, 711), box(L, 881.0, 1130, 160, 400, 711), fit(L, 882.0, 240, 150, 1660, 720)]),
"c39": ("Short39_SallyKefka", "¿Sabías que Sally, la actriz de Cuphead, en su tercera fase se parece a Kefka, el villano de Final Fantasy seis? Hasta tiene las alas.",
  [box(D, 348.6, 140, 0, 600, 1066), box(D, 349.4, 760, 330, 420, 747), fit(D, 351.5, 140, 0, 1640, 1080), fit(D, 354.0, 290, 165, 1340, 750), box(D, 352.0, 140, 0, 560, 995)]),
"c40": ("Short40_PolenYoshi", "¿Sabías que en Cuphead, si tocas el polen de la flor, la pantalla se marea? Es un homenaje a las pelusas de Yoshi's Island.",
  [box(L, 722.6, 1250, 100, 551, 980), fit(L, 726.0, 240, 0, 1680, 1080), box(L, 727.0, 400, 280, 450, 800), box(L, 732.0, 290, 240, 470, 836), box(L, 729.0, 1300, 100, 551, 980)]),
"c41": ("Short41_HotelIwerks", "¿Sabías que en el nivel del pirata de Cuphead hay un hotel Iwerks? Es un homenaje al hombre que dibujó al primer Mickey Mouse.",
  [box(D, 371.5, 330, 250, 467, 830), box(D, 371.5, 900, 60, 480, 853), box(D, 372.0, 1080, 90, 300, 533), box(D, 373.6, 690, 40, 520, 924)]),
# ---- SILKSONG ----
"k4": ("Short04_PulgasAsado", "¿Sabías que en Silksong las pulgas se llevan el cadáver de un jefe en su caravana? Y al final, lo asan en plena fiesta.",
  [box(A, 282.5, 1080, 200, 495, 880), box(A, 286.0, 380, 80, 500, 889), box(A, 289.0, 500, 200, 495, 880), box(A, 299.0, 800, 330, 422, 750), box(A, 309.5, 760, 380, 394, 700)]),
"k5": ("Short05_TrobbioFinge", "¿Sabías que Trobbio, el jefe más dramático de Silksong, no muere cuando lo vences? Se hace el muerto, y espía a ver si ya te fuiste.",
  [box(A, 525.0, 540, 200, 495, 880), box(A, 527.0, 580, 300, 439, 780), box(A, 528.0, 560, 360, 405, 720), box(A, 530.8, 1500, 400, 382, 680), box(A, 536.3, 1420, 440, 360, 640)]),
"k6": ("Short06_MadreDevorada", "¿Sabías que en Silksong hay una madre que te pide comida para sus hijos? Si no la ayudas a tiempo, se la comen a ella.",
  [box(B, 399.2, 1050, 370, 399, 710), fit(B, 398.6, 560, 360, 1000, 720), box(B, 399.6, 800, 400, 382, 680), box(B, 405.5, 880, 440, 360, 640), fit(B, 407.5, 500, 460, 1000, 600)]),
"k7": ("Short07_TurboMarioKart", "¿Sabías que Silksong esconde un truco de Mario Kart? Si cargas la carrera justo antes de la salida, Hornet sale disparada con turbo.",
  [box(B, 447.0, 230, 300, 439, 780), box(M, 100.0, 760, 0, 608, 1080), box(M, 106.0, 656, 0, 608, 1080), box(B, 448.6, 230, 300, 439, 780), box(B, 449.0, 60, 240, 472, 840), box(B, 449.6, 700, 300, 439, 780)]),
"k8": ("Short08_HueleAMosca", "¿Sabías que en Silksong, después de la cárcel, la capa de Hornet huele a mosca? Para quitarle el olor, tienes que bañarte dos veces.",
  [box(A, 334.3, 620, 400, 382, 680), box(A, 336.0, 700, 300, 420, 747), fit(B, 84.5, 840, 240, 900, 520), box(B, 87.4, 700, 360, 405, 720), box(B, 91.2, 700, 360, 405, 720), box(B, 94.2, 700, 360, 405, 720)]),
}
