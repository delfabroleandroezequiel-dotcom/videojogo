"""Draw each room, measure it against the Afterimage rules and check reachability.
usage: python verificar.py outdir"""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from collections import deque
from PIL import Image, ImageDraw
import importlib
MOD = importlib.import_module(os.environ.get('SALAS_MOD', 'salas'))
SALAS = MOD.SALAS

out = sys.argv[1]; os.makedirs(out, exist_ok=True)
DESPUES = len(sys.argv) > 2 and sys.argv[2] == 'despues'
# DOBLE=1: el jugador ya tiene doble salto (sube hasta 5 celdas)
DOBLE = os.environ.get('DOBLE') == '1'
RAMPA = set("abcd")


def soporte(s, x, y):  # cell (x,y) can be stood in (feet on its bottom edge)
    if s.solido(x, y) or s.g[y][x] in RAMPA: return False
    if y - 1 < 0 or s.solido(x, y - 1): return False
    b = s.g[y + 1][x] if y + 1 < s.H else '#'
    return b in "#=" or b in RAMPA


def puestos(s, extra_solidos=()):
    sol = set(extra_solidos)
    P = set()
    for y in range(1, s.H - 1):
        for x in range(s.W):
            if (x, y) in sol or (x, y - 1) in sol: continue
            if soporte(s, x, y) or (x, y + 1) in sol and not s.solido(x, y) and not s.solido(x, y - 1):
                P.add((x, y))
    return P


def libre(s, x, y, sol):
    return not s.solido(x, y) and (x, y) not in sol


def arco_libre(s, x0, y0, x1, y1, sol):
    """Rough jump arc check: rise to min(y0,y1)-1 at the takeoff column, then travel across."""
    top = min(y0, y1) - (1 if y1 <= y0 else 0)
    for y in range(top - 1, y0 + 1):          # rise at x0 (body = 2 cells)
        if not libre(s, x0, y, sol): return False
    step = 1 if x1 >= x0 else -1
    for x in range(x0, x1 + step, step):
        for y in (top - 1, top):
            if not libre(s, x, y, sol): return False
    return True


def vecinos(s, P, escal, sol, max_sube=None):
    if max_sube is None: max_sube = 5 if DOBLE else 2
    E = {}
    for (x, y) in P:
        n = []
        for dx in (-1, 1):  # walk, incl. ramps (±1 row)
            for dy in (0, -1, 1):
                q = (x + dx, y + dy)
                if q in P and (dy == 0 or s.g[y + 1][x] in RAMPA or s.g[q[1] + 1][q[0]] in RAMPA
                               or s.g[y][x + dx] in RAMPA):
                    n.append(q)
        for dx in range(-6, 7):  # jumps and drops
            for dy in range(-max_sube, 14):
                q = (x + dx, y + dy)
                if q == (x, y) or q not in P: continue
                if dy < 0 and abs(dx) > 4: continue
                if dy == 0 and abs(dx) > 5: continue
                if dy > 0 and abs(dx) > 6: continue
                if dy > 0:  # drop: drift at the top to column xm, fall, drift at the bottom
                    lo, hi = min(x, x + dx), max(x, x + dx)
                    for xm in range(lo - 2, hi + 3):
                        a, b = min(x, xm), max(x, xm)
                        if not all(libre(s, xx, y - 1, sol) and libre(s, xx, y, sol) for xx in range(a, b + 1)):
                            continue
                        if not all(libre(s, xm, yy, sol) for yy in range(y - 1, y + dy + 1)):
                            continue
                        a, b = min(xm, x + dx), max(xm, x + dx)
                        if all(libre(s, xx, y + dy - 1, sol) and libre(s, xx, y + dy, sol) for xx in range(a, b + 1)):
                            n.append(q); break
                elif arco_libre(s, x, y, q[0], q[1], sol):
                    n.append(q)
        E[(x, y)] = n
    for (cx, a, b) in escal:  # ladders: every cell of the column links up/down + to stands beside
        col = [(cx, y) for y in range(a, b + 1)]
        for i, c in enumerate(col):
            if c in sol: continue  # una trampilla cerrada corta la escalera
            E.setdefault(c, [])
            if i and col[i - 1] not in sol: E[c].append(col[i - 1])
            if i + 1 < len(col) and col[i + 1] not in sol: E[c].append(col[i + 1])
            for q in ((cx, c[1]), (cx - 1, c[1]), (cx + 1, c[1]), (cx - 2, c[1]), (cx + 2, c[1]), (cx, c[1] - 1)):
                if q in P and q != c:
                    E[c].append(q); E.setdefault(q, []).append(c)
    return E


