"""Specs: Cuphead lote 6 (2026-12-15), Short27-31. Fuentes EN INGLES ya bajadas:
  L = The Leaderboard "107 Cuphead Facts" 1xwGjvpAP4Y (escudo amarillo arriba-izq x<230 y<250;
      creditos "@CANAL" arriba-der x>1060 y<245 en 1016-1022).
  D = Did You Know Gaming 8PFg7zrFz34 fuente1080 (bordes de sprites x<140 y x>1780; laminas de yokai de yokai.com).
Voces en Cuphead/voces6/<k>_f.mp3 (c29 atempo 1.04; c28 toma b porque la a decia "volvio a adentrar")."""
import json
P = r"C:\Users\delfa\Desktop\Videojogo\Marketing\BozzKiller"
FONT = P[:-10] + r"Recursos\Fuentes\Anton-Regular.ttf"
L_ = P + r"\Descargas\1xwGjvpAP4Y\fuente.mp4"
D_ = P + r"\Descargas\8PFg7zrFz34\fuente1080.mp4"
W, Y, WY, YW = "white", "yellow", "white,yellow", "yellow,white"
crop = lambda src, t, d, x: dict(src=src, t=t, d=d, mode="crop", x=x)
fit = lambda src, t, d, x=60, w=1800, y=0, h=1080: dict(src=src, t=t, d=d, mode="fit", x=x, w=w, y=y, h=h)
st = lambda src, t, d, x, y, w, h, z=0.15: dict(src=src, t=t, d=d, mode="still", x=x, y=y, w=w, h=h, zoom=z)
army = lambda t, d, x=480, w=760, y=260, h=500: fit(L_, t, d, x, w, y, h)

S = {
 "c27": ("Short27_CasasHipotecadas", 7.5,
   [fit(L_, 326.45, 1.0, x=240, w=1680), st(L_, 336.0, 2.9, 980, 0, 608, 1080),
    fit(L_, 1078.0, 1.9, x=0, w=1500, y=260, h=820), fit(L_, 1083.0, 1.7, x=0, w=1500, y=260, h=820)],
   [["SABIAS QUE", W, 0, 0.5], ["LOS CREADORES|DE CUPHEAD", WY, 0.5, 1.56], ["HIPOTECARON|SUS CASAS", Y, 1.56, 2.82],
    ["PARA TERMINAR|EL JUEGO", W, 2.82, 3.82], ["Y VENDIERON|UN MILLON", WY, 3.82, 5.2], ["DE COPIAS", W, 5.2, 5.76],
    ["EN SOLO|DOS SEMANAS", WY, 5.76, 7.2]]),
 "c28": ("Short28_EjercitoMugman", 7.65,
   [army(1016.0, 1.9), army(1018.0, 1.85, x=480, w=600, y=300, h=400), army(1019.9, 1.9),
    army(1021.8, 2.0, x=560, w=600, y=300, h=400)],
   [["SABIAS QUE", W, 0, 0.62], ["EN CUPHEAD|PODIAS ARMAR", W, 0.62, 1.98], ["UN EJERCITO|DE MUGMANS", Y, 1.98, 3.3],
    ["EL JUGADOR 2|SALIA", W, 3.44, 4.6], ["Y VOLVIA|A ENTRAR", WY, 4.6, 5.4], ["Y EL VIEJO", W, 5.4, 6.22],
    ["NUNCA|DESAPARECIA", Y, 6.22, 7.5]]),
 "c29": ("Short29_TrenYokai", 7.6,
   [fit(D_, 384.95, 0.55, x=160, w=1600), crop(D_, 387.55, 0.9, 1172), fit(D_, 393.6, 0.7, x=160, w=1600),
    st(D_, 397.3, 2.25, 700, 100, 506, 900), st(D_, 389.4, 1.58, 700, 75, 534, 950),
    crop(D_, 390.55, 0.8, 500), st(D_, 392.4, 0.82, 690, 75, 534, 950)],
   [["SABIAS QUE", W, 0, 0.4], ["LOS JEFES DEL|TREN FANTASMA", WY, 0.4, 2.15], ["SON MONSTRUOS", W, 2.15, 3.13],
    ["DEL FOLCLORE|JAPONES", Y, 3.13, 4.4], ["EL FANTASMA|CON OJOS", WY, 4.4, 5.37], ["EN LAS MANOS", Y, 5.37, 5.98],
    ["Y EL ESQUELETO|GIGANTE", WY, 5.98, 7.5]]),
 "c30": ("Short30_GoopySlime", 6.9,
   [crop(L_, 791.4, 1.0, 1250), fit(D_, 339.2, 1.6, x=160, w=1600), fit(L_, 795.1, 1.2, x=360, w=1560),
    st(D_, 341.6, 0.7, 660, 0, 600, 1067, 0.1), st(D_, 340.3, 1.2, 600, 0, 500, 889),
    st(D_, 342.5, 1.2, 710, 60, 500, 889)],
   [["SABIAS QUE", W, 0, 0.54], ["GOOPY|LE GRANDE", Y, 0.54, 1.3], ["EL PRIMER JEFE|DE CUPHEAD", W, 1.3, 2.6],
    ["ES UN HOMENAJE|AL SLIME", WY, 2.6, 3.74], ["DE DRAGON|QUEST", Y, 3.74, 4.5], ["MISMO COLOR|CELESTE", WY, 4.5, 5.48],
    ["Y LA MISMA|PUNTITA", WY, 5.48, 6.8]]),
 "c31": ("Short31_WallopCerveza", 7.3,
   [fit(L_, 793.4, 1.3, x=240, w=1680), fit(D_, 386.4, 1.1, x=160, w=1600), fit(L_, 802.2, 1.5, x=240, w=1680),
    st(L_, 808.0, 1.7, 1000, 0, 608, 1080), st(L_, 811.5, 1.7, 300, 0, 608, 1080)],
   [["SABIAS QUE", W, 0, 0.68], ["WALLOP", Y, 0.68, 1.44], ["LA PALABRA|QUE APARECE", W, 1.44, 2.34],
    ["AL EMPEZAR|CADA PELEA", WY, 2.34, 3.42], ["DE CUPHEAD", W, 3.42, 4.18], ["EN LOS AÑOS 30", W, 4.18, 4.94],
    ["SIGNIFICABA|CERVEZA", WY, 4.94, 6.3], ["SALUD", Y, 6.3, 7.2]]),
}
vdir = P + r"\Cuphead\voces6"
for k, (name, body, clips, caps) in S.items():
    d = dict(src=L_, intro=P + r"\Plantillas\Intro_Cuphead.mp4", cats=P + r"\Plantillas\Gatitos_Cuphead.mp4", font=FONT,
             voice=vdir + rf"\{k}_f.mp3", out=P + rf"\Cuphead\{name}.mp4", body=body, clips=clips, caps=caps)
    json.dump(d, open(vdir + rf"\{k}.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("ok")
