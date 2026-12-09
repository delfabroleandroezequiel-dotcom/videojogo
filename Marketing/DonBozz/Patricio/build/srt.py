"""Write the .srt for the final video (narration timed by words + hand-cleaned clip dialogue)."""
import re
import sys

sys.argv = ["build.py"]
src = open(__file__.replace("srt.py", "build.py"), encoding="utf-8").read()
exec(src.split("# ---------------------------------------------------------------- render segments")[0])

CLIPS = {  # (src, 0.0) -> [(absolute start, end, text)]; Whisper medium word times + hand corrections (2026-11-25)
    ("SP", 0.0): [
        (342.9, 346.9, "Míralas, son graciosas criaturas\nestoicas de la profundidad."),
        (347.5, 350.8, "Esas son unas palabras muy rebuscadas.\nNunca antes te había oído usarlas."),
        (351.0, 353.4, "¡Tonterías! Mi vocabulario\nes altamente extenso."),
        (416.7, 419.2, "Vaya, Patricio.\nNunca pensé en hacerlo así."),
        (419.6, 421.2, "Eso es porque raramente piensas."),
        (437.4, 440.2, "Señor Esponja, encuentro muy vulgar\nsu sentido del humor."),
        (440.3, 442.8, "No tenía idea de que supieras tanto, Patricio."),
        (443.1, 446.6, "¿Crees que podrías ser\nmi tutor musical, amigo?"),
        (501.0, 504.8, "El más simple de los mamíferos\npodría resolverlo con pensar un poco."),
        (504.9, 506.6, "¿Qué quieres decir con eso, Patricio?"),
        (506.7, 511.2, "Estoy sugiriéndote tu falta de capacidad\npara resolver ecuaciones, Arenita."),
        (511.4, 513.1, "¿Estás sugiriendo que soy tonta?"),
        (513.2, 516.2, "Yo lo diría de una forma más elegante:\ndiscapacitada."),
        (516.8, 518.7, "Creo que mejor te vas."),
        (518.9, 520.4, "Yo solo trataba de ayudarte."),
        (520.5, 522.9, "¡No necesito tu clase de ayuda,\nseñor sabelotodo!"),
        (523.0, 525.4, "¡Me agradabas más cuando eras\nun cabeza de percebe!"),
        (526.0, 529.6, "Supongo que nunca volveremos\na divertirnos juntos."),
        (542.6, 548.8, "Si yo aterricé aquí, la trayectoria\nde mi cráneo desmembrado no habría quedado aquí,"),
        (549.8, 553.2, "sino aquí:\nexactamente cinco metros al norte."),
        (554.1, 557.0, "Pero si esa es tu cabeza,\nentonces ¿qué fue lo que recogí?"),
        (564.2, 566.3, "Aquí tienes, Patricio,\ntu antigua cabeza."),
        (566.7, 570.1, "¿Estás seguro de que quieres renunciar\na ser inteligente para volver a ser mi amigo?"),
        (570.3, 572.9, "El conocimiento nunca puede\nreemplazar una amistad."),
        (573.2, 574.5, "¡Prefiero ser un tonto!"),
        (574.7, 577.4, "No solo un tonto, Patricio.\nTambién eres mi amigo.")],
}

# CLIPS stores absolute times with key start 0.0; the matcher below adds kst (=0) to each time.

def chunks(text):
    text = text.replace('"', "")
    sents = re.findall(r"[^.?!…:]+[.?!…:]*\s*", text)
    out = []
    for s in sents:
        s = s.strip()
        if not s:
            continue
        words = s.split()
        cur = []
        for w in words:
            if len(" ".join(cur + [w])) > 84 and cur:
                out.append(" ".join(cur))
                cur = []
            cur.append(w)
        if cur:
            out.append(" ".join(cur))
    return out


def wrap(s):
    if len(s) <= 42:
        return s
    w = s.split()
    best = min(range(1, len(w)), key=lambda i: abs(len(" ".join(w[:i])) - len(" ".join(w[i:]))))
    return " ".join(w[:best]) + "\n" + " ".join(w[best:])


cues = []
for it in items:
    if it["kind"] == "NARR":
        tk = TAKES[it["take"]]
        p = it["para"]
        idxs = [k for k, o in enumerate(tk["owner"]) if o == p]
        pos = 0
        for ch in chunks(tk["paras"][p]):
            n = len(norm(ch))
            if n == 0:
                continue
            a = tk["t_of"](idxs[pos]) - tk["spans"][p][0]
            b = tk["t_of"](idxs[min(pos + n, len(idxs)) - 1], end=True) - tk["spans"][p][0]
            pos += n
            cues.append([it["t0"] + max(0, a), it["t0"] + b + 0.15, wrap(ch)])
    elif it["kind"] == "CLIP":
        lines = []  # every known line of this source, in absolute source time, that falls inside the clip
        for (ksrc, kst), lst in CLIPS.items():
            if ksrc != it["src"]:
                continue
            for (a, b, txt) in lst:
                if it["s"] - 0.3 <= kst + a < it["e"] - 0.3 and (kst + a, txt) not in [(x[0], x[2]) for x in lines]:
                    lines.append((kst + a, kst + b, txt))
        for (a, b, txt) in [(x - it["s"], y - it["s"], t) for x, y, t in lines]:
            a = max(0.0, a)
            cues.append([it["t0"] + a, it["t0"] + min(b, it["dur"]), txt])
cues.sort()
for i in range(len(cues) - 1):  # no overlaps, min 0.8 s
    cues[i][1] = min(max(cues[i][1], cues[i][0] + 0.8), cues[i + 1][0] - 0.02)


def st(x):
    ms = int(round(x * 1000))
    return f"{ms // 3600000:02d}:{ms // 60000 % 60:02d}:{ms // 1000 % 60:02d},{ms % 1000:03d}"


out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(PROJ, "Patricio_DonBozz.es.srt")
with open(os.path.join(PROJ, "Patricio_DonBozz.es.srt"), "w", encoding="utf-8") as fh:
    for i, (a, b, t) in enumerate(cues, 1):
        fh.write(f"{i}\n{st(a)} --> {st(b)}\n{t}\n\n")
print(len(cues), "cues")
