# Genera la escena de arte de una sala de la Mina nueva a partir de sus colisiones.
# Uso: python vestir.py <sala.tscn> <salida_arte.tscn> [flip]
# Capas (plan Afterimage, DisenoNiveles 6f):
#   Roca/Relleno  -> poligonos casi negros y lisos (el relleno no lleva detalle)
#   Roca/Bordes   -> Line2D con textura repetida: suelo (grava), pared (filo), techo (estalactitas)
#   Tablones      -> NinePatchRect con sogas en las puntas
import re, sys, math

src, out = sys.argv[1], sys.argv[2]
# KIT=cueva (2026-12-16): bordes de musgo de CuevaBordes/, relleno verde casi negro, sin marcos ni faroles de mina
# ni la vida de mina; la deco de cueva la pone tools/arte/deco_cueva.py.
import os
KIT = os.environ.get("KIT", "mina")
# KIT=raices (2026-12-20): bordes de raíces azul-violeta de RaicesBordes/, sin nada de mina; deco en deco_raices.py.
DIR_BORDES = {"cueva": "CuevaBordes", "raices": "RaicesBordes", "desierto": "DesiertoBordes"}.get(KIT, "MinaBordes")
FLIP = len(sys.argv) > 3 and sys.argv[3] == "flip"
txt = open(src, encoding="utf-8").read()
C = 32

shapes = {m.group(1): tuple(map(float, m.group(2, 3))) for m in re.finditer(
    r'\[sub_resource type="RectangleShape2D" id="([^"]+)"\]\s*size = Vector2\(([-\d.]+), ([-\d.]+)\)', txt)}

def nodes():
    for m in re.finditer(r'\[node name="([^"]+)" type="([^"]+)" parent="([^"]+)"[^\]\n]*\]\n((?:[^\[\n].*\n|\n)*)', txt):
        yield m.group(1), m.group(2), m.group(3), m.group(4)

rects, polys, tablones = [], [], []
plataformas = []  # todas las one-way (podridas incluidas): un marco no puede quedar detras de una
for name, typ, parent, body in nodes():
    if parent in ("Colisiones", "PlataformasOneWay") and typ == "CollisionShape2D":
        pos = re.search(r'position = Vector2\(([-\d.]+), ([-\d.]+)\)', body)
        sh = re.search(r'shape = SubResource\("([^"]+)"\)', body)
        if not (pos and sh): continue
        w, h = shapes[sh.group(1)]
        x, y = float(pos.group(1)), float(pos.group(2))
        r = (x - w / 2, y - h / 2, x + w / 2, y + h / 2)
        if parent == "Colisiones": rects.append(r)
        else: plataformas.append(r)
        if parent != "Colisiones" and "Podrido" not in name: tablones.append(r)
    if parent == "Colisiones" and typ == "CollisionPolygon2D":
        pts = re.search(r'polygon = PackedVector2Array\(([^)]*)\)', body).group(1)
        v = list(map(float, pts.split(",")))
        polys.append([(v[i], v[i + 1]) for i in range(0, len(v), 2)])

lim = {k: int(re.search(k + r' = (-?\d+)', txt).group(1)) for k in
       ("CameraLimitLeft", "CameraLimitRight", "CameraLimitTop", "CameraLimitBottom")}
X0, X1, Y0, Y1 = lim["CameraLimitLeft"], lim["CameraLimitRight"], lim["CameraLimitTop"], lim["CameraLimitBottom"]
NX, NY = (X1 - X0) // C, (Y1 - Y0) // C

solid = [[False] * NX for _ in range(NY)]
for (a, b, c, d) in rects:
    for j in range(NY):
        for i in range(NX):
            cx, cy = X0 + i * C + C / 2, Y0 + j * C + C / 2
            if a <= cx <= c and b <= cy <= d: solid[j][i] = True

def S(i, j):
    if i < 0 or j < 0 or i >= NX or j >= NY: return True  # afuera de la sala = roca
    return solid[j][i]

