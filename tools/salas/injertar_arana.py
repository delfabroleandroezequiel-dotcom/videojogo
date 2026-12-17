"""Arma las salas finales de la araña: la geometría nueva (exportar.py con SALAS_MOD=salas_arana) más
los nodos de juego de las salas viejas (pelea, cinemática, derrumbe, Alathea, NPC), trasladados.
uso: python injertar_arana.py <dir_greybox> <dir_salas_viejas> <dir_salida>
Las salas viejas se leen de <dir_salas_viejas> (una copia de las originales), nunca de la salida."""
import re, sys, os

gb_dir, viejas_dir, out_dir = sys.argv[1:4]


def secciones(txt):
    """[(cabecera, cuerpo)] de un .tscn; la primera es [gd_scene ...]."""
    partes = re.split(r'(?m)^(?=\[)', txt)
    res = []
    for p in partes:
        if not p.strip(): continue
        cab, _, cuerpo = p.partition("\n")
        res.append((cab, cuerpo.rstrip("\n")))
    return res


def attr(cab, k):
    m = re.search(r'(?<![\w])' + k + r'="([^"]*)"', cab)
    return m.group(1) if m else None


def f(v): return f"{v:g}"


def injertar(nombre, raiz_vieja, nodos, extra_salidas, zona=None, nuevos_ext=(), nuevos_nodos=""):
    """nodos: {nombre_top: dict(mover=(dx,dy) | poner=(x,y), props={k: v}, quitar=[k])}"""
    nuevo = secciones(open(os.path.join(gb_dir, nombre + ".tscn"), encoding="utf-8").read())
    viejo = secciones(open(os.path.join(viejas_dir, nombre + ".tscn"), encoding="utf-8").read())
    uid = attr(viejo[0][0], "uid")
    ext = {attr(c, "id"): (c, b) for c, b in viejo if c.startswith("[ext_resource")}
    sub = {attr(c, "id"): (c, b) for c, b in viejo if c.startswith("[sub_resource")}
    vnodos = [(c, b) for c, b in viejo if c.startswith("[node")]

    # nodos a copiar: cada top elegido y sus hijos
    elegidos = []
    for c, b in vnodos:
        n, p = attr(c, "name"), attr(c, "parent")
        if p is None: continue
        top = n if p == "." else p.split("/")[0]
        if top in nodos: elegidos.append([c, b, top, p == "."])
    faltan = set(nodos) - {e[2] for e in elegidos}
    assert not faltan, f"no estan en la sala vieja: {faltan}"

    # dependencias (ext y sub), con las sub que a su vez usan otras
    usa_ext, usa_sub = set(), []
    def deps(texto):
        for i in re.findall(r'ExtResource\("([^"]+)"\)', texto): usa_ext.add(i)
        for i in re.findall(r'SubResource\("([^"]+)"\)', texto):
            if i not in usa_sub:
                usa_sub.append(i); deps(sub[i][0] + "\n" + sub[i][1])
    for c, b, _, _ in elegidos: deps(c + "\n" + b)
    ren = lambda t: re.sub(r'(ExtResource|SubResource)\("([^"]+)"\)', r'\1("v_\2")', t)

    # posiciones y propiedades
    for e in elegidos:
        c, b, top, es_top = e
        cfg = nodos[top]
        lineas = b.split("\n") if b else []
        if es_top:
            if "mover" in cfg or "poner" in cfg:
                m = next((i for i, l in enumerate(lineas) if l.startswith("position = ")), None)
                if "poner" in cfg: x, y = cfg["poner"]
                else:
                    x0, y0 = map(float, re.findall(r'[-\d.]+', lineas[m])[1:3]) if m is not None else (0.0, 0.0)
                    x, y = x0 + cfg["mover"][0], y0 + cfg["mover"][1]
                pl = f"position = Vector2({f(x)}, {f(y)})"
                if m is None: lineas.insert(0, pl)
                else: lineas[m] = pl
            for k in cfg.get("quitar", []):
                lineas = [l for l in lineas if not l.startswith(k + " = ")]
        for ruta_hijo, props in cfg.get("props", {}).items():
            if (es_top and ruta_hijo == ".") or (not es_top and attr(c, "name") == ruta_hijo):
                for k, v in props.items():
                    i = next((i for i, l in enumerate(lineas) if l.startswith(k + " = ")), None)
                    if i is None: lineas.append(f"{k} = {v}")
                    else: lineas[i] = f"{k} = {v}"
        e[1] = "\n".join(lineas)

    # armar: cabecera vieja (uid), ext nuevos + viejos, sub nuevos + viejos, nodos nuevos + injertados
    L = [f'[gd_scene format=3 uid="{uid}"]', ""]
    L += [c for c, b in nuevo if c.startswith("[ext_resource")]
    for i in sorted(usa_ext):
        c, _ = ext[i]
        c = re.sub(r' uid="[^"]*"', "", c)  # el path manda; un uid viejo roto no rompe la carga
        L.append(re.sub(rf"\bid=\"{i}\"", f"id=\"v_{i}\"", c))
    L += list(nuevos_ext)
    L.append("")
    for c, b in nuevo:
        if c.startswith("[sub_resource"): L += [c, b, ""]
    for i in reversed(usa_sub):  # las que dependen de otras van despues de ellas
        c, b = sub[i]
        L += [re.sub(rf"\bid=\"{i}\"", f"id=\"v_{i}\"", c), ren(b), ""]
    for c, b in nuevo:
        if not c.startswith("[node"): continue
        n, p = attr(c, "name"), attr(c, "parent")
        lineas = b.split("\n") if b else []
        if p is None:  # raiz: mismo nombre que la vieja
            c = c.replace(f'name="{n}"', f'name="{raiz_vieja}"')
            if zona: lineas = [f'ZoneName = "{zona}"' if l.startswith("ZoneName") else l for l in lineas]
            else: lineas = [l for l in lineas if not l.startswith("ZoneName")]
        if p == "." and n in extra_salidas:
            lineas += extra_salidas[n]
        L += [c] + lineas + [""]
    for c, b, _, _ in elegidos:
        L += [ren(re.sub(r' unique_id=\d+', "", c))] + ([ren(b)] if b else []) + [""]
    if nuevos_nodos: L.append(nuevos_nodos)
    os.makedirs(out_dir, exist_ok=True)
    open(os.path.join(out_dir, nombre + ".tscn"), "w", encoding="utf-8", newline="\n").write("\n".join(L).rstrip("\n") + "\n")
    print(nombre, len(elegidos), "nodos injertados,", len(usa_ext), "ext,", len(usa_sub), "sub")


