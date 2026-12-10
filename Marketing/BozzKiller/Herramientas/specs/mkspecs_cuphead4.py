"""Specs: Cuphead lote 4 (2026-12-09), Short17-21.
Fuente en INGLES: The Battle Bee "39 Things You Missed About Cuphead DLC" XL11rbIg0b8 (1080p, sin marca en esquinas;
ojo con sus placas negras con numero, memes (The Rock, hombre de traje 43.3-44.5 a la derecha x>1640), textos amarillos,
y una mancha negra borrosa en 303.8-304.2 / 307.0-307.4). Voces en Cuphead/voces4/<k>_f.mp3 (c17 atempo 1.03, c19 1.04).
Regla del usuario: nada de canales en espanol como fuente (lo acusaron de plagio)."""
import json
P = r"C:\Users\delfa\Desktop\Videojogo\Marketing\BozzKiller"
FONT = P[:-10] + r"Recursos\Fuentes\Anton-Regular.ttf"
SRC = P + r"\Descargas\XL11rbIg0b8\fuente.mp4"
W, Y, WY, YW = "white", "yellow", "white,yellow", "yellow,white"
fit = lambda t, d, **k: dict(dict(t=t, d=d, mode="fit", x=60, w=1800, y=0, h=1080), **k)
box = lambda t, d, x, y, w, h: dict(t=t, d=d, mode="box", x=x, y=y, w=w, h=h)
st = lambda t, d, x, y, w, h, z=0.15: dict(t=t, d=d, mode="still", x=x, y=y, w=w, h=h, zoom=z)

S = {
 "c17": ("Short17_SalchichasVaca", 7.6,
   [fit(64.95, 1.5), fit(302.5, 1.3), fit(304.3, 1.0), fit(307.5, 1.35, x=500, w=1420, y=100, h=900),
    fit(305.6, 1.3), fit(70.4, 1.15)],
   [["SABIAS QUE", W, 0, 0.46], ["LA VACA|SHERIFF", WY, 0.46, 1.35], ["DE CUPHEAD", W, 1.35, 1.9],
    ["TE DISPARA|SALCHICHAS", WY, 1.9, 3.3], ["Y LA LATA DICE", W, 3.3, 4.05], ["CIEN POR CIENTO|CARNE DE RES", WY, 4.05, 5.65],
    ["ESTA DISPARANDO|A SUS PRIMOS", WY, 5.65, 7.45]]),
 "c18": ("Short18_OsoHormiguero", 7.5,
   [fit(42.0, 1.6, w=1500), fit(43.6, 1.4, w=1500), fit(45.2, 1.3), fit(51.2, 1.6), fit(52.8, 1.6)],
   [["SABIAS QUE", W, 0, 0.47], ["EL OSO|HORMIGUERO", WY, 0.47, 1.4], ["DE CUPHEAD", W, 1.4, 1.93],
    ["ES EL|GUARDAESPALDAS", WY, 1.93, 2.88], ["DE LA MAFIA", Y, 2.88, 3.9], ["Y AL FINAL", W, 3.9, 4.6],
    ["SE COME A LOS|POLICIAS HORMIGA", WY, 4.6, 5.85], ["QUE VENIAN A|ARRESTARLOS", WY, 5.85, 7.4]]),
 "c19": ("Short19_SheriffBuscada", 7.6,
   [fit(65.0, 1.5), box(68.3, 0.85, 1095, 40, 576, 1024), st(68.9, 1.3, 1095, 40, 576, 1024),
    fit(84.1, 1.4), st(88.2, 1.2, 800, 60, 540, 960), fit(86.2, 1.35)],
   [["SABIAS QUE", W, 0, 0.43], ["LA SHERIFF|DE CUPHEAD", WY, 0.43, 1.5], ["TIENE UN CARTEL|DE SE BUSCA", WY, 1.5, 2.7],
    ["EN SU PROPIA|CARRETA", W, 2.7, 3.85], ["Y TE TIRA", W, 3.85, 4.42], ["ACEITE DE|SERPIENTE", Y, 4.42, 5.55],
    ["LA SHERIFF ES UNA|ESTAFADORA", WY, 5.55, 7.45]]),
 "c20": ("Short20_PerrosGuau", 6.9,
   [fit(29.8, 1.5), fit(31.6, 1.3), fit(37.0, 1.3), fit(33.3, 0.7), fit(35.15, 1.6), fit(38.3, 0.5)],
   [["SABIAS QUE", W, 0, 0.43], ["LOS PERRITOS|AVIADORES", WY, 0.43, 1.5], ["DE CUPHEAD", W, 1.5, 2.05],
    ["TE LADRAN|LETRAS", WY, 2.05, 3.1], ["SI LAS JUNTAS", W, 3.1, 4.1], ["DICEN BOW", Y, 4.1, 4.8],
    ["O WOW", Y, 4.8, 5.4], ["TE LADRAN|EN INGLES", WY, 5.4, 6.8]]),
 "c21": ("Short21_TarotSecta", 6.6,
   [fit(403.3, 1.3), fit(392.0, 1.2), fit(401.1, 1.2), fit(409.5, 1.1), fit(419.5, 1.8)],
   [["SABIAS QUE", W, 0, 0.43], ["MORTIMER|FREEZE", WY, 0.43, 1.28], ["TE TIRA CARTAS|DE TAROT", WY, 1.28, 2.5],
    ["EL SOL PROMETE|FELICIDAD", WY, 2.5, 3.78], ["Y LA LUNA|ES ENGAÑO", WY, 3.78, 4.87],
    ["ES EL LIDER|DE UNA SECTA", WY, 4.87, 6.4]]),
}
vdir = P + r"\Cuphead\voces4"
for k, (name, body, clips, caps) in S.items():
    d = dict(src=SRC, intro=P + r"\Plantillas\Intro_Cuphead.mp4", cats=P + r"\Plantillas\Gatitos_Cuphead.mp4", font=FONT,
             voice=vdir + rf"\{k}_f.mp3", out=P + rf"\Cuphead\{name}.mp4", body=body, clips=clips, caps=caps)
    json.dump(d, open(vdir + rf"\{k}.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("ok")
