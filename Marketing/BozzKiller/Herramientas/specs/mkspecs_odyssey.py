"""Specs: Mario Odyssey lote 1 (2026-12-09), Short01-05.
Fuente en INGLES: Glitchtastick "45 Secrets You Missed in Super Mario Odyssey" b8wvnxTjZlA (1080p60).
Marcas de la fuente: numero de dato grande arriba a la izquierda (x<330), "Assist Mode" abajo a la derecha (x>1600),
contador de lunas arriba a la derecha. El fit 360/1200 y los crop con x>=340 los dejan afuera.
Evitar: placas de texto del autor (484-490 nombre del perro, 132-137 tabla de industrias), montajes propios
(415-431 gente en T sobre la luna, 495.5 y 497-500 perro/Napoleon superpuesto), subtitulo "How are my kids" (471 abajo).
Voces en MarioOdyssey/voces/<k>_f.mp3 (flow ElevenLabs "Bozz Killer - Shorts Mario Odyssey" DeYdqcWvrJEIMSSJAhCT).
Plantillas Mario: cuerpo 6.81-7.95 s."""
import json, shutil
P = r"C:\Users\delfa\Desktop\Videojogo\Marketing\BozzKiller"
FONT = P[:-10] + r"Recursos\Fuentes\Anton-Regular.ttf"
SRC = P + r"\Descargas\b8wvnxTjZlA\fuente.mp4"
W, Y, WY, YW = "white", "yellow", "white,yellow", "yellow,white"
fit = lambda t, d, **k: dict(dict(t=t, d=d, mode="fit", x=360, w=1200, y=0, h=1080), **k)
crop = lambda t, d, x: dict(t=t, d=d, mode="crop", x=x)
box = lambda t, d, x, y, w, h: dict(t=t, d=d, mode="box", x=x, y=y, w=w, h=h)
st = lambda t, d, x, y, w, h, z=0.12: dict(t=t, d=d, mode="still", x=x, y=y, w=w, h=h, zoom=z)

# k: (nombre, toma elegida, cuerpo, clips, subtitulos)
S = {
 "o1": ("Short01_PajaroNariz", "o1a", 7.65,
   [fit(228.4, 1.2), st(229.9, 1.4, 800, 80, 560, 995), fit(234.0, 0.6), fit(236.5, 1.4),
    fit(238.6, 0.9), fit(239.5, 0.5), fit(240.0, 0.95), fit(242.0, 0.7)],
   [["SABIAS QUE", W, 0, 0.40], ["SI DEJAS A MARIO|QUIETO", WY, 0.40, 1.64], ["EN ODYSSEY", W, 1.64, 2.42],
    ["SE QUEDA|DORMIDO", WY, 2.42, 3.26], ["Y UN PAJARO", W, 3.26, 3.80], ["SE LE PARA|EN LA NARIZ", WY, 3.80, 5.16],
    ["Y EN CADA REINO", W, 5.16, 5.94], ["ES UN PAJARO|DISTINTO", WY, 5.94, 7.55]]),
 "o2": ("Short02_FrioTraje", "o2d", 6.9,
   [fit(402.0, 1.2), fit(408.45, 2.05), fit(404.35, 1.95), fit(406.3, 1.05), st(407.2, 0.65, 656, 0, 608, 1080)],
   [["SABIAS QUE", W, 0, 0.56], ["EN MARIO|ODYSSEY", W, 0.56, 1.26], ["MARIO TIEMBLA|DE FRIO", WY, 1.26, 2.58],
    ["EN LA NIEVE", W, 2.58, 3.56], ["PERO SI LE PONES", W, 3.56, 4.54], ["UN TRAJE|ABRIGADO", WY, 4.54, 5.32],
    ["DEJA DE|TEMBLAR", Y, 5.32, 6.8]]),
 "o3": ("Short03_PerroNombre", "o3d", 7.65,
   [crop(480.0, 0.75, 380), crop(482.5, 1.4, 740), crop(493.0, 1.2, 560), st(491.5, 2.2, 40, 130, 520, 925),
    crop(494.2, 1.2, 560), crop(496.0, 0.9, 600)],
   [["SABIAS QUE", W, 0, 0.54], ["EL PERRITO|DE MARIO ODYSSEY", WY, 0.54, 1.64], ["TIENE NOMBRE", Y, 1.64, 2.96],
    ["SE LLAMA", W, 2.96, 3.32], ["BRIGADIER|MOLLUSQUE", Y, 3.32, 4.32], ["LANCEUR|TERCERO", Y, 4.32, 5.64],
    ["NI NAPOLEON", W, 5.64, 6.28], ["TENIA UN NOMBRE|ASI", WY, 6.28, 7.55]]),
 "o4": ("Short04_CallesDonkey", "o4c", 6.9,
   [fit(467.0, 1.5), fit(468.5, 2.05), box(471.0, 0.7, 420, 0, 520, 925), fit(478.0, 0.6), fit(474.5, 0.6),
    fit(475.5, 0.85), fit(476.5, 0.6)],
   [["SABIAS QUE", W, 0, 0.48], ["LAS CALLES|DE NUEVA DONK", WY, 0.48, 1.56], ["SE LLAMAN COMO", W, 1.56, 2.12],
    ["PERSONAJES DE|DONKEY KONG", WY, 2.12, 3.52], ["DIXIE", Y, 3.52, 4.14], ["CRANKY", Y, 4.14, 4.76],
    ["RAMBI", Y, 4.76, 5.22], ["Y HASTA|KING K. ROOL", WY, 5.22, 6.8]]),
 "o5": ("Short05_BloqueCorazon", "o5a", 7.65,
   [fit(392.0, 1.2, x=380, w=1180), fit(393.0, 1.75, x=380, w=1180), fit(394.0, 1.1, x=380, w=1180),
    fit(395.5, 1.9, x=380, w=1180, h=1040), fit(397.95, 0.45, x=380, w=1180), st(398.25, 1.25, 470, 90, 551, 980)],
   [["SABIAS QUE", W, 0, 0.56], ["EN MARIO|ODYSSEY", WY, 0.56, 1.24], ["PUEDES JUGAR|EL 1-1", WY, 1.24, 2.38],
    ["DE MARIO BROS", W, 2.38, 3.50], ["Y EL BLOQUE|INVISIBLE", WY, 3.50, 4.62], ["SIGUE AHI", W, 4.62, 5.28],
    ["PERO EN VEZ|DE UNA VIDA", WY, 5.28, 6.20], ["TE DA UN|CORAZON", WY, 6.20, 7.55]]),
}
vdir = P + r"\MarioOdyssey\voces"
for k, (name, take, body, clips, caps) in S.items():
    shutil.copy(vdir + rf"\{take}.mp3", vdir + rf"\{k}_f.mp3")
    d = dict(src=SRC, intro=P + r"\Plantillas\Intro_Mario.mp4", cats=P + r"\Plantillas\Gatitos_Mario.mp4", font=FONT,
             voice=vdir + rf"\{k}_f.mp3", out=P + rf"\MarioOdyssey\{name}.mp4", body=body, clips=clips, caps=caps)
    json.dump(d, open(vdir + rf"\{k}.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print("ok")