# Bordes de celda roca|aire, unidos en tramos. Cada tramo va con la roca a la derecha
# del sentido de avance (normal hacia la roca = (-dy, dx) con y hacia abajo).
segs = []  # (tipo, p0, p1)
for j in range(NY):  # suelos (aire arriba) y techos (aire abajo)
    for kind, dj in (("suelo", -1), ("techo", 1)):
        i = 0
        while i < NX:
            if solid[j][i] and not S(i, j + dj):
                k = i
                while k < NX and solid[j][k] and not S(k, j + dj): k += 1
                y = Y0 + (j if kind == "suelo" else j + 1) * C
                xa, xb = X0 + i * C, X0 + k * C
                segs.append((kind, (xa, y), (xb, y)) if kind == "suelo" else (kind, (xb, y), (xa, y)))
                i = k
            else: i += 1
for i in range(NX):  # paredes
    for side, di in (("izq", -1), ("der", 1)):
        j = 0
        while j < NY:
            if solid[j][i] and not S(i + di, j):
                k = j
                while k < NY and solid[k][i] and not S(i + di, k): k += 1
                x = X0 + (i if side == "izq" else i + 1) * C
                ya, yb = Y0 + j * C, Y0 + k * C
                # roca a la derecha del avance: cara izquierda de la roca se recorre hacia arriba
                segs.append(("pared", (x, yb), (x, ya)) if side == "izq" else ("pared", (x, ya), (x, yb)))
                j = k
            else: j += 1

# Rampas: la cara de arriba (la diagonal) es suelo.
for pg in polys:
    n = len(pg)
    for t in range(n):
        p, q = pg[t], pg[(t + 1) % n]
        if p[0] != q[0] and p[1] != q[1]:
            a, b = (p, q) if p[0] < q[0] else (q, p)
            segs.append(("suelo", a, b))

