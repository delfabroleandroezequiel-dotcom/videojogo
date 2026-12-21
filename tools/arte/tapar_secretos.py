# Viste los muros secretos con el mismo arte de roca de la sala (2026-12-17, "se deschavan mucho").
# Antes la tapa la dibujaba exportar.py con poligonos lisos, una grieta clara y piedritas: se notaba.
#
# Para cada MuroSecretoN de la sala:
#   1. Saca las celdas tapadas (muro + cuarto) de los poligonos RocaN de ArteSecretoN (exportar.py).
#   2. Corre vestir_sala.py sobre una copia temporal de la sala con esas celdas como roca
#      (sin vida ni utileria): asi sale el arte de la sala "cerrada".
#   3. Del arte cerrado se queda con el relleno y los bordes alrededor del muro y los agrega al
#      _Arte.tscn como TapaSecretoN. Relleno y bordes de suelo/techo van en z 1 (sobre los objetos: el
#      cofre de adentro no se ve a traves de la roca); la cara de pared va en z -2, como los bordes de
#      la sala, para no tapar al jugador cuando se pega al muro.
#   4. En la sala, OverlayArte del muro pasa a apuntar a ../Arte/TapaSecretoN y se borra ArteSecretoN.
# Es idempotente: si el _Arte ya tiene TapaSecretoN, la reemplaza. No toca la geometria.
#
# Uso: python tools/arte/tapar_secretos.py <sala.tscn> [<sala_Arte.tscn>]
#   KIT se deduce del _Arte (CuevaBordes -> cueva). vestir_sala.py lo llama solo al final.
import os, re, sys, subprocess, tempfile
from PIL import Image

T = 32
src = sys.argv[1]
arte = sys.argv[2] if len(sys.argv) > 2 else src[:-5] + "_Arte.tscn"
nombre = os.path.splitext(os.path.basename(src))[0]
txt = open(src, encoding="utf-8").read()
atxt = open(arte, encoding="utf-8").read()
KIT = "cueva" if "CuevaBordes" in atxt else ("raices" if "RaicesBordes" in atxt else "mina")


def bloques(t):
    """(nombre, tipo, parent, cuerpo, inicio, fin) de cada nodo."""
    for m in re.finditer(r'\[node name="([^"]+)"(?: type="([^"]+)")? parent="([^"]+)"[^\]\n]*\]\n((?:[^\[\n].*\n|\n)*)', t):
        yield m.group(1), m.group(2), m.group(3), m.group(4), m.start(), m.end()


def vec(body, k):
    m = re.search(k + r' = Vector2\(([-\d.e]+), ([-\d.e]+)\)', body)
    return (float(m.group(1)), float(m.group(2))) if m else None


def num(body, k):
    m = re.search(k + r' = ([-\d.e]+)', body)
    return float(m.group(1)) if m else None


# ---------- 1. muros y celdas tapadas ----------
muros = []
for name, typ, parent, body, _, _ in bloques(txt):
    m = re.match(r"MuroSecreto(\d+)$", name)
    if not m or parent != ".": continue
    k = m.group(1)
    (px, py), w, h = vec(body, "position"), num(body, "Width") or 64.0, num(body, "Height") or 96.0  # Godot omite los valores por defecto de SecretWall
    wl, wr = px - w / 2, px + w / 2
    polys = []
    for n2, t2, p2, b2, _, _ in bloques(txt):
        if p2 == f"ArteSecreto{k}" and t2 == "Polygon2D" and n2.startswith("Roca"):
            v = list(map(float, re.search(r'polygon = PackedVector2Array\(([^)]*)\)', b2).group(1).split(",")))
            xs, ys = v[0::2], v[1::2]
            polys.append((min(xs), min(ys), max(xs), max(ys)))
    if not polys:
        # pasada anterior: las celdas quedaron guardadas como metadata en TapaSecretoN del _Arte
        mm = re.search(rf'\[node name="TapaSecreto{k}" type="Node2D" parent="\."\]\nmetadata/cara = (-?\d+)\n'
                       r'metadata/tapa = PackedFloat32Array\(([^)]*)\)', atxt)
        if not mm:
            print(f"MuroSecreto{k}: sin ArteSecreto{k} ni TapaSecreto{k}, se salta"); continue
        v = list(map(float, mm.group(2).split(",")))
        muros.append(dict(k=k, wl=wl, wr=wr, cara=int(mm.group(1)), tapa=[tuple(v[i:i + 4]) for i in range(0, len(v), 4)]))
        continue
    cara = -1 if any(abs(p[0] - wl) < 0.5 for p in polys) else 1
    tapa = []  # exportar agranda cada tapa un bloque, salvo del lado de la cara
    for (a, b, c, d) in polys:
        a2 = a if (cara < 0 and abs(a - wl) < 0.5) else a + T
        c2 = c if (cara > 0 and abs(c - wr) < 0.5) else c - T
        tapa.append((a2, b + T, c2, d - T))
    muros.append(dict(k=k, wl=wl, wr=wr, cara=cara, tapa=tapa))

