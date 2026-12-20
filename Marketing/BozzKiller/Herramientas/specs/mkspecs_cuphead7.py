"""Specs: Cuphead lote 7 (2026-12-18), Short32-36. Todo de una fuente EN INGLES ya bajada:
  L = The Leaderboard "107 Cuphead Facts" 1xwGjvpAP4Y (escudo amarillo arriba-izq x<230 y<250;
      creditos "@SHADOWSERG" (Contra 655-663) y "@META EXPLORES TWITCH" (jefes cortados 851-859) arriba-der y<250).
Voces en Cuphead/voces7/<k>_f.mp3 (tomas: c32a, c33b, c34b, c35a, c36a)."""
import json
P = r"C:\Users\delfa\Desktop\Videojogo\Marketing\BozzKiller"
FONT = P[:-10] + r"Recursos\Fuentes\Anton-Regular.ttf"
L_ = P + r"\Descargas\1xwGjvpAP4Y\fuente.mp4"
W, Y, WY, YW = "white", "yellow", "white,yellow", "yellow,white"
crop = lambda t, d, x: dict(src=L_, t=t, d=d, mode="crop", x=x)
fit = lambda t, d, x=240, w=1680, y=0, h=1080: dict(src=L_, t=t, d=d, mode="fit", x=x, w=w, y=y, h=h)
box = lambda t, d, x, y, w, h: dict(src=L_, t=t, d=d, mode="box", x=x, y=y, w=w, h=h)
st = lambda t, d, x, y, w, h, z=0.12, pad=False: dict(src=L_, t=t, d=d, mode="still", x=x, y=y, w=w, h=h, zoom=z, pad=pad)
cut = lambda t, d, x=60, w=1800, y=240, h=840: fit(t, d, x, w, y, h)   # tramo con credito arriba-der

S = {
 "c32": ("Short32_KingDiceCalloway", 7.6,
   [fit(845.0, 1.2), fit(847.4, 1.5), crop(629.2, 1.7, 1050), st(642.0, 2.0, 560, 0, 608, 1080),
    box(845.3, 0.6, 700, 0, 520, 924), st(642.5, 0.6, 640, 20, 460, 818, 0.08)],
   [["SABIAS QUE", W, 0, 0.48], ["KING DICE", Y, 0.48, 1.22], ["EL JEFE|DEL CASINO", WY, 1.22, 2.08],
    ["DE CUPHEAD", W, 2.08, 2.72], ["ESTA BASADO EN", W, 2.72, 3.54], ["CAB|CALLOWAY", Y, 3.54, 4.52],
    ["UN CANTANTE|DE JAZZ", WY, 4.52, 5.34], ["DE LOS AÑOS 30", W, 5.34, 6.48], ["MIRA ESA|SONRISA", WY, 6.48, 7.5]]),
 "c33": ("Short33_CerdoWonderBoy", 7.5,
   [crop(644.1, 0.55, 600), fit(647.6, 2.35, 240, 1680, 0, 700), st(646.6, 1.2, 1342, 116, 490, 434, pad=True),
    st(649.6, 1.4, 560, 0, 1300, 600, pad=True), st(644.6, 0.55, 600, 0, 400, 711, 0.1),
    st(646.6, 0.55, 1460, 110, 260, 462, 0.1), st(651.1, 0.9, 1280, 10, 590, 440, pad=True)],
   [["SABIAS QUE", W, 0, 0.48], ["PORKRIND", Y, 0.48, 1.24], ["EL CERDO QUE|TE VENDE ARMAS", WY, 1.24, 2.42],
    ["EN CUPHEAD", W, 2.42, 3.06], ["ES UN HOMENAJE", W, 3.06, 3.66], ["AL CERDO|PIRATA", Y, 3.66, 4.36],
    ["DE WONDER|BOY 3", WY, 4.36, 5.48], ["MISMO|PARCHE", Y, 5.48, 6.52], ["MISMO|NEGOCIO", Y, 6.52, 7.4]]),
 "c34": ("Short34_HildaContra", 7.65,
   [fit(653.45, 1.15), fit(663.2, 1.7), fit(654.0, 1.15), fit(658.5, 1.8, 170, 1570, 260, 820),
    fit(661.0, 1.0, 170, 1570, 260, 820), fit(662.0, 0.85, 170, 1570, 260, 820)],
   [["SABIAS QUE", W, 0, 0.52], ["HILDA BERG", Y, 0.52, 1.46], ["LA DEL ZEPELIN|DE CUPHEAD", WY, 1.46, 2.78],
    ["SE TRANSFORMA EN|CONSTELACIONES", WY, 2.78, 4.04], ["IGUAL QUE|UN JEFE", W, 4.04, 4.9],
    ["DE CONTRA|HARD CORPS", Y, 4.9, 6.1], ["LAS MISMAS|ESTRELLAS", WY, 6.1, 7.55]]),
 "c35": ("Short35_MedusaBorrada", 7.1,
   [fit(838.0, 1.95, h=960), box(842.1, 1.35, 480, 20, 1060, 940), fit(840.0, 0.9, h=960),
    box(843.2, 1.75, 400, 0, 1000, 960), fit(840.9, 1.15, h=960)],
   [["SABIAS QUE", W, 0, 0.52], ["EN UNA DEMO|VIEJA", WY, 0.52, 1.4], ["DE CUPHEAD", W, 1.4, 1.94],
    ["HABIA UNA|MEDUSA GIGANTE", WY, 1.94, 3.22], ["EN EL BARCO|PIRATA", W, 3.22, 4.28],
    ["TENIA UNA|BOLITA ROSA", WY, 4.28, 5.24], ["PARA EL PARRY", W, 5.24, 5.94], ["Y LA|BORRARON", Y, 5.94, 7.0]]),
 "c36": ("Short36_JefesCortados", 7.55,
   [cut(851.6, 1.2), fit(845.7, 1.85), cut(855.4, 0.95), cut(853.2, 1.05), cut(856.4, 1.25),
    box(857.6, 1.25, 860, 250, 900, 700)],
   [["SABIAS QUE", W, 0, 0.48], ["CUPHEAD ESCONDE", W, 0.48, 1.18], ["JEFES|CORTADOS", Y, 1.18, 1.86],
    ["DEL CASINO|DE KING DICE", WY, 1.86, 3.16], ["UN PACHINKO", Y, 3.16, 3.96], ["UNO DE|RAYOS LASER", WY, 3.96, 5.14],
    ["Y EN EL ESCENARIO|TODAVIA DICE", W, 5.14, 6.26], ["PLACEHOLDER", Y, 6.26, 7.45]]),
}
vdir = P + r"\Cuphead\voces7"
for k, (name, body, clips, caps) in S.items():
    assert abs(sum(c["d"] for c in clips) - body) < 1e-6, (k, sum(c["d"] for c in clips))
    d = dict(src=L_, intro=P + r"\Plantillas\Intro_Cuphead.mp4", cats=P + r"\Plantillas\Gatitos_Cuphead.mp4", font=FONT,
             voice=vdir + rf"\{k}_f.mp3", out=P + rf"\Cuphead\{name}.mp4", body=body, clips=clips, caps=caps)
    json.dump(d, open(vdir + rf"\{k}.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("ok")
