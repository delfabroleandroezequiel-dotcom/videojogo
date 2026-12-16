"""Specs: Mario clasico lote 2 (2026-12-15), MarioClasico/Short05-09. Fuentes EN INGLES:
  G = Llennox "50 Useless Facts About Super Mario Bros." G98T8f-IWpc (1080p60; juego en ventana 4:3 x 385-1540,
      bandas difuminadas a los lados, numero "#N" arriba-der x>1640; montajes: F gigante 567-568, caja 37-45).
  K = RetroGame.Stream "Super Mario Brothers - NES - Full Playthrough No Commentary" K5yqXTh1IUw (512x480 30fps, limpio;
      HUD y<40). Se usa con fit x=0 w=512 y el modo still con pad para las pantallas de texto.
Voces en MarioClasico/voces2/k<n>_f.mp3 (k1 y k3 regeneradas mas largas). Cuerpo Mario 6.81-7.95."""
import json
P = r"C:\Users\delfa\Desktop\Videojogo\Marketing\BozzKiller"
FONT = P[:-10] + r"Recursos\Fuentes\Anton-Regular.ttf"
G = P + r"\Descargas\G98T8f-IWpc\fuente.mp4"
K = P + r"\Descargas\K5yqXTh1IUw\fuente.mp4"
W, Y, WY = "white", "yellow", "white,yellow"
gfit = lambda t, d: dict(src=G, t=t, d=d, mode="fit", x=385, w=1155, y=0, h=1080)
kfit = lambda t, d: dict(src=K, t=t, d=d, mode="fit", x=0, w=512, y=40, h=440)
box = lambda s, t, d, x, y, w, h: dict(src=s, t=t, d=d, mode="box", x=x, y=y, w=w, h=h)
st = lambda s, t, d, x, y, w, h, z=0.15, **k: dict(src=s, t=t, d=d, mode="still", x=x, y=y, w=w, h=h, zoom=z, **k)

S = {
 "k1": ("Short05_CajaLava", 7.0,
   [st(G, 41.0, 2.0, 385, 0, 1155, 1080, 0.15, pad=True, padoff=-250), gfit(34.0, 1.5), st(G, 43.0, 1.1, 420, 0, 608, 1080, 0.2),
    kfit(1116.3, 1.5), st(G, 44.5, 0.9, 560, 0, 608, 1080, 0.2)],
   [["SABIAS QUE", W, 0, 0.52], ["EN LA CAJA DE|SUPER MARIO BROS", WY, 0.52, 2.0], ["MARIO ESTA A|SEGUNDOS DE MORIR", WY, 2.0, 3.7],
    ["FIJATE BIEN", W, 3.7, 4.6], ["ESTA CAYENDO|A LA LAVA", WY, 4.6, 6.1], ["POBRE MARIO", Y, 6.1, 6.9]]),
 "k2": ("Short06_GoombasAlFinal", 7.2,
   [gfit(57.4, 1.2), gfit(60.3, 1.2), kfit(547.6, 2.0), kfit(8.2, 1.4), kfit(38.0, 1.4)],
   [["SABIAS QUE", W, 0, 0.5], ["LOS GOOMBAS", Y, 0.5, 1.1], ["SE INVENTARON|AL FINAL", WY, 1.1, 2.4],
    ["LOS KOOPAS", Y, 2.4, 3.2], ["ERAN MUY|DIFICILES", WY, 3.2, 4.38], ["ASI QUE CREARON|UN ENEMIGO", W, 4.38, 5.74],
    ["QUE MUERE DE UN|SOLO PISOTON", WY, 5.74, 7.1]]),
 "k3": ("Short07_BowserBuey", 7.2,
   [kfit(1119.8, 1.3), box(G, 143.2, 1.2, 1150, 200, 400, 711),
    dict(src=G, t=144.8, d=2.2, mode="fit", x=0, y=80, w=1640, h=1000),
    box(G, 147.2, 1.2, 600, 200, 500, 889), box(G, 148.4, 1.3, 640, 150, 520, 924)],
   [["SABIAS QUE", W, 0, 0.54], ["BOWSER AL|PRINCIPIO", WY, 0.54, 1.32], ["IBA A SER|UN BUEY", WY, 1.32, 2.5],
    ["POR ESO AUNQUE|ES UNA TORTUGA", W, 2.5, 4.7], ["TODAVIA TIENE|CUERNOS", WY, 4.7, 5.9], ["HOCICO|Y MELENA", Y, 5.9, 7.1]]),
 "k4": ("Short08_LetraF", 6.85,
   [kfit(12.0, 1.1), gfit(567.2, 1.4), kfit(1125.6, 1.1),
    st(K, 1129.3, 1.0, 0, 140, 512, 290, 0.08, pad=True, padoff=-300),
    st(K, 1131.5, 2.25, 0, 140, 512, 290, 0.12, pad=True, padoff=-300)],
   [["SABIAS QUE", W, 0, 0.56], ["MARIO BROS", W, 0.56, 1.14], ["TIENE GUARDADA|LA LETRA F", WY, 1.14, 2.5],
    ["PERO NUNCA|LA USA", WY, 2.5, 3.6], ["EN TODO|EL JUEGO", W, 3.6, 4.32], ["NO HAY NI UNA|PALABRA CON F", WY, 4.32, 6.75]]),
 "k5": ("Short09_TresDias", 7.1,
   [kfit(30.0, 1.4), kfit(495.5, 1.1), kfit(549.0, 1.1), kfit(538.0, 1.6), kfit(1700.0, 1.9)],
   [["SABIAS QUE", W, 0, 0.52], ["EN MARIO BROS", W, 0.52, 1.44], ["LOS MUNDOS|3 Y 6", WY, 1.44, 2.5],
    ["SON DE NOCHE", Y, 2.5, 3.6], ["PORQUE PASA|UN DIA ENTERO", WY, 3.6, 5.2], ["EL VIAJE DURA|3 DIAS", WY, 5.2, 7.0]]),
}
vdir = P + r"\MarioClasico\voces2"
for k, (name, body, clips, caps) in S.items():
    d = dict(src=G, intro=P + r"\Plantillas\Intro_Mario.mp4", cats=P + r"\Plantillas\Gatitos_Mario.mp4", font=FONT,
             voice=vdir + rf"\{k}_f.mp3", out=P + rf"\MarioClasico\{name}.mp4", body=body, clips=clips, caps=caps)
    json.dump(d, open(vdir + rf"\{k}.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("ok")