def alcanzables(E, inicio):
    seen = {inicio}; dq = deque([inicio])
    while dq:
        c = dq.popleft()
        for q in E.get(c, []):
            if q not in seen: seen.add(q); dq.append(q)
    return seen


def dibujar(s, P, R, path):
    S = 8
    im = Image.new("RGB", (s.W * S, s.H * S), (40, 42, 50)); d = ImageDraw.Draw(im)
    for y in range(s.H):
        for x in range(s.W):
            c = s.g[y][x]
            if c == '#': d.rectangle([x*S, y*S, x*S+S-1, y*S+S-1], fill=(18, 18, 22))
            elif c == '=': d.rectangle([x*S, y*S, x*S+S-1, y*S+2], fill=(200, 160, 90))
            elif c in RAMPA:
                X, Y = x * S, y * S
                pts = {'a': [(X, Y+S), (X+S, Y+S/2), (X+S, Y+S)], 'b': [(X, Y+S/2), (X+S, Y), (X+S, Y+S), (X, Y+S)],
                       'c': [(X, Y), (X+S, Y+S/2), (X+S, Y+S), (X, Y+S)], 'd': [(X, Y+S/2), (X+S, Y+S), (X, Y+S)]}[c]
                d.polygon(pts, fill=(18, 18, 22))
    for y in range(s.H):  # surface lip
        for x in range(s.W):
            if s.g[y][x] == '#' and y > 0 and not s.solido(x, y - 1) and s.g[y-1][x] not in RAMPA:
                d.line([x*S, y*S, x*S+S-1, y*S], fill=(120, 110, 95))
    for (x, y) in P:
        col = (60, 170, 90) if (x, y) in R else (170, 60, 60)
        d.rectangle([x*S+3, y*S+3, x*S+4, y*S+4], fill=col)
    for (cx, a, b) in s.escaleras:
        d.line([cx*S+S/2, a*S, cx*S+S/2, (b+1)*S], fill=(220, 180, 60), width=2)
    colores = {"jugador": (80, 200, 255), "hoguera": (255, 210, 80), "cofre": (255, 230, 120), "reja": (230, 90, 230),
               "palanca": (230, 90, 230), "ascensor": (120, 200, 255), "derrumbe": (255, 140, 60), "muro": (255, 140, 60),
               "grisu": (150, 220, 120), "podrido": (255, 140, 60), "pendiente": (120, 255, 200),
               "cubo": (255, 120, 40), "llave": (255, 240, 60), "placa": (160, 120, 255)}
    for c in s.cosas:
        col = colores.get(c["tipo"], (240, 70, 70))
        X, Y = c["cx"] * S + S / 2, c["cy"] * S + S / 2
        d.ellipse([X-4, Y-4, X+4, Y+4], fill=col)
        d.text((X+5, Y-10), c["tipo"][:4], fill=col)
    for e in s.salidas:
        X, Y = e["cx"] * S + S / 2, e["cy"] * S + S / 2
        d.rectangle([X-5, Y-5, X+5, Y+5], outline=(80, 255, 140), width=2)
        d.text((X-40 if e["lado"] == "este" else X+7, Y+6), e["nombre"], fill=(80, 255, 140))
    d.rectangle([4, s.H*S-4-2*S, 4+S, s.H*S-4], fill=(255, 80, 80))  # 1 player height
    im.save(path)


