r"""Shorts A de Don Bozz, lote 6 (2026-12-22): reflexiones con imagenes de Trinity (le hablan al espectador, no explican la serie).
Usa build() de build5/mk5.py; los split se corren al silencio mas cercano. Salen a ../Verdades/Short_A_Trinity_Reflexion_*.mp4"""
import os, sys, subprocess
from array import array
from concurrent.futures import ThreadPoolExecutor
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(H, "..", "build5"))
import mk5
E = 99
G = {1.0: {
 "ElVecino": dict(v="r1", split=[(4.01, .4)], mus=20,
   shots=[("BEST", 453.4, .6, 2.42), ("R4", 928.45, .4, 5.86), ("E09", 931.5, .4, E)],
   cards=[(0, "Hay gente encantadora"), (1.1, "con todo el mundo,"), (2.42, r"menos con los que\Nviven en su casa."), (4.01, r"Si quieres saber\Nquién es alguien,"), (5.86, r"mira cómo lo esperan\Ncuando llega.")]),
 "LaDemora": dict(v="r2", split=[(2.09, .3), (5.3, .4)], mus=27,
   shots=[("BEST", 457.9, .5, 1.75), ("E06", 1328.85, .65, 4.02), ("E12", 826.1, .44, 5.78), ("RITA", 20.0, .5, E)],
   cards=[(0, r"Siempre creemos\Nque hay tiempo."), (2.09, "Para cambiar,"), (2.9, "para pedir perdón,"), (4.02, "para volver temprano."), (5.3, r"Y un día\Nllegas a casa,"), (6.62, "y ya es tarde.")]),
 "ElEspejo": dict(v="r3", split=[(1.86, .4), (5.14, .4)], mus=44,
   shots=[("E08", 728.8, .5, 1.86), ("E08", 717.9, .64, 5.14), ("E06", 1352.85, .4, E)],
   cards=[(0, r"Ten cuidado\Ncon a quién admiras."), (1.86, "A veces ves la casa,"), (3.45, r"la familia,\Nla sonrisa…"), (5.14, "y nunca preguntas"), (6.2, r"cuánto les costó\Na los demás.")]),
 "LaPregunta": dict(v="r4", split=[(4.35, .4), (5.13, .4)], mus=4,
   shots=[("BEST", 625.45, .42, 1.85), ("BEST", 618.1, .45, 4.35), ("E08", 711.1, .64, E)],
   cards=[(0, r"Todos escondemos\Nuna parte nuestra"), (1.85, r"y pensamos que en casa\Nnadie la nota."), (4.35, "La notan."), (5.13, r"Solo que nadie se anima\Na decírtelo.")]),
}, .95: {
 "ElEscudo": dict(v="r5", split=[(2.58, .4), (4.69, .3)], mus=8,
   shots=[("R4", 925.0, .6, 2.1), ("FAMILIA", 3.0, .5, 3.45), ("E08", 1191.3, .42, E)],
   cards=[(0, r"Decir “lo hago\Npor mi familia”"), (1.88, "es fácil."), (2.58, r"Lo difícil es preguntarle\Na tu familia"), (4.69, r"si de verdad\Nlo necesitaba.")]),
 "LaMesa": dict(v="r6", split=[(2.82, .5), (4.58, .3)], mus=36,
   shots=[("R4", 781.2, .4, 2.82), ("E09", 973.3, .4, 4.58), ("E08", 1242.6, .42, E)],
   cards=[(0, r"Que en tu casa\Nnadie discuta"), (1.65, "no siempre es paz."), (2.82, r"A veces es gente\Nque ya aprendió"), (4.58, r"que hablar\Nsale caro.")]),
}}
def snap(s):
    a = array("h", subprocess.run([mk5.FF, "-v", "error", "-i", f"voz/{s['v']}.mp3", "-ac", "1", "-ar", "8000", "-f", "s16le", "-"], capture_output=True, check=True).stdout)
    e = lambda t: sum(x * x for x in a[int((t - .02) * 8000):int((t + .02) * 8000)])
    m = {}
    for t, _ in s["split"]:
        m[t] = min((round(t + i * .01, 2) for i in range(-15, 16)), key=e)
        print(s["v"], "corte", t, "->", m[t], "rms", round((e(m[t]) / 320) ** .5))
    s["split"] = [(m[t], p) for t, p in s["split"]]
    s["shots"] = [(k, a_, c, m.get(z, z)) for k, a_, c, z in s["shots"]]
    s["cards"] = [(m.get(t, t), x) for t, x in s["cards"]]
if __name__ == "__main__":
    os.chdir(H)
    for tempo, grp in G.items():
        mk5.TEMPO = tempo; mk5.S = {"Reflexion_" + k: v for k, v in grp.items()}
        for s in mk5.S.values(): snap(s)
        with ThreadPoolExecutor(2) as ex:
            for r in ex.map(mk5.build, mk5.S): print("ok", *r, flush=True)
