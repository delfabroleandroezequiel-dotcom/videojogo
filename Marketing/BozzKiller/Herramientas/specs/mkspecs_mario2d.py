"""Specs: Mario 2D lote 1 (2026-12-11), Short01-05 en Mario2D/.
Datos SOLO de fuentes en INGLES:
  - DidYouKnowGaming "Super Mario Bros 3 - Did You Know Gaming?" _55s6H_49Rk (centauro, PC de id Software, Chomp/perro)
  - IGN News "Super Mario World: Mario Was Originally Punching Yoshi in The Head" yzeKIoMKI2E (Hino lo confirma)
  - Gaming Historian "The Story of Super Mario Bros. 2" 2EUYSN5aFcE (el juego es un sueno de Mario)
Imagen: gameplay limpio de otras fuentes (sin marcas):
  PU HqRjQ4yDVew (SMB3 todos los power-ups, 1920x1080, HUD y>900), CH tfimzqcDBVY (SMB3 5-x chomps, 560x480, HUD y>400),
  YO KBGJS5XJG84 (SMW Yoshi lengua, 640x480, HUD y<60), S2 IPXtir65p40 (final SMB2, 320x240),
  ID 1YWD6Y9FUuw (demo SMB3 PC de id, 1086x720, ventana Mac y<20 e y>695), DOOM T1Wvei2U2Gs (E1M1 1920x1080),
  DK _55s6H_49Rk (DYKG 1280x720: marco con sprites x<200 y x>1080; entrevistas x 100-1180).
Voces en Mario2D/voces/ (flow ElevenLabs "Bozz Killer - Shorts Mario 2D" 3ZmEL1OcBKaEW5G48ebA). Cuerpo Mario 6.81-7.95 s."""
import json, shutil
P = r"C:\Users\delfa\Desktop\Videojogo\Marketing\BozzKiller"
FONT = P[:-10] + r"Recursos\Fuentes\Anton-Regular.ttf"
D = P + r"\Descargas"
PU, CH, YO, S2 = (D + rf"\{i}\fuente.mp4" for i in ("HqRjQ4yDVew", "tfimzqcDBVY", "KBGJS5XJG84", "IPXtir65p40"))
ID, DOOM, DK = (D + rf"\{i}\fuente.mp4" for i in ("1YWD6Y9FUuw", "T1Wvei2U2Gs", "_55s6H_49Rk"))
W, Y, WY, YW = "white", "yellow", "white,yellow", "yellow,white"
box = lambda s, t, d, x, y, w, h: dict(src=s, t=t, d=d, mode="box", x=x, y=y, w=w, h=h)
fit = lambda s, t, d, x, y, w, h: dict(src=s, t=t, d=d, mode="fit", x=x, y=y, w=w, h=h)
crop = lambda s, t, d, x: dict(src=s, t=t, d=d, mode="crop", x=x)
st = lambda s, t, d, x, y, w, h, z=0.12: dict(src=s, t=t, d=d, mode="still", x=x, y=y, w=w, h=h, zoom=z)