# ── Arena: la pelea queda igual, trasladada. Piso viejo y=402 → nuevo y=416; x +1440. ──
DX, DY = 1440, 14
injertar("SpiderBossArena", "SpiderBossArenaTestRoom", {
    "SpiderBossArena": dict(mover=(DX, DY), props={".": {"ArenaMinX": "900.0", "ArenaMaxX": f"{330 + DX}.0"}}),
    "CaveCollapseOverlay": dict(),
    "Pedrasboss": dict(mover=(DX, DY), props={"Forcejeo": {"FloorY": f"{402 + DY}.0"}}),
    "MarcoArena": dict(mover=(DX, DY)),
    "MarcoRocas": dict(mover=(DX, DY)),
    "EntradaArana": dict(mover=(DX, DY), props={".": {"EsperarZona": "true"}}),
    # la cinemática no arranca al cargar: la dispara ZonaEntradaArana, al bajar a la arena
    "CinematicaEntradaArana": dict(props={".": {"PlayOnStart": "false"}}),
    # Alathea en la cornisa (col 16, piso fila 16 → y 224); un poco más de alcance hasta la araña
    # dinámica: cornisa (2), tablón alto, tablón bajo y la punta oeste del piso; esquiva si la araña se acerca
    "AlatheaCornisa": dict(poner=(528, 184), props={".": {"Range": "1500.0",
        "Puestos": "PackedVector2Array(440, 184, 600, 184, 704, 248, 832, 312, 940, 376, 1090, 376)"}}),
}, {}, zona="GUARIDA DE LA ARAÑA",  # sin vuelta guardada: la zona de salida está a la altura del piso y te dejaba bajo el piso
   nuevos_ext=['[ext_resource type="Script" path="res://scripts/world/cinematica/ZonaCinematica.cs" id="zona_cine"]',
               '[ext_resource type="PackedScene" path="res://scenes/world/Rehusables/BossFogWall.tscn" id="niebla_jefe"]'],
   # franja pasando los tablones de la cornisa (x 896): ya bajaste a la arena y vas hacia la araña
   nuevos_nodos='[node name="ZonaEntradaArana" type="Area2D" parent="."]\nposition = Vector2(1000, 216)\n'
                'script = ExtResource("zona_cine")\nCinematica = NodePath("../CinematicaEntradaArana")\n'
                'AlternativaNodo = NodePath("../EntradaArana")\nAlternativaMetodo = "VersionCorta"\nAncho = 64.0\nAlto = 400.0\n'
                # niebla de jefe en el túnel oeste: sin ella se salía de la pelea hacia la antesala (pedido del autor)
                '\n[node name="NieblaJefe" parent="." instance=ExtResource("niebla_jefe")]\nposition = Vector2(48, 96)\n'
                'Width = 32.0\nHeight = 192\nAnchor = Vector2(0.5, 1)\nBossPath = NodePath("../SpiderBossArena")\n'
                # el sprite tiene 27 px transparentes bajo las patas: con el borde de piso de la mina flotaba 12 px
                '\n[node name="Visual" parent="SpiderBossArena"]\nposition = Vector2(0, 12)\n'),

# ── Sala de Capulino: piso de la caverna y=0. Capulino y Alathea junto a la salida este. ──
injertar("HabitacionRecompensaSpider", "HabitacionRecompensaSpider", {
    "NpcCapulino": dict(poner=(1296, -51)),
    "NpcAlathea": dict(poner=(1168, -51)),
    "PoisonBurstBarrage": dict(),
    "GroundFog": dict(poner=(768, -11)),
    "ForegroundFog": dict(poner=(768, -91)),
    # faroles de cueva (los 4 de la sala vieja): Capulino, el pie del pozo, la losa y la repisa oeste
    "CuevaLantern": dict(poner=(1210, -120), props={".": {"LightRange": "1.6"}}),
    "CuevaLantern2": dict(poner=(1250, -540)),
    "CuevaLantern3": dict(poner=(820, -400)),
    "CuevaLantern4": dict(poner=(330, -250)),
}, {})  # vuelve al punto fijo del túnel este de la arena