if not muros:
    print("sin muros secretos para tapar"); sys.exit(0)

# ---------- 2. arte de la sala cerrada ----------
tmpd = tempfile.mkdtemp(prefix="tapar_")
extra_sub, extra_nod = [], []
for mu in muros:
    for j, (a, b, c, d) in enumerate(mu["tapa"]):
        sid = f"TapaR_{mu['k']}_{j}"
        extra_sub.append(f'[sub_resource type="RectangleShape2D" id="{sid}"]\nsize = Vector2({c - a:g}, {d - b:g})\n\n')
        extra_nod.append(f'[node name="TapaCerrada{mu["k"]}_{j}" type="CollisionShape2D" parent="Colisiones"]\n'
                         f'position = Vector2({(a + c) / 2:g}, {(b + d) / 2:g})\nshape = SubResource("{sid}")\n\n')
i_nodo = txt.index("[node ")
cerr = txt[:i_nodo] + "".join(extra_sub) + txt[i_nodo:] + "\n" + "".join(extra_nod)
nom_c = nombre + "__cerrada"
p_sala_c = os.path.join(tmpd, nom_c + ".tscn")
p_arte_c = os.path.join(tmpd, nom_c + "_Arte.tscn")
open(p_sala_c, "w", encoding="utf-8").write(cerr)
env = dict(os.environ, KIT=KIT, VIDA="0", TAPAR_INTERNO="1")
here = os.path.dirname(os.path.abspath(__file__))
subprocess.run([sys.executable, os.path.join(here, "vestir_sala.py"), p_sala_c, p_arte_c], check=True, env=env,
               stdout=subprocess.DEVNULL)
ctxt = open(p_arte_c, encoding="utf-8").read()
dir_rel = "assets/sprites/tiles/MinaBordes/Rellenos"
p_rel_c = f"{dir_rel}/Relleno_{nom_c}.png"
rel_c = Image.open(p_rel_c).convert("RGBA")
os.remove(p_rel_c)
if os.path.exists(p_rel_c + ".import"): os.remove(p_rel_c + ".import")
rel_pos = vec(re.search(r'\[node name="Relleno" type="Sprite2D" parent="Roca"\]\n((?:[^\[\n].*\n)*)', ctxt).group(1), "position")
lineas_c = []
for name, typ, parent, body, _, _ in bloques(ctxt):
    if parent == "Roca/Bordes" and typ == "Line2D":
        v = list(map(float, re.search(r'points = PackedVector2Array\(([^)]*)\)', body).group(1).split(",")))
        lineas_c.append((re.match(r"[A-Za-z]+", name).group(0).lower(), list(zip(v[0::2], v[1::2])),
                         re.search(r'texture = ExtResource\("([^"]+)"\)', body).group(1)))


# ---------- 3. recorte alrededor de cada muro ----------
def recortar(pts, r):
    """Partes de la polilinea dentro del rectangulo r (Liang-Barsky por tramo)."""
    x0, y0, x1, y1 = r; runs, cur = [], []
    for (ax, ay), (bx, by) in zip(pts, pts[1:]):
        dx, dy = bx - ax, by - ay; t0, t1 = 0.0, 1.0; ok = True
        for p, q in ((-dx, ax - x0), (dx, x1 - ax), (-dy, ay - y0), (dy, y1 - ay)):
            if p == 0:
                if q < 0: ok = False; break
            else:
                t = q / p
                if p < 0: t0 = max(t0, t)
                else: t1 = min(t1, t)
        if not ok or t0 >= t1:
            if len(cur) > 1: runs.append(cur)
            cur = []; continue
        pa = (ax + t0 * dx, ay + t0 * dy); pb = (ax + t1 * dx, ay + t1 * dy)
        if cur and abs(cur[-1][0] - pa[0]) < 0.01 and abs(cur[-1][1] - pa[1]) < 0.01: cur.append(pb)
        else:
            if len(cur) > 1: runs.append(cur)
            cur = [pa, pb]
        if t1 < 1.0:
            runs.append(cur); cur = []
    if len(cur) > 1: runs.append(cur)
    return runs


