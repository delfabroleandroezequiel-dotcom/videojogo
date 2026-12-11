"""Specs: Cuphead lote 5 (2026-12-10), Short22-26. Datos elegidos por solidez (secretos reales / referencias claras).
Fuentes EN INGLES:
  W = Wildfire "All Secret Boss Phases" ZLFwhGHA-tI (1080p30, limpio; HUD chico abajo-izq).
  L = The Leaderboard "107 Cuphead Facts" 1xwGjvpAP4Y (1080p30; escudo amarillo con numero arriba-izq x<230,
      creditos "@CANAL" arriba-der en algunos tramos: 544-547, 899-908, 887-889).
  D = Did You Know Gaming 8PFg7zrFz34 (720p60 -> fuente1080.mp4; bordes de sprites a los lados x<140 y x>1780,
      "FOOTAGE BY" abajo-der).
Voces en Cuphead/voces5/<k>_f.mp3 (c24 atempo 1.06; c22 regenerada sin "en la pelea final")."""
import json
P = r"C:\Users\delfa\Desktop\Videojogo\Marketing\BozzKiller"
FONT = P[:-10] + r"Recursos\Fuentes\Anton-Regular.ttf"
W_ = P + r"\Descargas\ZLFwhGHA-tI\fuente.mp4"
L_ = P + r"\Descargas\1xwGjvpAP4Y\fuente.mp4"
D_ = P + r"\Descargas\8PFg7zrFz34\fuente1080.mp4"
W, Y, WY, YW = "white", "yellow", "white,yellow", "yellow,white"
crop = lambda src, t, d, x: dict(src=src, t=t, d=d, mode="crop", x=x)
fit = lambda src, t, d, x=60, w=1800, y=0, h=1080: dict(src=src, t=t, d=d, mode="fit", x=x, w=w, y=y, h=h)
box = lambda src, t, d, x, y, w, h: dict(src=src, t=t, d=d, mode="box", x=x, y=y, w=w, h=h)
st = lambda src, t, d, x, y, w, h, z=0.15: dict(src=src, t=t, d=d, mode="still", x=x, y=y, w=w, h=h, zoom=z)

S = {
 "c22": ("Short22_RabanoSecreto", 7.0,
   [crop(W_, 5.0, 1.95, 1290), crop(W_, 23.2, 1.45, 656), crop(W_, 30.0, 1.7, 656),
    box(W_, 32.4, 1.9, 380, 220, 480, 853)],
   [["SABIAS QUE", W, 0, 0.47], ["EL PRIMER JEFE|DE CUPHEAD", WY, 0.47, 1.93], ["TIENE UN ENEMIGO|SECRETO", WY, 1.93, 3.42],
    ["SI NO LE DISPARAS|A LA CEBOLLA", WY, 3.42, 5.04], ["APARECE UN|RABANO FURIOSO", WY, 5.04, 6.75]]),
 "c23": ("Short23_BlancoNegro", 7.4,
   [crop(L_, 912.3, 2.8, 640), st(L_, 910.3, 2.3, 250, 0, 608, 1080), st(L_, 913.4, 2.3, 700, 0, 608, 1080)],
   [["SABIAS QUE", W, 0, 0.4], ["EN CUPHEAD|PUEDES VER TODO", W, 0.4, 1.75], ["EN BLANCO|Y NEGRO", Y, 1.75, 2.78],
    ["TIENES QUE PASAR|TODOS LOS NIVELES", W, 2.78, 4.25], ["DE PLATAFORMAS", Y, 4.25, 5.1],
    ["SIN DISPARAR", Y, 5.1, 5.95], ["NI UNA|SOLA VEZ", WY, 5.95, 7.15]]),
 "c24": ("Short24_DiabloBison", 7.65,
   [crop(L_, 776.95, 1.75, 716), fit(D_, 440.2, 1.85, x=500, w=920), st(D_, 444.6, 1.6, 140, 40, 560, 996),
    fit(D_, 446.2, 2.45, x=160, w=1600)],
   [["SABIAS QUE", W, 0, 0.38], ["CUANDO EL DIABLO|DE CUPHEAD", WY, 0.38, 1.56], ["TE MATA", Y, 1.56, 2.28],
    ["TE DICE LA|MISMA FRASE", WY, 2.28, 3.28], ["QUE M. BISON", Y, 3.28, 4.02], ["EN STREET|FIGHTER 2", WY, 4.02, 5.25],
    ["CUALQUIERA QUE|SE ME OPONGA", WY, 5.25, 6.4], ["SERA|DESTRUIDO", WY, 6.4, 7.5]]),
 "c25": ("Short25_DragonMegaMan", 7.5,
   [crop(L_, 549.0, 1.55, 1312), crop(D_, 356.8, 1.75, 400), crop(L_, 553.6, 1.6, 1312), crop(L_, 550.9, 2.6, 260)],
   [["SABIAS QUE", W, 0, 0.39], ["EL DRAGON|DE CUPHEAD", WY, 0.39, 1.55], ["ES UN HOMENAJE|DIRECTO", WY, 1.55, 2.7],
    ["AL DRAGON DE|MEGA MAN 2", WY, 2.7, 3.98], ["Y AL PRINCIPIO|IBA A ESCUPIR", W, 3.98, 5.4],
    ["NOTAS|MUSICALES", WY, 5.4, 6.32], ["EN VEZ|DE FUEGO", WY, 6.32, 7.3]]),
 "c26": ("Short26_TorreMaqueta", 7.5,
   [crop(L_, 566.5, 1.9, 640), crop(L_, 569.0, 1.2, 640), crop(L_, 561.5, 2.1, 640), crop(L_, 579.0, 2.3, 680)],
   [["SABIAS QUE", W, 0, 0.42], ["LA TORRE|DEL DRAGON", WY, 0.42, 1.9], ["NO ESTA|DIBUJADA", WY, 1.9, 3.1],
    ["ES UNA|MAQUETA REAL", WY, 3.1, 4.25], ["DE CASI|UN METRO", WY, 4.25, 5.24], ["Y LE SACARON", W, 5.24, 5.9],
    ["180 FOTOS", Y, 5.9, 7.3]]),
}
vdir = P + r"\Cuphead\voces5"
for k, (name, body, clips, caps) in S.items():
    d = dict(src=W_, intro=P + r"\Plantillas\Intro_Cuphead.mp4", cats=P + r"\Plantillas\Gatitos_Cuphead.mp4", font=FONT,
             voice=vdir + rf"\{k}_f.mp3", out=P + rf"\Cuphead\{name}.mp4", body=body, clips=clips, caps=caps)
    json.dump(d, open(vdir + rf"\{k}.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("ok")