def metricas(s, P):
    # surfaces: standing cells → per screen (24 x 13 cells) distinct levels and runs
    lv, segs = [], []
    for sy in range(0, max(1, s.H - 13 + 1), 6):
        for sx in range(0, max(1, s.W - 24 + 1), 12):
            win = [(x, y) for (x, y) in P if sx <= x < sx + 24 and sy <= y < sy + 13]
            if len(win) < 6: continue
            hs = sorted({y for _, y in win}); levels = []
            for h in hs:
                if not levels or h - levels[-1] > 1: levels.append(h)
            runs = 0
            for y in hs:
                xs = sorted(x for x, yy in win if yy == y)
                runs += 1 + sum(1 for a, b in zip(xs, xs[1:]) if b != a + 1)
            lv.append(len(levels)); segs.append(runs)
    longest = 0
    for y in range(s.H):
        run = 0
        for x in range(s.W):
            run = run + 1 if (x, y) in P else 0; longest = max(longest, run)
    return sum(lv) / max(1, len(lv)), sum(segs) / max(1, len(segs)), longest


for f in SALAS:
    s = f()
    # temporary blockers: closed gates and the charged wall
    sol = set()
    for c in s.cosas:
        if c["tipo"] == "reja":
            sol |= {(c["cx"], c["cy"] - k) for k in range(c["alto"])}
        if c["tipo"] == "muro":
            sol |= {(c["cx"], c["cy"] - k) for k in range(5)}
        sol |= {tuple(k) for k in c.get("bloquea", [])}  # agua que solo se cruza nadando, trampillas cerradas
        if c["tipo"] == "escombro" and not DESPUES:
            sol |= {(c["cx"] + i, c["cy"] - k) for i in range(c.get("ancho", 2)) for k in range(c["alto"])}
    P = puestos(s, sol)
    P -= {tuple(k) for c in s.cosas for k in c.get("sin_pie", [])}  # agua honda: sin nado no se hace pie
    # en el juego los pies suben hasta el borde de arriba de la escalera (Y(a)): o sea, parado en la fila a-1
    escal = [(cx, a - 1, b) for (cx, a, b) in s.escaleras]
    for c in s.cosas:  # the lift behaves like a ladder you can step off at any height
        if c["tipo"] == "ascensor":
            escal.append((c["cx"], c["hasta"] - 1, c["cy"]))
        if c["tipo"] == "cangilones":  # el lado de carga sube como una escalera de la que te bajás
            escal.append((c["cx"], c["arriba"], c["cy"]))
    for c in s.cosas:
        if c["tipo"] == "contrapeso":  # en reposo, las dos plataformas son como tablones
            for xc in (c["x_px"] - c["sep"] / 2, c["x_px"] + c["sep"] / 2):
                for xx in range(int((xc - 36) // 32), int((xc + 36) // 32) + 1):
                    if not s.solido(xx, c["cy"]) and not s.solido(xx, c["cy"] - 1):
                        P.add((xx, c["cy"]))
    for c in s.cosas:
        if c["tipo"] == "ascensor":
            P |= {(c["cx"], y) for y in range(c["hasta"] - 1, c["cy"] + 1)}
        if c["tipo"] == "derrumbe" and DESPUES:
            piso = c["cy"] + 1
            alto = c["escombro"] // 32
            sol |= {(x, y) for x in range(c["cx"] - c["ancho"] // 2, c["cx"] + c["ancho"] // 2 + 1)
                    for y in range(piso - alto, piso)}
    if DESPUES: P = puestos(s, sol) | {p for p in P if p[0] == -99}
    for c in s.cosas:
        if c["tipo"] == "ascensor":
            P |= {(c["cx"], y) for y in range(c["hasta"] - 1, c["cy"] + 1)}
        if c["tipo"] == "cangilones":
            P |= {(c["cx"], y) for y in range(c["arriba"], c["cy"] + 1)}
    for c in s.cosas:
        if c["tipo"] == "acido":
            P = {p for p in P if not (c["cx"] <= p[0] <= c["hasta"] and p[1] >= c["cy"])}
    P_suelo = set(P)
    cubiertas = []
    for c in s.cosas:
        if c["tipo"] != "via": continue
        for linea in [c["puntos"]] + ([[c["puntos"][c["desde"]]] + list(c["desvio"]) + [c["puntos"][c["hasta"]]]] if c.get("desvio") else []):
            cel = []
            for (ax, ay), (bx, by) in zip(linea, linea[1:]):
                n = max(abs(bx - ax), 1)
                for k in range(n + 1):
                    px = round(ax + (bx - ax) * k / n); py = round(ay + (by - ay) * k / n) - 2
                    if not s.solido(px, py) and not s.solido(px, py - 1) and (not cel or cel[-1] != (px, py)):
                        cel.append((px, py))
            cubiertas.append(cel)
            P |= set(cel)
    for c in s.cosas:  # noria horizontal: el borde de los baldes te lleva en un solo sentido
        if c["tipo"] == "cangilonesH":
            a, b = sorted((c["cx"], c["hasta"]))
            cel = [(xx, c["cy"]) for xx in range(a, b + 1) if not s.solido(xx, c["cy"]) and not s.solido(xx, c["cy"] - 1)]
            if c.get("sentido", 1) < 0: cel = cel[::-1]
            P |= set(cel); cubiertas.append(("una", cel))
    E = vecinos(s, P, escal, sol)
    for cel in cubiertas:  # riding: the deck carries you both ways along the rail
        if isinstance(cel, tuple):
            for a, b in zip(cel[1], cel[1][1:]): E[a].append(b)
            continue
        for a, b in zip(cel, cel[1:]):
            E[a].append(b); E[b].append(a)
    # Cuerdas, lianas, sogas y raíces que se hunden (Raíces, 2026-12-20): el verificador no simula el
    # balanceo, así que cada pieza declara qué puestos une: une=[(a, b), ...], ida y vuelta salvo
    # une_ida=[...] (una sola vía). Los puestos se suman aunque estén en el aire (la punta de la liana).
    for c in s.cosas:
        for a, b in c.get("une", []):
            P.update((a, b)); E.setdefault(a, []).append(b); E.setdefault(b, []).append(a)
        for a, b in c.get("une_ida", []):
            P.update((a, b)); E.setdefault(a, []).append(b); E.setdefault(b, [])
    ini = next((c["cx"], c["cy"]) for c in s.cosas if c["tipo"] == "jugador")
    R = alcanzables(E, ini)
    dibujar(s, P, R, os.path.join(out, s.nombre + ".png"))
    niv, piezas, plano = metricas(s, P_suelo)
    print(f"\n== {s.nombre}  {s.W*32}x{s.H*32}px  pisos/pantalla {niv:.1f}  tramos/pantalla {piezas:.1f}  plano max {plano*32}px")
    # from every entry, which exits / things are reachable
    entradas = [("jugador", ini)] + [(e["nombre"], (e["cx"], e["cy"])) for e in s.salidas if e["lado"] in ("este", "oeste")]
    entradas += [("llegada%d" % i, p) for i, p in enumerate(getattr(s, "llegadas", []))]
    for nom, p0 in entradas:
        if p0 not in P and nom != "jugador":
            # step one cell inside the room
            p0 = next(((p0[0] + dx, p0[1]) for dx in (1, -1, 2, -2, 3, -3) if (p0[0] + dx, p0[1]) in P), p0)
        Rr = alcanzables(E, p0)
        hits = []
        for e in s.salidas:
            cell = (e["cx"], e["cy"])
            near = {(cell[0] + dx, cell[1] + dy) for dx in range(-2, 3) for dy in range(-1, 2)}
            if e["lado"] == "abajo":
                ok = any(abs(x - cell[0]) <= 3 and all(libre(s, cell[0], yy, sol) for yy in range(y, s.H)) for (x, y) in Rr)
                hits.append(f"{e['nombre']}:{'si' if ok else 'NO'}"); continue
            hits.append(f"{e['nombre']}:{'si' if near & Rr else 'NO'}")
        cosas = []
        for c in s.cosas:
            if c["tipo"] in ("cofre", "palanca", "hoguera", "pendiente", "llave", "placa"):
                cell = (c["cx"], c["cy"])
                near = {(cell[0] + dx, cell[1] + dy) for dx in range(-1, 2) for dy in range(-1, 2)}
                cosas.append(f"{c.get('nombre', c['tipo'])}:{'si' if near & Rr else 'no'}")
        print(f"  desde {nom:18s} -> " + "  ".join(hits) + "  |  " + "  ".join(cosas))