nuevos_ext, nuevos_nod = [], []
for mu in muros:
    k = mu["k"]
    xa = min(t[0] for t in mu["tapa"]) - T; ya = min(t[1] for t in mu["tapa"]) - T
    xb = max(t[2] for t in mu["tapa"]) + T; yb = max(t[3] for t in mu["tapa"]) + T
    # del lado del jugador: la cara de pared asoma ~30 px al aire; suelo y techo se cortan justo en la cara
    if mu["cara"] < 0: r_pared, r_resto, xa_rel = (mu["wl"] - 34, ya, xb, yb), (mu["wl"], ya, xb, yb), mu["wl"]  # el relleno no pasa la cara: taparía el borde del piso de este lado
    else: r_pared, r_resto, xa_rel = (xa, ya, mu["wr"] + 34, yb), (xa, ya, mu["wr"], yb), xa
    xb_rel = xb if mu["cara"] < 0 else mu["wr"]
    # relleno de la sala cerrada en esa caja (afuera de la tapa es igual al de siempre)
    ix0, iy0 = int(xa_rel - rel_pos[0]), int(ya - rel_pos[1])
    ix1, iy1 = int(xb_rel - rel_pos[0]), int(yb - rel_pos[1])
    crop = rel_c.crop((ix0, iy0, ix1, iy1))
    p_png = f"{dir_rel}/Relleno_{nombre}_Secreto{k}.png"
    crop.save(p_png)
    nuevos_ext.append(f'[ext_resource type="Texture2D" path="res://{p_png}" id="tx_tapa{k}"]\n')
    meta = ", ".join(f"{v:g}" for t4 in mu["tapa"] for v in t4)
    nuevos_nod.append(f'[node name="TapaSecreto{k}" type="Node2D" parent="."]\nmetadata/cara = {mu["cara"]}\n'
                      f'metadata/tapa = PackedFloat32Array({meta})\n\n'
                      f'[node name="Relleno" type="Sprite2D" parent="TapaSecreto{k}"]\n'
                      f'z_index = 1\nposition = Vector2({xa_rel:g}, {ya:g})\ntexture = ExtResource("tx_tapa{k}")\ncentered = false\n\n')
    n = 0
    for kind, pts, tex in lineas_c:
        for run in recortar(pts, r_pared if kind == "pared" else r_resto):
            n += 1
            pt = ", ".join(f"{x:.1f}, {y:.1f}" for x, y in run)
            nuevos_nod.append(f'[node name="{kind.capitalize()}{n}" type="Line2D" parent="TapaSecreto{k}"]\n'
                              f'z_index = {-2 if kind == "pared" else 1}\ntexture_repeat = 2\npoints = PackedVector2Array({pt})\nwidth = 32.0\n'
                              f'texture = ExtResource("{tex}")\ntexture_mode = 1\njoint_mode = 2\n\n')
    print(f"TapaSecreto{k}: cara {'oeste' if mu['cara'] < 0 else 'este'}, {len(mu['tapa'])} tapas, {n} bordes")

# ---------- 4. escribir _Arte y sala ----------
# fuera lo de una pasada anterior
atxt = re.sub(r'\[ext_resource type="Texture2D" path="[^"]*_Secreto\d+\.png" id="tx_tapa\d+"\]\n', "", atxt)
quitar = [(s, e) for n2, t2, p2, b2, s, e in bloques(atxt)
          if re.match(r"TapaSecreto\d+$", n2) and p2 == "." or re.match(r"TapaSecreto\d+$", p2)]
for s, e in reversed(quitar): atxt = atxt[:s] + atxt[e:]
i_ext = atxt.index("\n[node ") if "[ext_resource" in atxt else atxt.index("[node ")
atxt = atxt[:i_ext].rstrip("\n") + "\n" + "".join(nuevos_ext) + atxt[i_ext:]
atxt = atxt.rstrip("\n") + "\n\n" + "".join(nuevos_nod)
open(arte, "w", encoding="utf-8").write(atxt)

for mu in muros:
    k = mu["k"]
    txt = re.sub(rf'(\[node name="MuroSecreto{k}"[^\]]*\]\n(?:[^\[\n].*\n)*?)OverlayArte = NodePath\("[^"]*"\)',
                 rf'\1OverlayArte = NodePath("../Arte/TapaSecreto{k}")', txt)
    quitar = [(s, e) for n2, t2, p2, b2, s, e in bloques(txt) if n2 == f"ArteSecreto{k}" and p2 == "." or p2 == f"ArteSecreto{k}"]
    for s, e in reversed(quitar): txt = txt[:s] + txt[e:]
open(src, "w", encoding="utf-8").write(txt)
print("listo", src)
