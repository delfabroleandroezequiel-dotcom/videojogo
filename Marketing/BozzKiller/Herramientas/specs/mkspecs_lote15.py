"""Specs del lote 2026-12-21 (Mario 10-14, Cuphead 37-41, Silksong 04-08). Guiones y fuentes: lote15_datos.py.
Cada corte y cada subtitulo se escribe en tiempo de la VOZ ORIGINAL (la palabra que nombra la cosa); el script
aplica el atempo, el LEAD de 0.1 s y el retraso del corte. Asi se puede cambiar la velocidad sin rehacer nada."""
import json, os, subprocess
from lote15_datos import P, G, N, L, A, B, M, D, T, S as DATOS, box, fit, nes
BK = P + r"\BozzKiller"; FF = r"C:\Users\delfa\Downloads\ffmpeg.exe"
LEAD, RET = 0.1, 0.2
W, Y, WY, YW = "white", "yellow", "white,yellow", "yellow,white"
def still(s, t, x, y, w, h, zoom=0.12, **k): return dict(src=s, t=t, mode="still", x=x, y=y, w=w, h=h, zoom=zoom, **k)
strip = lambda *a, **k: still(*a, pad=True, padoff=-250, **k)
MINI = BK + r"\MarioClasico\voces3\miniatura.mp4"   # la JPG de T pasada a video: -ss no lee un JPG
SER = {"m": ("Mario", r"MarioClasico", "voces3"), "c": ("Cuphead", "Cuphead", "voces8"), "k": ("Silksong", "Silksong", "voces")}

