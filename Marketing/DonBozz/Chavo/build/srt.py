"""Write the .srt for the final video (narration timed by words + hand-cleaned clip dialogue)."""
import re
import sys

sys.argv = ["build.py"]
src = open(__file__.replace("srt.py", "build.py"), encoding="utf-8").read()
exec(src.split("# ---------------------------------------------------------------- render segments")[0])

CLIPS = {  # (src, 0.0) -> [(absolute start, end, text)]; Whisper medium word times + hand corrections (2026-11-21)
    ("NAV", 0.0): [
        (126.26, 127.9, "¿Y qué le ibas a pedir?"), (128.24, 129.9, "Una torta de jamón."),
        (304.4, 309.0, "Le tengo que escribir a Santa Claus\npara que ya no me mande la torta de jamón."),
        (375.2, 378.6, "Oye, Chavo, ¿le estabas pidiendo\nalgo a Santa Claus?"), (379.0, 382.2, "Sí. Que todos los días del año\nsea Navidad."),
        (814.6, 816.9, "Es que estaba viendo el nacimiento…"),
        (817.3, 821.2, "y me acordé que la portera de la vecindad\ntuvo un niño…"), (821.4, 824.0, "que está así, chiquito…"),
        (855.6, 858.4, "¿Van a creer que se lo trajo Santa Claus?"), (859.0, 859.8, "¿Qué cosa?"), (860.2, 861.5, "Pues el camión."),
        (861.7, 865.3, "¿Qué no ve que se lo eché por la ventila\nde la ventana, que estaba abierta?"),
        (866.8, 870.6, "¿Le regalaste tu camioncito\nal hijo de la portera?"), (871.1, 871.9, "Pues claro."),
        (872.4, 874.4, "¿Qué no ves que es un niño pobre?")],
    ("NAV2", 0.0): [
        (437.5, 439.4, "¿Yo por qué? Si el que se lo encontró fue usted."),
        (442.0, 445.0, "¿Cómo que me lo encontré yo, Chavo?\nSi te lo estás encontrando tú."), (445.5, 446.5, "No, usted lo vio primero."),
        (466.4, 469.0, "¡Mira lo que me encontré! ¡Un peso!")],
    ("RAT", 0.0): [
        (438.1, 441.5, "¿Cuándo has visto a una persona decente\nen compañía de un ratero?"), (442.0, 443.2, "¿Y yo qué?"),
        (445.6, 447.6, "¡Chavo! ¡Chavo!"), (449.0, 452.2, "¿Cuántas veces te he dicho\nque no te juntes con la chusma?"),
        (760.7, 763.8, "Pero ahí sí no funcionó,\nporque todavía no han encontrado al ratero."),
        (764.7, 767.2, "Pero yo no recé para que encontraran al ratero."),
        (769.2, 772.6, "Recé para que el ratero\nse arrepienta y se vuelva bueno.")],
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


out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(PROJ, "Chavo_DonBozz.es.srt")
with open(os.path.join(PROJ, "Chavo_DonBozz.es.srt"), "w", encoding="utf-8") as fh:
    for i, (a, b, t) in enumerate(cues, 1):
        fh.write(f"{i}\n{st(a)} --> {st(b)}\n{t}\n\n")
print(len(cues), "cues")
