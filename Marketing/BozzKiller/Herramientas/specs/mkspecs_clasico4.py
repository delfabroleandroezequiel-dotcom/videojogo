"""Specs Short15-19 (Mario clasico, 2026-12-25). Tiempos en la VOZ ORIGINAL, como mkspecs_lote15. Guiones: MarioClasico/voces4/guiones.md"""
import json, subprocess
from mkspecs_lote15 import P, BK, FF, G, N, W, Y, WY, YW, LEAD, RET, box, fit, still, strip
V = BK + r"\MarioClasico\voces4"
NOM = {"q15": "Short15_HermanoMartillo", "q16": "Short16_KoopaEuropa", "q17": "Short17_KoopaCaminaEnElAire", "q18": "Short18_PlataformaAsesina", "q19": "Short19_OchoMilPuntos"}
R = {
"q15": (1.07, 7.80, [(0, box(G, 261.4, 1000, 120, 535, 951)), (2.22, box(G, 263.4, 1180, 300, 355, 631)), (3.58, fit(G, 263.3, 385, 0, 1150, 1080)), (5.55, box(G, 265.45, 950, 120, 535, 951)), (6.85, fit(G, 266.6, 385, 430, 800, 650))],
  [("SABIAS QUE", W, 0), ("EL HERMANO|MARTILLO", WY, .615), ("DE|MARIO BROS", W, 1.556), ("TIENE POCA|PACIENCIA", WY, 2.218), ("SI TE QUEDAS|ESPERANDO", W, 3.576), ("CASI|UN MINUTO", WY, 4.598), ("BAJA DE LOS|LADRILLOS", WY, 5.55), ("Y SALE A", W, 6.78), ("PERSEGUIRTE", Y, 7.221)], 8.17),
"q16": (1, 6.85, [(0, fit(G, 398.2, 800, 232, 770, 758)), (2.1, box(G, 402.4, 340, 215, 436, 775)), (4.435, fit(G, 408.0, 375, 235, 1155, 755)), (5.71, box(G, 411.0, 380, 215, 436, 775))],
  [("SABIAS QUE", W, 0), ("EN EL 8-2", Y, .766), ("DE|MARIO BROS", W, 1.324), ("SI TE QUEDAS|QUIETO", WY, 2.101), ("EL KOOPA", W, 2.949), ("TE SALTA|POR ENCIMA", WY, 3.32), ("PERO|EN EUROPA", WY, 4.435), ("LO MOVIERON", W, 5.062), ("Y TE MATA", Y, 5.712)], 6.5),
"q17": (1, 7.25, [(0, box(G, 319.5, 600, 100, 540, 960)), (2.0, still(G, 319.5, 862, 340, 292, 520)), (3.46, strip(G, 323.0, 450, 520, 700, 560, 0.2)), (4.6, fit(G, 327.3, 450, 520, 700, 560)), (5.828, fit(G, 328.7, 450, 520, 700, 560))],
  [("SABIAS QUE", W, 0), ("SI PISAS|DOS VECES", WY, .592), ("EN EL AIRE", W, 1.44), ("A UN KOOPA|ROJO", WY, 2.009), ("CON ALAS", Y, 2.786), ("QUEDA|FLOTANDO", WY, 3.46), ("Y CUANDO SALE", W, 4.342), ("DEL|CAPARAZON", WY, 4.981), ("CAMINA|POR EL AIRE", WY, 5.828)], 6.96),
"q18": (1, 7.35, [(0, box(G, 268.6, 620, 120, 540, 960)), (1.89, fit(G, 270.4, 560, 230, 800, 800)), (3.344, box(G, 273.6, 620, 120, 540, 960)), (4.667, fit(G, 276.1, 560, 230, 800, 800)), (5.9, box(G, 278.0, 620, 120, 540, 960))],
  [("SABIAS QUE", W, 0), ("EN EL 6-3", Y, .557), ("DE|MARIO BROS", W, 1.207), ("HAY UNA|PLATAFORMA", W, 1.892), ("ASESINA", Y, 2.67), ("CADA VEZ", W, 3.344), ("BAJA UN|POCO MAS", WY, 3.738), ("Y SI NO|TE BAJAS", W, 4.667), ("A TIEMPO", Y, 5.445), ("TE TIRA", W, 6.037), ("AL VACIO", Y, 6.362)], 7.1),
"q19": (1.07, 7.80, [(0, fit(G, 436.7, 400, 520, 700, 560)), (1.45, strip(G, 449.9, 400, 600, 560, 480, 0.2)), (3.3, fit(G, 447.9, 400, 520, 700, 560)), (4.6, fit(G, 449.05, 480, 640, 500, 440)), (5.828, fit(G, 409.9, 375, 235, 1155, 755)), (6.95, box(G, 411.2, 380, 215, 436, 775))],
  [("SABIAS QUE", W, 0), ("PATEAR UN|CAPARAZON", WY, .557), ("PUEDE DARTE", W, 1.451), ("8000|PUNTOS", Y, 2.148), ("TIENES QUE|PATEARLO", W, 3.123), ("JUSTO ANTES", Y, 3.947), ("DE QUE EL KOOPA|DESPIERTE", WY, 4.563), ("SI TE DEMORAS", W, 5.828), ("EL QUE PIERDE", W, 6.722), ("ERES TU", Y, 7.512)], 8.17),
}
for k, (at, body, clips, caps, fin) in R.items():
    subprocess.run([FF, "-v", "error", "-y", "-i", rf"{V}\{k}a.mp3", "-af", f"atempo={at}", "-b:a", "192k", rf"{V}\{k}_f.mp3"], check=True)
    cut = [0] + [round(t / at + RET, 2) for t, _ in clips[1:]] + [body]
    cl = [dict(c, d=round(b - a, 2)) for (_, c), a, b in zip(clips, cut, cut[1:])]
    ini = [c[2] for c in caps] + [fin]
    cp = [[t, col, round(a / at, 3), round(b / at, 3)] for (t, col, a), b in zip(caps, ini[1:])]
    assert fin / at + LEAD < body, k
    json.dump(dict(src=G, intro=BK + r"\Plantillas\Intro_Mario.mp4", cats=BK + r"\Plantillas\Gatitos_Mario.mp4", font=P + r"\Recursos\Fuentes\Anton-Regular.ttf",
                   voice=rf"{V}\{k}_f.mp3", out=rf"{BK}\MarioClasico\{NOM[k]}.mp4", body=body, clips=cl, caps=cp), open(rf"{V}\{k}.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("ok")