# key: (atempo, cuerpo, [(inicio_en_voz, clip)], [(texto, color, inicio_en_voz)], fin_voz)
R = {
"m10": (1, 7.40, [(0, nes(20.0, 100)), (1.24, nes(38.5, 60)), (2.10, nes(1120.0, 200)), (3.45, strip(MINI, 0, 0, 0, 1280, 720, 0.06)), (4.97, nes(260.0, 130)), (6.10, nes(440.0, 130))],
  [("SABIAS QUE", W, 0), ("SUPER|MARIO BROS", WY, .53), ("PESA SOLO", W, 1.24), ("40|KILOBYTES", Y, 1.75), ("UNA|MINIATURA", WY, 3.29), ("DE YOUTUBE", W, 3.97), ("PUEDE PESAR", W, 4.43), ("50 VECES|MAS", Y, 4.96), ("QUE EL JUEGO|ENTERO", WY, 6.10)], 7.2),
"m11": (.97, 6.95, [(0, nes(60.0, 130)), (.74, still(G, 541.0, 830, 90, 510, 740)), (2.6, still(G, 542.5, 450, 60, 1010, 960, 0.05, pad=True, padoff=-420)), (4.0, still(G, 542.5, 440, 150, 350, 622)), (5.1, still(N, 1131.0, 190, 40, 248, 440))],
  [("SABIAS QUE", W, 0), ("UNA COPIA|SELLADA", WY, .57), ("DE|MARIO BROS", WY, 1.48), ("SE VENDIO POR", W, 2.11), ("2 MILLONES|DE DOLARES", Y, 2.70), ("EN 2021", W, 3.86), ("Y LA TUYA", W, 5.09), ("LA TIRO|TU MAMA", WY, 5.57)], 6.46),
"m12": (.96, 6.95, [(0, nes(317.7, 130)), (1.33, fit(G, 283.9, 385, 0, 1155, 1080)), (2.11, box(G, 285.0, 480, 100, 540, 960)), (3.17, box(G, 287.0, 640, 120, 540, 960)), (4.85, box(G, 288.7, 640, 120, 540, 960))],
  [("SABIAS QUE", W, 0), ("EN|MARIO BROS", WY, .59), ("HAY UN TRUCO", W, 1.33), ("PARA SALTAR|LA BANDERA", WY, 1.92), ("PERO MARIO", W, 3.17), ("QUEDA|CORRIENDO", WY, 3.68), ("PARA SIEMPRE", Y, 4.26), ("HASTA QUE", W, 5.01), ("SE ACABA|EL TIEMPO", WY, 5.37)], 6.41),
"m13": (1, 7.70, [(0, nes(440.0, 130)), (1.47, nes(1106.5, 130)), (3.47, nes(1108.0, 130)), (4.75, box(G, 232.8, 680, 100, 540, 960)), (5.75, nes(1109.5, 130)), (6.44, fit(G, 238.0, 200, 555, 1520, 490))],
  [("SABIAS QUE", W, 0), ("MARIO BROS", W, .67), ("TIENE NIVELES|REPETIDOS", WY, 1.22), ("EL CASTILLO", W, 2.84), ("5-4", Y, 3.47), ("ES EL MISMO", W, 4.12), ("QUE EL 2-4", Y, 4.65), ("PERO CON|MAS FUEGO", WY, 5.53), ("COPIAR|Y PEGAR", WY, 6.44)], 7.48),
"m14": (.94, 6.90, [(0, nes(340.0, 130)), (1.80, nes(360.0, 130)), (3.4, box(G, 370.5, 640, 120, 540, 960)), (4.72, still(G, 365.6, 712, 130, 490, 871))],
  [("SABIAS QUE", W, 0), ("CON UN CONTROL|ESPECIAL", WY, .52), ("SI APRIETAS", W, 1.8), ("IZQUIERDA|Y DERECHA", Y, 2.38), ("A LA VEZ", W, 3.26), ("BAJO EL AGUA", W, 3.56), ("A MARIO|LE SALEN", W, 4.33), ("TRES|PIERNAS", Y, 5.09)], 6.08),
"c37": (.95, 6.90, [(0, box(L, 1156.6, 380, 60, 574, 1020)), (1.31, box(L, 1153.45, 560, 0, 608, 1080)), (2.25, still(L, 1152.0, 610, 90, 400, 711, 0.15)), (3.45, still(L, 1155.5, 640, 0, 608, 1080)), (4.65, still(L, 1152.0, 1120, 90, 400, 711, 0.2))],
  [("SABIAS QUE HAY", W, 0), ("ADENTRO", W, .75), ("DE LA TAZA|DE CUPHEAD", WY, 1.11), ("NO ES LECHE", W, 2.25), ("NI CAFE", W, 2.90), ("SUS|CREADORES", WY, 3.45), ("DIJERON", W, 4.05), ("QUE ES|LA ESENCIA", WY, 4.43), ("DE SU ALMA", Y, 5.40)], 6.22),
"c38": (1, 7.30, [(0, box(L, 464.0, 330, 90, 380, 676)), (1.42, box(L, 874.4, 660, 150, 370, 658)), (3.85, box(L, 880.0, 260, 160, 400, 711)), (4.45, box(L, 881.0, 1130, 160, 400, 711)), (5.05, fit(L, 880.6, 240, 150, 1660, 720))],
  [("SABIAS QUE", W, 0), ("CUPHEAD", Y, .67), ("TIENE UN|FINAL MALO", WY, 1.11), ("SI LE ENTREGAS", W, 2.18), ("LAS ALMAS|AL DIABLO", WY, 2.79), ("CUPHEAD|Y MUGMAN", Y, 3.89), ("SE VUELVEN", W, 5.0), ("SUS|SIRVIENTES", WY, 5.47), ("PARA SIEMPRE", Y, 6.11)], 7.01),
"c39": (1, 7.10, [(0, box(D, 348.6, 140, 0, 600, 1066)), (2.3, fit(D, 351.3, 140, 0, 1640, 1080)), (3.45, still(D, 354.0, 640, 165, 330, 587)), (4.5, strip(D, 354.0, 290, 165, 1340, 750, 0.06)), (5.72, box(D, 352.0, 140, 0, 560, 995))],
  [("SABIAS QUE", W, 0), ("SALLY", Y, .57), ("LA ACTRIZ|DE CUPHEAD", WY, 1.09), ("EN SU|TERCERA FASE", WY, 2.14), ("SE PARECE A", W, 3.07), ("KEFKA", Y, 3.52), ("EL VILLANO DE", W, 4.03), ("FINAL|FANTASY 6", WY, 4.62), ("HASTA TIENE", W, 5.77), ("LAS ALAS", Y, 6.21)], 6.83),
"c40": (1, 7.05, [(0, box(L, 722.6, 1250, 100, 551, 980)), (1.3, fit(L, 725.35, 240, 0, 1680, 1080)), (2.72, box(L, 726.85, 400, 280, 450, 800)), (4.0, box(L, 729.0, 1300, 100, 551, 980)), (4.95, box(L, 731.05, 560, 20, 590, 1049))],
  [("SABIAS QUE", W, 0), ("EN CUPHEAD", Y, .52), ("SI TOCAS", W, 1.28), ("EL POLEN|DE LA FLOR", YW, 1.75), ("LA PANTALLA|SE MAREA", WY, 2.81), ("ES UN|HOMENAJE", W, 4.11), ("A LAS|PELUSAS", WY, 4.88), ("DE YOSHIS|ISLAND", Y, 5.43)], 6.73),
"c41": (.93, 6.75, [(0, box(D, 371.5, 330, 250, 467, 830)), (1.42, box(D, 371.5, 900, 60, 480, 853)), (2.2, box(D, 372.0, 1080, 90, 300, 533)), (3.35, still(D, 373.6, 690, 40, 520, 924)), (4.95, still(D, 373.6, 690, 400, 300, 533))],
  [("SABIAS QUE", W, 0), ("EN EL NIVEL|DEL PIRATA", WY, .55), ("DE CUPHEAD", W, 1.42), ("HAY UN|HOTEL IWERKS", WY, 2.0), ("ES UN|HOMENAJE", W, 3.13), ("AL HOMBRE", W, 3.84), ("QUE DIBUJO", W, 4.17), ("AL PRIMER|MICKEY MOUSE", WY, 4.56)], 5.9),
"k4": (.93, 6.90, [(0, fit(A, 281.25, 880, 375, 705, 705)), (1.25, box(A, 288.6, 500, 200, 495, 880)), (2.05, fit(A, 285.0, 600, 380, 900, 700)), (3.1, still(A, 299.2, 800, 330, 422, 750, 0.2)), (4.6, fit(A, 308.8, 640, 380, 700, 700)), (5.3, strip(A, 309.6, 640, 430, 520, 520, 0.15))],
  [("SABIAS QUE", W, 0), ("EN SILKSONG", Y, .52), ("LAS PULGAS", Y, 1.21), ("SE LLEVAN", W, 1.69), ("EL CADAVER|DE UN JEFE", YW, 2.1), ("EN SU|CARAVANA", WY, 3.02), ("Y AL FINAL", W, 4.06), ("LO ASAN", Y, 4.76), ("EN PLENA|FIESTA", WY, 5.17)], 6.08),
"k5": (.96, 7.0, [(0, fit(A, 525.0, 400, 390, 740, 690)), (1.45, fit(A, 526.0, 480, 440, 620, 620)), (2.83, fit(A, 526.95, 440, 450, 620, 620)), (3.75, fit(A, 529.9, 1300, 440, 620, 620)), (4.95, strip(A, 536.3, 1280, 450, 620, 620, 0.15))],
  [("SABIAS QUE", W, 0), ("TROBBIO", Y, .57), ("EL JEFE MAS|DRAMATICO", WY, 1.07), ("DE SILKSONG", W, 2.09), ("NO MUERE", Y, 2.83), ("CUANDO|LO VENCES", W, 3.22), ("SE HACE|EL MUERTO", WY, 4.03), ("Y ESPIA", Y, 4.91), ("A VER SI YA|TE FUISTE", W, 5.35)], 6.46),
"k6": (1.06, 7.90, [(0, strip(B, 398.3, 560, 360, 1000, 720)), (1.68, box(B, 398.0, 1050, 370, 399, 710)), (3.55, strip(B, 398.8, 640, 400, 680, 680)), (4.95, box(B, 405.2, 930, 470, 343, 610)), (6.7, strip(B, 407.5, 500, 460, 1000, 600))],
  [("SABIAS QUE", W, 0), ("EN SILKSONG", Y, .65), ("HAY UNA|MADRE", WY, 1.35), ("QUE TE PIDE|COMIDA", WY, 1.97), ("PARA|SUS HIJOS", W, 2.75), ("SI NO LA AYUDAS|A TIEMPO", WY, 3.74), ("SUS PROPIOS|HIJOS", WY, 5.0), ("SE LA COMEN", Y, 5.83), ("QUE LINDA|FAMILIA", WY, 6.87)], 8.1),
"k7": (1, 7.45, [(0, strip(B, 445.6, 240, 380, 700, 700)), (1.1, strip(B, 446.5, 270, 530, 480, 480)), (1.9, fit(M, 100.0, 660, 320, 740, 740)), (2.8, strip(B, 446.8, 240, 380, 700, 700, 0.2)), (4.0, fit(M, 105.2, 560, 300, 800, 780)), (5.24, fit(B, 448.6, 100, 350, 660, 660)), (6.0, fit(B, 449.4, 620, 400, 680, 680))],
  [("SABIAS QUE", W, 0), ("SILKSONG", Y, .6), ("ESCONDE|UN TRUCO", W, 1.15), ("DE|MARIO KART", WY, 1.87), ("SI CARGAS|LA CARRERA", WY, 2.76), ("JUSTO ANTES", W, 3.75), ("DE LA SALIDA", W, 4.32), ("HORNET SALE|DISPARADA", WY, 5.23), ("CON TURBO", Y, 6.5)], 7.24),
"k8": (1, 7.20, [(0, fit(A, 333.35, 550, 400, 680, 680)), (1.4, box(A, 335.75, 750, 333, 420, 747)), (2.4, strip(B, 84.5, 840, 240, 900, 520, 0.06)), (4.1, box(B, 87.4, 700, 360, 405, 720)), (5.2, box(B, 91.2, 700, 360, 405, 720)), (6.05, box(B, 93.7, 700, 360, 405, 720))],
  [("SABIAS QUE", W, 0), ("EN SILKSONG", Y, .54), ("DESPUES DE|LA CARCEL", WY, 1.21), ("LA CAPA|DE HORNET", W, 2.39), ("HUELE|A MOSCA", Y, 3.3), ("PARA QUITARLE|EL OLOR", W, 4.11), ("TIENES QUE|BAÑARTE", W, 5.14), ("DOS VECES", Y, 6.09)], 6.97),
}
if __name__ == "__main__":
    for k, (at, body, clips, caps, fin) in R.items():
        juego, carpeta, vd = SER[k[0]]
        v = rf"{BK}\{carpeta}\{vd}"
        subprocess.run([FF, "-v", "error", "-y", "-i", rf"{v}\{k}a.mp3", "-af", f"atempo={at}", "-b:a", "192k", rf"{v}\{k}_f.mp3"], check=True)
        cut = [0] + [round(t / at + RET, 2) for t, _ in clips[1:]] + [body]
        cl = [dict(c, d=round(b - a, 2)) for (_, c), a, b in zip(clips, cut, cut[1:])]
        ini = [c[2] for c in caps] + [fin]
        cp = [[t, col, round(a / at, 3), round(b / at, 3)] for (t, col, a), b in zip(caps, ini[1:])]
        assert fin / at + LEAD < body, k
        json.dump(dict(src=N, intro=rf"{BK}\Plantillas\Intro_{juego}.mp4", cats=rf"{BK}\Plantillas\Gatitos_{juego}.mp4",
                       font=P + r"\Recursos\Fuentes\Anton-Regular.ttf", voice=rf"{v}\{k}_f.mp3", out=rf"{BK}\{carpeta}\{DATOS[k][0]}.mp4",
                       body=body, clips=cl, caps=cp), open(rf"{v}\{k}.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print("ok", len(R))