S = {
 "b1": ("Short01_MarioCentauro", "b1a", 7.5,
   [box(PU, 106.5, 1.3, 820, 300, 338, 600), box(PU, 363.0, 1.8, 740, 180, 405, 720), box(PU, 366.0, 0.9, 740, 180, 405, 720),
    box(PU, 387.0, 1.1, 780, 150, 405, 720), box(PU, 390.0, 1.2, 760, 150, 405, 720), box(PU, 393.0, 1.2, 780, 150, 405, 720)],
   [["SABIAS QUE", W, 0, 0.52], ["EN MARIO|BROS 3", WY, 0.52, 1.30], ["CASI HUBO|UN TRAJE", W, 1.30, 2.30],
    ["DE CENTAURO", Y, 2.30, 3.20], ["MITAD MARIO", W, 3.20, 4.05], ["MITAD|CABALLO", WY, 4.05, 5.10],
    ["POR SUERTE", W, 5.10, 5.70], ["LO CAMBIARON", W, 5.70, 6.30], ["POR EL|TRAJE TANUKI", WY, 6.30, 7.40]]),
 "b2": ("Short02_DoomMario3", "b2a", 7.2,
   [crop(DOOM, 39.0, 1.4, 656), box(ID, 14.5, 1.26, 410, 20, 380, 675), box(ID, 30.0, 0.9, 340, 20, 380, 675),
    st(DK, 50.0, 1.4, 175, 0, 405, 720), st(DK, 198.5, 1.15, 860, 150, 230, 409), crop(DOOM, 47.6, 1.09, 656)],
   [["SABIAS QUE", W, 0, 0.52], ["LOS CREADORES|DE DOOM", WY, 0.52, 1.40], ["HICIERON|MARIO BROS 3", WY, 1.40, 2.66],
    ["PARA PC", Y, 2.66, 3.46], ["SE LO MOSTRARON", W, 3.46, 4.38], ["A NINTENDO", Y, 4.38, 5.02],
    ["LES DIJO|QUE NO", WY, 5.02, 6.08], ["Y CREARON|DOOM", WY, 6.08, 7.10]]),
 "b3": ("Short03_ChompPerro", "b3b", 7.4,
   [box(CH, 17.2, 1.4, 185, 0, 225, 400), box(DK, 42.2, 1.3, 460, 0, 327, 580), st(DK, 50.0, 1.4, 175, 0, 405, 720),
    box(CH, 29.8, 1.6, 270, 0, 225, 400), box(CH, 35.5, 1.7, 200, 0, 225, 400)],
   [["SABIAS QUE", W, 0, 0.60], ["EL CHOMP|CADENAS", WY, 0.60, 1.42], ["EXISTE|POR UN PERRO", WY, 1.42, 2.75],
    ["DE CHICO", W, 2.75, 3.46], ["A MIYAMOTO", Y, 3.46, 4.10], ["LO CORRIO|EL PERRO", WY, 4.10, 4.92],
    ["DEL VECINO", W, 4.92, 5.52], ["Y LA CADENA|LO SALVO", WY, 5.52, 7.30]]),
 "b4": ("Short04_YoshiGolpe", "b4a", 6.9,
   [box(YO, 76.0, 1.4, 210, 75, 225, 400), box(YO, 78.3, 1.6, 210, 75, 225, 400), box(YO, 81.3, 1.2, 210, 75, 225, 400),
    box(YO, 84.3, 1.3, 210, 75, 225, 400), box(YO, 89.3, 1.4, 170, 75, 225, 400)],
   [["SABIAS QUE", W, 0, 0.56], ["EN MARIO|WORLD", WY, 0.56, 1.30], ["MARIO LE PEGA", W, 1.30, 2.18],
    ["A YOSHI EN|LA CABEZA", Y, 2.18, 2.94], ["PARA QUE SAQUE|LA LENGUA", WY, 2.94, 4.10],
    ["NINTENDO|LO CONFIRMO", YW, 4.10, 5.50], ["POBRE YOSHI", Y, 5.50, 6.80]]),
 "b5": ("Short05_Mario2Sueno", "b5c", 7.2,
   [box(S2, 3.0, 1.6, 180, 0, 135, 240), box(S2, 36.0, 1.6, 80, 0, 135, 240), st(S2, 66.0, 1.4, 125, 25, 107, 190),
    st(S2, 70.0, 1.3, 160, 25, 107, 190), box(S2, 8.0, 1.3, 140, 0, 135, 240)],
   [["SABIAS QUE", W, 0, 0.60], ["EN MARIO|BROS 2", WY, 0.60, 1.62], ["TODO FUE|UN SUEÑO", WY, 1.62, 3.10],
    ["EN EL FINAL", W, 3.10, 3.68], ["MARIO APARECE", W, 3.68, 4.62], ["DURMIENDO|EN SU CAMA", YW, 4.62, 5.70],
    ["Y NADA|DE ESO PASO", WY, 5.70, 7.10]]),
}
vdir = P + r"\Mario2D\voces"
for k, (name, take, body, clips, caps) in S.items():
    shutil.copy(vdir + rf"\{take}.mp3", vdir + rf"\{k}_f.mp3")
    d = dict(src=PU, intro=P + r"\Plantillas\Intro_Mario.mp4", cats=P + r"\Plantillas\Gatitos_Mario.mp4", font=FONT,
             voice=vdir + rf"\{k}_f.mp3", out=P + rf"\Mario2D\{name}.mp4", body=body, clips=clips, caps=caps)
    json.dump(d, open(vdir + rf"\{k}.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("ok")
