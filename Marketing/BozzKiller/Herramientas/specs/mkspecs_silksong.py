"""Specs: Silksong DLC Sea of Sorrow lote 1 (2026-12-14), Short01-03 en Silksong/. Primer "tridente diario".
Plantillas: Intro_Silksong (1.735 s) y Gatitos_Silksong (0.734 s), cortadas del short propio "Jefes de Hollow Knight" 1jiEq2rl0CM.
Cuerpo Silksong: 6.83-7.98 s.
Datos SOLO de fuentes en INGLES:
  - Kilroy Was Here "Silksong Sea of Sorrow's Secret Parasite Interactions" GS-7FANuSa0 (1080p30; textos propios a esquivar:
    "Stealing the body..." 63-64, pantalla partida Normal/Cursed 78-86, "Why did they shoot faster" 92-94; zooms propios)
  - HarryNinetyFour "How to Unlock the Secret Boss (Plasmidia Location)" t_k95EOymRM (descripcion: 36 peces -> Lifeblood Lure ->
    pozo escondido al fondo de Drowned Depths). Cartel propio arriba (y<100) y logo abajo-izq (x<450, y>830).
Voces en Silksong/voces/ (flow ElevenLabs "Bozz Killer - Shorts Silksong" M8IxRxl2lFGK2YxZKDtS)."""
import json, shutil
P = r"C:\Users\delfa\Desktop\Videojogo\Marketing\BozzKiller"
FONT = P[:-10] + r"Recursos\Fuentes\Anton-Regular.ttf"
D = P + r"\Descargas"
K, H = (D + rf"\{i}\fuente.mp4" for i in ("GS-7FANuSa0", "t_k95EOymRM"))
W, Y, WY, YW = "white", "yellow", "white,yellow", "yellow,white"
box = lambda s, t, d, x, y, w, h: dict(src=s, t=t, d=d, mode="box", x=x, y=y, w=w, h=h)
fit = lambda s, t, d, x, y, w, h: dict(src=s, t=t, d=d, mode="fit", x=x, y=y, w=w, h=h)
crop = lambda s, t, d, x: dict(src=s, t=t, d=d, mode="crop", x=x)

S = {
 "k1": ("Short01_JefePescado", "k1a", 7.5,
   [box(H, 192.0, 1.9, 560, 250, 467, 830), box(H, 182.0, 1.6, 960, 360, 405, 720), box(H, 11.0, 0.85, 760, 300, 439, 780),
    fit(H, 19.5, 0.85, 440, 170, 820, 700), box(H, 180.0, 1.1, 960, 360, 405, 720), box(H, 196.0, 1.2, 980, 100, 540, 960)],
   [["SABIAS QUE", W, 0, 0.54], ["EN EL DLC|DE SILKSONG", WY, 0.54, 1.88], ["HAY UN|JEFE SECRETO", WY, 1.88, 2.84],
    ["QUE SE PESCA", Y, 2.84, 3.60], ["ATRAPA|36 PECES", WY, 3.60, 5.10], ["TIRA EL CEBO", W, 5.10, 6.00],
    ["Y SALE", W, 6.00, 6.28], ["PLASMIDIA", Y, 6.28, 7.40]]),
 "k2": ("Short02_Ladrona", "k2b", 7.45,
   [box(K, 69.0, 1.6, 750, 250, 405, 720), box(K, 70.6, 1.7, 700, 150, 506, 900), crop(K, 106.0, 1.0, 600),
    crop(K, 72.0, 1.1, 650), crop(K, 75.0, 0.9, 700), crop(K, 90.0, 1.15, 640)],
   [["SABIAS QUE", W, 0, 0.52], ["SI ENTRAS|AL DLC", W, 0.52, 1.58], ["DE SILKSONG", Y, 1.58, 2.36],
    ["CON EL|PARASITO", WY, 2.36, 3.30], ["TE TRATAN|DE LADRONA", WY, 3.30, 4.18], ["Y TE BAJAN|A LANZAZOS", WY, 4.18, 5.32],
    ["AL PRIMER|INTENTO", WY, 5.32, 6.30], ["QUE|INJUSTICIA", Y, 6.30, 7.35]]),
 "k3": ("Short03_NoVaAlFinal", "k3b", 7.1,
   [crop(K, 231.6, 1.75, 480), crop(K, 210.0, 1.75, 760), fit(K, 382.0, 1.3, 380, 80, 1500, 1000),
    crop(K, 225.5, 1.1, 700), crop(K, 430.0, 1.2, 600)],
   [["SABIAS QUE", W, 0, 0.48], ["CON EL|PARASITO", WY, 0.48, 1.10], ["ENCIMA", Y, 1.10, 1.74],
    ["HORNET|SE NIEGA", WY, 1.74, 2.70], ["A IR A LA|PELEA FINAL", WY, 2.70, 3.48], ["DEL DLC|DE SILKSONG", WY, 3.48, 4.80],
    ["DICE QUE EN|ESE ESTADO", W, 4.80, 5.74], ["NO PUEDE|GANAR", Y, 5.74, 7.00]]),
}
vdir = P + r"\Silksong\voces"
for k, (name, take, body, clips, caps) in S.items():
    shutil.copy(vdir + rf"\{take}.mp3", vdir + rf"\{k}_f.mp3")
    d = dict(src=K, intro=P + r"\Plantillas\Intro_Silksong.mp4", cats=P + r"\Plantillas\Gatitos_Silksong.mp4", font=FONT,
             voice=vdir + rf"\{k}_f.mp3", out=P + rf"\Silksong\{name}.mp4", body=body, clips=clips, caps=caps)
    json.dump(d, open(vdir + rf"\{k}.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("ok")