# ---------- Roca con contorno redondeado ----------
# 1) Godot une bloques y rampas en contornos (tools/arte/unir_contornos.gd).
# 2) Mascara exacta de roca a 1 px (para saber de que lado esta la roca).
# 3) Cada esquina se redondea con un arco; la cuña se recorta (convexa) o se rellena (concava)
#    en la imagen del relleno, y los bordes siguen el arco.
import json, os, subprocess
from PIL import Image, ImageDraw
GODOT = os.environ.get("GODOT", r"C:/Users/delfa/Desktop/GODOT/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe")
RADIO = float(os.environ.get("RADIO", "14"))
nombre = os.path.splitext(os.path.basename(src))[0]
tmp = os.path.join(os.environ.get("TEMP", "."), f"contornos_{nombre}")
piezas = [[a, b, c, b, c, d, a, d] for (a, b, c, d) in rects] + [[v for pt in pg for v in pt] for pg in polys]
json.dump(piezas, open(tmp + "_in.json", "w"))
subprocess.run([GODOT, "--headless", "--path", ".", "--script", "res://tools/arte/unir_contornos.gd", "--",
                os.path.abspath(tmp + "_in.json"), os.path.abspath(tmp + "_out.json")], check=True,
               stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
lazos = json.load(open(tmp + "_out.json"))

M = 64  # margen de la imagen alrededor de la sala
IW, IH = X1 - X0 + 2 * M, Y1 - Y0 + 2 * M
def img_xy(x, y): return (x - X0 + M, y - Y0 + M)
mask = Image.new("L", (IW, IH), 0); dm = ImageDraw.Draw(mask)
for (a, b, c, d) in rects: dm.rectangle([img_xy(a, b), (img_xy(c, d)[0] - 1, img_xy(c, d)[1] - 1)], fill=255)
for pg in polys: dm.polygon([img_xy(x, y) for x, y in pg], fill=255)
mpx = mask.load()
def roca(x, y):
    u, v = img_xy(x, y); u, v = int(math.floor(u)), int(math.floor(v))
    if u < 0 or v < 0 or u >= IW or v >= IH: return True
    return mpx[u, v] > 0
def en_limite(p, q):
    return (p[0] == q[0] and p[0] in (X0, X1)) or (p[1] == q[1] and p[1] in (Y0, Y1))

def unit(dx, dy):
    l = math.hypot(dx, dy); return (dx / l, dy / l) if l else (0.0, 0.0)

relleno = mask.copy(); dr = ImageDraw.Draw(relleno)
cadenas = []  # polilíneas con la roca a la derecha
for lz in lazos:
    f = lz["p"]; V = [(f[i], f[i + 1]) for i in range(0, len(f), 2)]
    # sacar puntos repetidos y colineales
    lim = []
    for v in V:
        if not lim or math.hypot(v[0] - lim[-1][0], v[1] - lim[-1][1]) > 0.01: lim.append(v)
    if len(lim) > 1 and math.hypot(lim[0][0] - lim[-1][0], lim[0][1] - lim[-1][1]) < 0.01: lim.pop()
    V = []
    n = len(lim)
    for i in range(n):
        a, b, c = lim[i - 1], lim[i], lim[(i + 1) % n]
        if abs((b[0] - a[0]) * (c[1] - b[1]) - (b[1] - a[1]) * (c[0] - b[0])) > 1e-6: V.append(b)
    n = len(V)
    if n < 3: continue
    # orientar: roca a la derecha (normal (-dy, dx) con y hacia abajo)
    votos = 0
    for i in range(n):
        p, q = V[i], V[(i + 1) % n]; ux, uy = unit(q[0] - p[0], q[1] - p[1])
        mx, my = (p[0] + q[0]) / 2, (p[1] + q[1]) / 2
        votos += 1 if roca(mx - uy * 2, my + ux * 2) else -1
    if votos < 0: V.reverse()
    # tramos que valen: roca de un lado y aire del otro, y no sobre el borde de la sala
    keep = []
    for i in range(n):
        p, q = V[i], V[(i + 1) % n]; ux, uy = unit(q[0] - p[0], q[1] - p[1])
        mx, my = (p[0] + q[0]) / 2, (p[1] + q[1]) / 2
        keep.append(roca(mx - uy * 2, my + ux * 2) and not roca(mx + uy * 2, my - ux * 2) and not en_limite(p, q))
    # redondear: cada vertice entre dos tramos validos se cambia por un arco
    P, K = [], []  # puntos y si el tramo que SALE de cada punto vale
    for i in range(n):
        prev, v, nxt = V[i - 1], V[i], V[(i + 1) % n]
        if keep[i - 1] and keep[i]:
            ax, ay = unit(prev[0] - v[0], prev[1] - v[1]); bx, by = unit(nxt[0] - v[0], nxt[1] - v[1])
            th = math.acos(max(-1, min(1, ax * bx + ay * by)))
            la = math.hypot(prev[0] - v[0], prev[1] - v[1]); lb = math.hypot(nxt[0] - v[0], nxt[1] - v[1])
            t = RADIO / math.tan(th / 2); t = min(t, la / 2 - 0.5, lb / 2 - 0.5)
            r = t * math.tan(th / 2)
            if t > 1 and r > 1:
                p1 = (v[0] + ax * t, v[1] + ay * t); p2 = (v[0] + bx * t, v[1] + by * t)
                bix, biy = unit(ax + bx, ay + by); dc = r / math.sin(th / 2)
                cx, cy = v[0] + bix * dc, v[1] + biy * dc
                a1 = math.atan2(p1[1] - cy, p1[0] - cx); a2 = math.atan2(p2[1] - cy, p2[0] - cx)
                da = (a2 - a1 + math.pi) % (2 * math.pi) - math.pi
                pasos = max(2, int(abs(da) * r / 4))
                arco = [(cx + r * math.cos(a1 + da * k / pasos), cy + r * math.sin(a1 + da * k / pasos)) for k in range(pasos + 1)]
                # cuña entre la esquina y el arco: convexa (roca) se recorta, concava (aire) se rellena
                convexa = roca(v[0] + bix * 1.5, v[1] + biy * 1.5)
                dr.polygon([img_xy(*v)] + [img_xy(*pt) for pt in arco], fill=0 if convexa else 255)
                for pt in arco: P.append(pt); K.append(True)
                K[-1] = keep[i]
                continue
        P.append(v); K.append(keep[i])
    # partir en cadenas por los tramos que no valen
    m = len(P)
    if all(K):
        cadenas.append(P + [P[0]]); continue
    s0 = K.index(False)
    cur = []
    for k in range(1, m + 1):
        i = (s0 + k) % m
        if not cur: cur = [P[i]]
        if K[i]: cur.append(P[(i + 1) % m])
        else:
            if len(cur) > 1: cadenas.append(cur)
            cur = []
    if len(cur) > 1: cadenas.append(cur)

# Relleno: una sola imagen de color liso con la forma ya redondeada.
FILL_RGB = {"cueva": (7, 23, 20), "raices": (12, 11, 23), "desierto": (27, 16, 10)}.get(KIT, (25, 28, 34))
dir_relleno = "assets/sprites/tiles/MinaBordes/Rellenos"
os.makedirs(dir_relleno, exist_ok=True)
ruta_relleno = f"{dir_relleno}/Relleno_{nombre}.png"
# Se achica unos px hacia adentro: la parte lisa de las tiras lo tapa en el borde, y así
# nunca asoma entre las piedras del labio. Afuera de la sala cuenta como roca para no abrir huecos.
from PIL import ImageFilter
ACHIQUE = int(os.environ.get("ACHIQUE", "5"))
if ACHIQUE > 0:
    ext = relleno.copy(); de = ImageDraw.Draw(ext)
    for caja in ((0, 0, IW, M), (0, IH - M, IW, IH), (0, 0, M, IH), (IW - M, 0, IW, IH)):
        de.rectangle([caja[0], caja[1], caja[2] - 1, caja[3] - 1], fill=255)
    ext = ext.filter(ImageFilter.MinFilter(2 * ACHIQUE + 1))
    ins = Image.new("L", (IW, IH), 0); ImageDraw.Draw(ins).rectangle([M, M, IW - M - 1, IH - M - 1], fill=255)
    relleno = Image.composite(ext, relleno, ins)
out_img = Image.new("RGBA", (IW, IH), FILL_RGB + (0,))
out_img.putalpha(relleno)
solido = Image.new("RGBA", (IW, IH), FILL_RGB + (255,))
img_relleno = Image.composite(solido, out_img, relleno)
# Salas muy largas (la carrera de vagoneta, 2026-12-19): una textura no puede pasar de 16384 px,
# así que el relleno se parte en franjas de TROZO px de ancho, una imagen y un Sprite2D por franja.
TROZO = 8192
trozos = []  # (ruta, x en la imagen)
if IW <= TROZO:
    img_relleno.save(ruta_relleno); trozos.append((ruta_relleno, 0))
else:
    for k, x in enumerate(range(0, IW, TROZO), 1):
        r = f"{dir_relleno}/Relleno_{nombre}_{k}.png"
        img_relleno.crop((x, 0, min(IW, x + TROZO), IH)).save(r); trozos.append((r, x))

# Bordes: cada cadena se parte en tramos de suelo / pared / techo segun hacia donde mira el aire.
# Cueva: BordeSuelo tiene 3 filas transparentes arriba (el musgo macizo empieza en la fila 6), por eso 6 y no 3 (2026-12-16, "todos apenas elevados del suelo").
# Raíces: el suelo tiene la maraña maciza desde la fila ~10; las raicitas del techo cuelgan ~12 px.
AIRE = {"cueva": {"suelo": 6, "pared": 3, "techo": 7}, "raices": {"suelo": 9, "pared": 8, "techo": 12},
        "desierto": {"suelo": 7, "pared": 6, "techo": 14}}.get(KIT, {"suelo": 3, "pared": 2, "techo": 9})
W = 32
TEX = {"suelo": "tx_suelo", "pared": "tx_pared", "techo": "tx_techo"}
ORDEN = {"pared": 0, "techo": 1, "suelo": 2}
COS = math.cos(math.radians(55))
def tipo_de(p, q):
    ux, uy = unit(q[0] - p[0], q[1] - p[1]); ay = -ux  # normal hacia el aire = (uy, -ux)
    up = -ay
    return "suelo" if up >= COS else ("techo" if up <= -COS else "pared")
corridas = []
CORTO = 20  # tramos más cortos que esto toman el tipo del vecino más largo
for ch in cadenas:
    tipos = [tipo_de(ch[i], ch[i + 1]) for i in range(len(ch) - 1)]
    largos = [math.hypot(ch[i + 1][0] - ch[i][0], ch[i + 1][1] - ch[i][1]) for i in range(len(ch) - 1)]
    for _ in range(3):
        grupos, i = [], 0
        while i < len(tipos):
            k = i
            while k < len(tipos) and tipos[k] == tipos[i]: k += 1
            grupos.append((i, k)); i = k
        if len(grupos) < 2: break
        for gi, (i, k) in enumerate(grupos):
            if sum(largos[i:k]) >= CORTO: continue
            vecinos = [grupos[g] for g in (gi - 1, gi + 1) if 0 <= g < len(grupos)]
            mejor = max(vecinos, key=lambda g: sum(largos[g[0]:g[1]]))
            for j in range(i, k): tipos[j] = tipos[mejor[0]]
    run_t, run = None, []
    for i in range(len(ch) - 1):
        t = tipos[i]
        if t != run_t:
            if run: corridas.append((run_t, run))
            run_t, run = t, [ch[i]]
        run.append(ch[i + 1])
    if run: corridas.append((run_t, run))

def desplazar(pts, off):
    out = []
    for i, v in enumerate(pts):
        nx = ny = 0.0
        if i > 0:
            ux, uy = unit(v[0] - pts[i - 1][0], v[1] - pts[i - 1][1]); nx += -uy; ny += ux
        if i < len(pts) - 1:
            ux, uy = unit(pts[i + 1][0] - v[0], pts[i + 1][1] - v[1]); nx += -uy; ny += ux
        nx, ny = unit(nx, ny)
        out.append((v[0] + nx * off, v[1] + ny * off))
    return out

def linea(kind, pts, idx):
    off = W / 2 - AIRE[kind]
    if FLIP: off = -off
    q = desplazar(pts, off)
    if kind == "suelo" and len(q) >= 2:  # el labio de grava asoma un poco en las puntas
        (x0, y0), (x1, y1) = q[0], q[1]; ux, uy = unit(x1 - x0, y1 - y0); q[0] = (x0 - ux * 2, y0 - uy * 2)
        (x0, y0), (x1, y1) = q[-1], q[-2]; ux, uy = unit(x1 - x0, y1 - y0); q[-1] = (x0 - ux * 2, y0 - uy * 2)
    pts_txt = ", ".join(f"{x:.1f}, {y:.1f}" for x, y in q)
    return (f'[node name="{kind.capitalize()}{idx}" type="Line2D" parent="Roca/Bordes"]\n'
            f'texture_repeat = 2\n'
            f'points = PackedVector2Array({pts_txt})\n'
            f'width = {W}.0\n'
            f'texture = ExtResource("{TEX[kind]}")\n'
            f'texture_mode = 1\njoint_mode = 2\n'
            + '\n')

L = []
L.append('[gd_scene format=3]\n\n')
for rid, path in (("tx_suelo", f"res://assets/sprites/tiles/{DIR_BORDES}/BordeSuelo.png"),
                  ("tx_pared", f"res://assets/sprites/tiles/{DIR_BORDES}/BordePared.png"),
                  ("tx_techo", f"res://assets/sprites/tiles/{DIR_BORDES}/BordeTecho.png"),
                  ("tx_tablon", f"res://assets/sprites/tiles/{DIR_BORDES}/{'LosaPlataforma' if KIT == 'desierto' else 'RaizPlataforma'}.png" if KIT != "mina" else "res://assets/sprites/tiles/MinaBordes/Tablon.png"),  # en cueva, raíz con musgo (2026-12-16)
                  *[("tx_relleno" if len(trozos) == 1 else f"tx_relleno{k}", "res://" + r) for k, (r, _) in enumerate(trozos, 1)]):
    L.append(f'[ext_resource type="Texture2D" path="{path}" id="{rid}"]\n')
L.append('\n[node name="Arte" type="Node2D"]\n\n')
L.append('[node name="Roca" type="Node2D" parent="."]\nz_index = -2\n\n')
for k, (_, x) in enumerate(trozos, 1):
    uno = len(trozos) == 1
    L.append(f'[node name="Relleno{"" if uno else k}" type="Sprite2D" parent="Roca"]\nposition = Vector2({X0 - M + x}, {Y0 - M})\n'
             f'texture = ExtResource("{"tx_relleno" if uno else f"tx_relleno{k}"}")\ncentered = false\n\n')
L.append('[node name="Bordes" type="Node2D" parent="Roca"]\n\n')
for idx, (kind, pts) in enumerate(sorted(corridas, key=lambda c: ORDEN[c[0]]), 1):
    L.append(linea(kind, pts, idx))
L.append('[node name="Tablones" type="Node2D" parent="."]\nz_index = -1\n\n')
# Tablon.png tiene 4 filas transparentes arriba (solo las sogas): la madera empieza en la fila 4,
# asi que la textura sube 4 px para que el borde de la madera quede justo en la colision.
for n, (a, b, c, d) in enumerate(tablones, 1):
    L.append(f'[node name="Tablon{n}" type="NinePatchRect" parent="Tablones"]\n'
             f'texture_repeat = 2\n'
             f'offset_left = {a - 4:g}\noffset_top = {b - 4:g}\noffset_right = {c + 4:g}\noffset_bottom = {b + 26:g}\n'
             f'mouse_filter = 2\ntexture = ExtResource("tx_tablon")\n'
             f'patch_margin_left = 24\npatch_margin_right = 24\naxis_stretch_horizontal = 1\n\n')
# ---------- Escenario: marcos de mina (puntal + viga) oscuros detras del juego ----------
def techo_sobre(x, y):
    i = int((x - X0) // C); j = int((y - Y0) // C) - 1
    while j >= 0 and not S(i, j): j -= 1
    return Y0 + (j + 1) * C

marcos, faroles = [], []
pisos = sorted([s for s in segs if s[0] == "suelo" and s[1][1] == s[2][1]], key=lambda s: s[1][0])
ANCHO = 176
for _, p, q in pisos:
    xa, xb, y = p[0], q[0], p[1]
    if xb - xa < ANCHO + 128: continue
    n = max(1, int((xb - xa - 64) // 448))
    paso = (xb - xa) / n
    for k in range(n):
        cx = xa + paso * (k + 0.5)
        x0, x1 = cx - ANCHO / 2, cx + ANCHO / 2
        top = max(techo_sobre(x0 + 8, y), techo_sobre(x1 - 8, y))
        h = y - top
        if h < 128 or h > 360 or KIT != "mina": continue
        # todo el marco tiene que estar en aire: si cruza roca queda un muñon de viga asomando
        if any(roca(xx, yy) for xx in range(int(x0) - 8, int(x1) + 9, 16) for yy in range(int(top) + 6, int(y) - 4, 16)): continue
        # ...ni detras de un tablon: la viga oscura se pega al tablon y queda una pieza rara
        if any(a < x1 + 8 and c > x0 - 8 and b < y - 8 and d > top - 12 for a, b, c, d in plataformas): continue
        marcos.append((x0, x1, top, y))

L.append('[node name="Escenario" type="Node2D" parent="."]\nz_index = -15\nmodulate = Color(0.46, 0.49, 0.62, 1)\n\n')
# puntales: el original mide 256 y los 3 altos de PixelLab (2026-12-16) 384; el recorte guarda la
# parte de abajo para que siempre apoye en el piso (con 256 en una galería de 320 quedaba flotando)
PUNTALES = [("tx_puntal", 256), ("tx_puntal_a1", 384), ("tx_puntal_a2", 384), ("tx_puntal_a3", 384)]
for n, (x0, x1, top, y) in enumerate(marcos, 1):
    h = int(y - top)
    aptos = [p for p in PUNTALES if p[1] >= h]
    tex, alto = aptos[(n + len(nombre)) % len(aptos)]
    for lado, xx, flip in (("I", x0, False), ("D", x1 - 64, True)):
        L.append(f'[node name="Marco{n}Puntal{lado}" type="Sprite2D" parent="Escenario"]\n'
                 f'position = Vector2({xx:g}, {top:g})\ntexture = ExtResource("{tex}")\ncentered = false\n'
                 f'flip_h = {"true" if flip else "false"}\nregion_enabled = true\nregion_rect = Rect2(0, {alto - h}, 64, {h})\n\n')
    L.append(f'[node name="Marco{n}Viga" type="Sprite2D" parent="Escenario"]\n'
             f'position = Vector2({x0 - 8:g}, {top - 4:g})\ntexture = ExtResource("tx_viga")\ncentered = false\n'
             f'region_enabled = true\nregion_rect = Rect2(0, 10, {int(x1 - x0 + 16)}, 50)\n\n')
    # faroles de a pares, en los dos puntales, a la misma altura
    fy = y - 104
    faroles += [(x0 + 30, fy, False), (x1 - 30, fy, True)]

L.append('[node name="Luces" type="Node2D" parent="."]\nz_index = -1\n\n')
for n, (fx, fy, flip) in enumerate(faroles, 1):
    L.append(f'[node name="Farol{n}" type="Sprite2D" parent="Luces"]\n'
             f'position = Vector2({fx:g}, {fy:g})\ntexture = ExtResource("tx_farol")\nflip_h = {"true" if flip else "false"}\n\n'
             f'[node name="Luz" type="PointLight2D" parent="Luces/Farol{n}"]\n'
             f'position = Vector2({-6 if flip else 6}, 6)\ncolor = Color(1, 0.68, 0.36, 1)\nenergy = 0.78\n'
             f'texture = ExtResource("tx_luz")\ntexture_scale = 4.0\n\n')

# ---------- Primer plano: siluetas casi negras en pocas esquinas ----------
def piso_bajo(x, y):
    i = int((x - X0) // C); j = int((y - Y0) // C)
    while j < NY and not S(i, j): j += 1
    return Y0 + j * C
ESC = 0.6
SW, SH = int(225 * ESC), int(209 * ESC)
cands = []
for _, p, q in [s for s in segs if s[0] == "techo"]:
    xa, xb, y = min(p[0], q[0]), max(p[0], q[0]), p[1]
    if xb - xa < SW: continue
    for x0, flip, xp in ((xa, True, xa - 6), (xb - SW, False, xb + 6)):  # masa pegada a la pared del extremo
        # tiene que haber pared de verdad bajando desde el techo, si no el corte recto queda en el aire
        if not all(roca(xp, y + dy) for dy in (4, SH // 2, SH - 8)): continue
        libre = min(piso_bajo(x0 + dx, y) for dx in range(8, SW, 32)) - (y + SH - 16)
        if libre >= 80: cands.append((libre, x0 - 8 if flip else x0 + 8, y, flip))
elegidos = []
import os
if os.environ.get("DBG"):
    for s_ in segs:
        if s_[0]=="techo": print("T", s_[1], s_[2], [piso_bajo(min(s_[1][0],s_[2][0])+dx, s_[1][1]) - s_[1][1] for dx in (8,100,200)])
    print(cands)
for libre, x0, y, flip in sorted(cands, reverse=True):
    if all(abs(x0 - e[0]) > 1000 for e in elegidos): elegidos.append((x0, y, flip))
    if len(elegidos) == 3: break
if os.environ.get("SILUETAS") != "1":
    elegidos = []  # 2026-12-09: el autor no quiere las siluetas colgando del techo
L.append('[node name="PrimerPlano" type="Node2D" parent="."]\nz_index = 20\n\n')
for n, (x0, y, flip) in enumerate(elegidos, 1):
    L.append(f'[node name="SiluetaTecho{n}" type="Sprite2D" parent="PrimerPlano"]\n'
             f'position = Vector2({x0:g}, {y - 16:g})\nscale = Vector2({ESC}, {ESC})\ntexture = ExtResource("tx_silueta")\ncentered = false\n'
             f'flip_h = {"true" if flip else "false"}\n\n')

EXT_VIDA = ""
if KIT in ("cueva", "raices") and os.environ.get("VIDA", "1") != "0":  # deco de cueva verde / raíces
    exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), f"deco_{KIT}.py"), encoding="utf-8").read())
elif os.environ.get("VIDA", "1") != "0" and KIT == "mina":  # utileria + vida (tools/arte/vida_mina.py)
    exec(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "vida_mina.py"), encoding="utf-8").read())

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from faroles_mina import variar_faroles  # variantes de farol por par (2026-12-14)
open(out, "w", encoding="utf-8", newline="\n").write(variar_faroles("".join(L).replace(
    '\n[node name="Arte"',
    '[ext_resource type="Texture2D" path="res://assets/sprites/deco/MinaKit/PuntalMadera.png" id="tx_puntal"]\n'
    '[ext_resource type="Texture2D" path="res://assets/sprites/deco/MinaKit/PuntalMaderaAlto1.png" id="tx_puntal_a1"]\n'
    '[ext_resource type="Texture2D" path="res://assets/sprites/deco/MinaKit/PuntalMaderaAlto2.png" id="tx_puntal_a2"]\n'
    '[ext_resource type="Texture2D" path="res://assets/sprites/deco/MinaKit/PuntalMaderaAlto3.png" id="tx_puntal_a3"]\n'
    '[ext_resource type="Texture2D" path="res://assets/sprites/deco/MinaKit/VigaMadera.png" id="tx_viga"]\n'
    '[ext_resource type="Texture2D" path="res://assets/sprites/deco/MinaKit/FarolPared.png" id="tx_farol"]\n'
    '[ext_resource type="Texture2D" path="res://assets/sprites/deco/MinaKit/SiluetaTecho.png" id="tx_silueta"]\n'
    '[ext_resource type="Texture2D" path="res://resources/lighting/PointLightGradient.tres" id="tx_luz"]\n'
    + EXT_VIDA +
    '\n[node name="Arte"', 1), nombre))
print("marcos", len(marcos), "faroles", len(faroles), "siluetas", len(elegidos))
print("rects", len(rects), "rampas", len(polys), "tablones", len(tablones), "lazos", len(lazos), "cadenas", len(cadenas), "corridas", len(corridas))

# Muros secretos (2026-12-17): la tapa se viste con este mismo arte, de la sala "cerrada".
if "MuroSecreto" in txt and not os.environ.get("TAPAR_INTERNO"):
    subprocess.run([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), "tapar_secretos.py"), src, out], check=True)
