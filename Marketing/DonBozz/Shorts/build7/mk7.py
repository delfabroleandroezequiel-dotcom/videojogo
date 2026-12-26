r"""Shorts A de Don Bozz, lote 7 (2026-12-25): 2 Brian, 2 Homero, 2 Chavo. La reflexion sale de la tesis de cada largo.
Usa build() de build5/mk5.py con otro recorte: cada plano = (fuente, segundo, (centro x, y, alto[, gamma]), hasta que segundo de la voz)."""
import os, sys
from concurrent.futures import ThreadPoolExecutor
H = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, H)
import hoja
P5 = os.path.join(H, "..", "build5", "mk5.py")
mk5 = {"__name__": "mk5", "__file__": P5}
exec(compile(open(P5, encoding="utf-8").read().replace("Short_A_Trinity_", "Short_A_"), P5, "exec"), mk5)
mk5["SRC"] = hoja.SRC; mk5["TAIL"] = .5
def crop(k, c):
    cx, y, h, *g = c
    return (f"crop=trunc(ih*{h}*4/3/2)*2:trunc(ih*{h}/2)*2:'min(max(iw*{cx}-ow/2,0),iw-ow)':trunc(ih*{y})" + (f",eq=gamma={g[0]}" if g else ""))
mk5["crop"] = crop
E = 99; TV = (.5, .01, .98); NOCHE = (.5, .01, .98, 1.3); W = lambda x, *g: (x, .02, .96, *g); M = lambda x: (x, .15, .82)
G = {1.0: {
 "Brian_ElUnicoQueLoConocia": dict(v="b1", split=[], mus=4,
   shots=[("R01", 778.2, (.55, .17, .83), 1.38), ("R01", 1211.55, (.45, .17, .83), 3.22), ("EV", 1051.2, W(.68), 5.91), ("EV", 1206.4, W(.5), 7.13), ("EV", 1193.4, W(.5), E)],
   cards=[(0, r"Todos querían\Na Dexter,"), (1.38, r"pero nadie sabía\Nquién era."), (3.22, r"El único que lo quiso\Nsin máscara"), (4.92, "fue Brian."), (5.91, r"Y Dexter lo mató…"), (7.13, r"para poder\Nseguir fingiendo.")]),
 "Brian_ElContenedor": dict(v="b2", split=[], mus=20,
   shots=[("EV", 1065.95, W(.5), 1.05), ("HB", 265.2, (.55, .07, .86), 2.44), ("BEBE", 212.2, (.55, .07, .86), 4.18), ("HB", 427.3, (.7, .07, .86), 5.7), ("EV", 714.3, W(.55, 1.15), E)],
   cards=[(0, r"Dexter y Brian salieron\Ndel mismo contenedor."), (2.44, r"A uno le dieron\Nuna familia."), (4.18, r"Al otro\Nlo encerraron."), (5.7, "Y al que encerraron…"), (7.05, r"lo llamamos\Nel monstruo.")]),
 "Homero_LosBolos": dict(v="h1", split=[], mus=36,
   shots=[("REN", 64.0, (.4, .0, .88), 1.61), ("MAG", 88.9, M(.4), 3.69), ("MAG", 340.1, M(.5), 4.99), ("MAGH", 175.0, TV, 6.1), ("SUENO", 72.0, TV, 7.64), ("MAG", 404.5, M(.55), E)],
   cards=[(0, r"Homero ya\Nhabía renunciado."), (1.61, r"Trabajaba en los bolos\Ny era feliz."), (3.69, r"Volvió con el jefe\Nque odiaba"), (4.99, "porque venía Maggie."), (6.1, r"Y nosotros\Nnos reíamos"), (7.64, r"del peor padre\Nde la tele.")]),
 "Homero_SerNadie": dict(v="h2", split=[], mus=27,
   shots=[("BURNS", 42.0, (.5, .0, .78), 2.74), ("MAG", 332.0, M(.35), 4.58), ("MAG", 346.0, M(.5), 6.73), ("MAGH", 201.6, TV, E)],
   cards=[(0, r"El jefe de Homero"), (1.07, r"ni siquiera sabe\Ncómo se llama."), (2.74, r"Y él vuelve\Ntodos los días."), (4.58, r"Porque aceptó ser\Nnadie en la planta…"), (6.73, r"para ser todo\Nen su casa.")]),
 "Chavo_ElRezo": dict(v="c1", split=[(3.34, .2), (4.87, .3), (6.44, .3)], mus=10,
   shots=[("RAT", 241.0, TV, 2.02), ("RAT", 278.2, NOCHE, 3.34), ("RAT", 310.0, NOCHE, 4.87), ("RAT", 773.3, TV, 6.44), ("RAT", 800.0, TV, E)],
   cards=[(0, r"Al Chavo todos\Nlo llamaron ratero,"), (2.02, r"y no había\Nrobado nada."), (3.34, r"Entonces fue\Na rezar."), (4.87, r"No para que\Natraparan al ladrón…"), (6.44, r"para que se\Nvolviera bueno.")]),
}, 1.05: {
 "Chavo_ElPeso": dict(v="c2", split=[], mus=44,
   shots=[("NAV2", 375.8, NOCHE, 2.65), ("NAV2", 338.2, NOCHE, 4.17), ("NAV2", 410.0, NOCHE, 6.57), ("NAV2", 430.5, NOCHE, E)],
   cards=[(0, r"Don Ramón no tenía\Nni para la renta."), (2.65, r"Pero vio al Chavo\Ncon frío,"), (4.17, r"y tiró un peso al piso\Npara que lo encontrara."), (6.57, "En esa vecindad,"), (7.54, r"el que menos tenía\Nera el que más daba.")]),
}}
if __name__ == "__main__":
    os.chdir(H); pedido = sys.argv[1:]
    for tempo, grp in G.items():
        mk5["TEMPO"] = tempo; mk5["S"] = {k: v for k, v in grp.items() if not pedido or k in pedido}
        with ThreadPoolExecutor(3) as ex:
            for r in ex.map(mk5["build"], mk5["S"]): print("ok", *r, flush=True)
