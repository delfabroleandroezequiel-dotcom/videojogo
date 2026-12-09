"""Write Trinity_DonBozz.es.srt: narration timed by words + the SUB lines of each clip in edl.txt.
Adapted from the Homero srt.py (2026-12-08). Usage: py srt.py"""
import re
import sys

sys.argv = ["build.py"]
src = open(__file__.replace("srt.py", "build.py"), encoding="utf-8").read()
exec(src.split("# ---------------------------------------------------------------- render segments")[0])

# the Resurrection clip is in Latin Spanish, so edl.txt has no SUB lines for it (Whisper medium, 2026-12-08)
RESU = [(30.12, 32.0, "Le dije a mi hijo que disparara."), (32.12, 34.5, "Obedecía el código."),
        (37.5, 40.3, "¿Qué forma tan enferma de ver el parricidio?"),
        (40.5, 44.0, "Pues Harrison tuvo una vida muy enferma,\ngracias a ti."), (44.5, 45.4, "Espera."),
        (45.5, 49.3, "¿Crees que su vida es mi culpa?\n¿Que yo soy el malo?"),
        (49.5, 57.0, "De no haber creído que podrías vivir un sueño,\nRita seguiría viva y tu hijo"),
        (57.1, 64.0, "nunca habría acabado en un charco de la sangre\nde su propia madre, como tú a esa misma edad."),
        (64.1, 71.0, "Y tal vez tu precioso hijo\nno habría matado a un padre como… como yo."),
        (71.1, 73.0, "No se parece en nada a ti."),
        (73.1, 78.0, "Te daré un pequeño consejo,\nde asesino en serie a asesino en serie."),
        (78.1, 83.3, "Tu error fue creer que podías tenerlo todo."),
        (83.4, 86.3, "Una familia… y tu pasajero oscuro."),
        (86.4, 92.0, "El balazo que recibí me enseñó esa imposibilidad.")]


def chunks(text):
    text = text.replace('"', "")
    sents = re.findall(r"[^.?!…:]+[.?!…:]*\s*", text)
    out = []
    for s in sents:
        s = s.strip()
        if not s:
            continue
        cur = []
        for w in s.split():
            if len(" ".join(cur + [w])) > 84 and cur:
                out.append(" ".join(cur))
                cur = []
            cur.append(w)
        if cur:
            out.append(" ".join(cur))
    return out


def wrap(s):
    if len(s) <= 42 or "\n" in s:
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
        if it["src"] == "RESU":
            for (a, b, txt) in RESU:
                if it["s"] - 0.3 <= a < it["e"]:
                    cues.append([it["t0"] + max(0.0, a - it["s"]), it["t0"] + min(b, it["e"]) - it["s"], txt])
        for (off, dur, txt) in it.get("subs", []):
            cues.append([it["t0"] + off, it["t0"] + off + dur, wrap(txt)])
cues.sort()
for i in range(len(cues) - 1):  # no overlaps, min 0.8 s
    cues[i][1] = min(max(cues[i][1], cues[i][0] + 0.8), cues[i + 1][0] - 0.02)


def st(x):
    ms = int(round(x * 1000))
    return f"{ms // 3600000:02d}:{ms // 60000 % 60:02d}:{ms // 1000 % 60:02d},{ms % 1000:03d}"


with open(os.path.join(PROJ, "Trinity_DonBozz.es.srt"), "w", encoding="utf-8") as fh:
    for i, (a, b, t) in enumerate(cues, 1):
        fh.write(f"{i}\n{st(a)} --> {st(b)}\n{t}\n\n")
print(len(cues), "cues")
