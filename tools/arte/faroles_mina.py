# Variantes de farol para las salas de la Mina nueva (2026-12-14).
# El autor pidio que los faroles de los marcos no sean todos iguales. Cada PAR de faroles (los dos
# puntales de un marco) recibe una variante, elegida al azar pero fija por nombre de sala, sin
# repetir la del par anterior. Cada variante tiene su sprite y su luz:
#   pared    -> FarolPared (el original), luz naranja calida
#   cadena   -> FarolCadena, luz un poco mas palida y chica, parpadea suave
#   antorcha -> AntorchaPared, luz naranja intensa, parpadea fuerte
#   vela     -> VelaViga, luz amarilla palida y chica, parpadea
#   roto     -> FarolRoto, sin luz (y sin polillas)
# Se usa desde vestir_sala.py (variar_faroles sobre el texto del _Arte.tscn) y suelto:
#   python faroles_mina.py <Sala_Arte.tscn> [...]   reescribe los faroles de esas salas en el lugar
import random, re, sys, zlib, os

KIT = "res://assets/sprites/deco/MinaKit/"
#          textura          alto  luz (dx, dy)   color                      energia  escala  parpadeo
VARIANTES = {
    "pared":    ("FarolPared",    38, (6, 6),    "Color(1, 0.68, 0.36, 1)", 0.78, 4.0, None),
    "cadena":   ("FarolCadena",   42, (5, 9),    "Color(1, 0.74, 0.45, 1)", 0.65, 3.6, 0.15),
    "antorcha": ("AntorchaPared", 42, (4, -12),  "Color(1, 0.55, 0.24, 1)", 0.85, 4.2, 0.35),
    "vela":     ("VelaViga",      36, (-1, -15), "Color(1, 0.84, 0.58, 1)", 0.5,  2.8, 0.25),
    "roto":     ("FarolRoto",     47, None,      None,                      0,    0,   None),
}
PESOS = [("pared", 35), ("cadena", 25), ("antorcha", 20), ("vela", 12), ("roto", 8)]
ALTO_ORIGINAL = 38  # FarolPared: la posicion guardada es su centro; las demas se alinean por arriba


def elegir(nombre, pares):
    rng = random.Random(zlib.crc32((nombre + "|faroles").encode()))
    out, prev = [], None
    for i in range(pares):
        while True:
            v = rng.choices([p for p, _ in PESOS], [w for _, w in PESOS])[0]
            # sin repetir el par anterior; a lo sumo un par roto por sala y nunca el primero
            if v != prev and not (v == "roto" and (i == 0 or "roto" in out)): break
        out.append(v); prev = v
    return out


# mismo bloque pero admitiendo la linea metadata/centro_y de una corrida anterior
BLOQUE_META = re.compile(
    r'\[node name="Farol(\d+)" type="Sprite2D" parent="Luces"\]\n'
    r'position = Vector2\(([-\d.e]+), ([-\d.e]+)\)\ntexture = ExtResource\("[^"]+"\)\nflip_h = (true|false)\n'
    r'(?:metadata/centro_y = [-\d.e]+\n)?\n'
    r'(?:\[node name="Luz" type="PointLight2D" parent="Luces/Farol\1"\]\n(?:[^\[\n].*\n)*\n)?')
BLOQUE = BLOQUE_META
POLILLAS = re.compile(r'\[node name="Polillas" type="CPUParticles2D" parent="Luces/Farol(\d+)"\]\n(?:[^\[\n].*\n)*\n')


def variar_faroles(txt, nombre):
    """Reescribe cada FarolN de Luces con su variante. Idempotente: parte de la posicion del
    centro original (la del FarolPared), guardada en un meta para poder volver a correrlo."""
    nl = "\r\n" if "\r\n" in txt else "\n"
    txt = txt.replace("\r\n", "\n")
    bloques = list(BLOQUE.finditer(txt))
    if not bloques: return txt.replace("\n", nl)
    nums = sorted(int(m.group(1)) for m in bloques)
    elegidas = elegir(nombre, (len(nums) + 1) // 2)
    # en un par "roto" se rompe uno solo: el otro queda prendido como farol de pared, para que
    # el marco nunca deje a oscuras la zona (paso en N01: la de la rata quedo negra)
    var = {n: ("pared" if elegidas[i // 2] == "roto" and i % 2 == 1 else elegidas[i // 2]) for i, n in enumerate(nums)}
    rotos = {n for n, v in var.items() if v == "roto"}

    def rehacer(m):
        n = int(m.group(1)); x, y = float(m.group(2)), float(m.group(3)); flip = m.group(4) == "true"
        meta = re.search(r'metadata/centro_y = ([-\d.e]+)', m.group(0))
        tex, alto, luz, color, energia, escala, parpadeo = VARIANTES[var[n]]
        cy = float(meta.group(1)) if meta else y
        y_nuevo = cy - ALTO_ORIGINAL / 2 + alto / 2
        s = (f'[node name="Farol{n}" type="Sprite2D" parent="Luces"]\n'
             f'position = Vector2({x:g}, {y_nuevo:g})\ntexture = ExtResource("tx_{tex}")\n'
             f'flip_h = {"true" if flip else "false"}\nmetadata/centro_y = {cy:g}\n\n')
        if luz:
            dx, dy = luz
            s += (f'[node name="Luz" type="PointLight2D" parent="Luces/Farol{n}"]\n'
                  f'position = Vector2({-dx if flip else dx:g}, {dy:g})\ncolor = {color}\nenergy = {energia:g}\n'
                  f'texture = ExtResource("tx_luz")\ntexture_scale = {escala:g}\n')
            if parpadeo is not None:
                s += (f'script = ExtResource("sc_titila")\nBaseEnergy = {energia:g}\nEnergyFlickerAmount = {parpadeo:g}\n'
                      f'BaseTextureScale = {escala:g}\nStartOffset = {(n * 0.37) % 1:.2f}\n')
            s += "\n"
        return s

    txt = BLOQUE.sub(rehacer, txt)
    txt = POLILLAS.sub(lambda m: "" if int(m.group(1)) in rotos else m.group(0), txt)

    # ext_resources que hagan falta
    usados = {VARIANTES[v][0] for v in var.values()}
    for t in sorted(usados):
        rid = f'id="tx_{t}"'
        if rid not in txt:
            txt = _agregar_ext(txt, f'[ext_resource type="Texture2D" path="{KIT}{t}.png" {rid}]\n')
    if any(VARIANTES[v][6] is not None for v in var.values()) and 'id="sc_titila"' not in txt:
        txt = _agregar_ext(txt, '[ext_resource type="Script" path="res://scripts/world/FlickerLight.cs" id="sc_titila"]\n')
    return txt.replace("\n", nl)




def _agregar_ext(txt, linea):
    i = txt.find("\n[sub_resource")
    j = txt.find("\n[node ")
    k = min(p for p in (i, j) if p >= 0)
    # va despues del ultimo ext_resource
    last = txt.rfind("[ext_resource", 0, k)
    fin = txt.find("\n", last) + 1 if last >= 0 else txt.find("\n") + 1
    return txt[:fin] + linea + txt[fin:]


if __name__ == "__main__":
    for p in sys.argv[1:]:
        nombre = os.path.basename(p).replace("_Arte.tscn", "").replace(".tscn", "")
        t = open(p, encoding="utf-8", newline="").read()
        n = variar_faroles(t, nombre)
        open(p, "w", encoding="utf-8", newline="").write(n)
        print(nombre, elegir(nombre, len(BLOQUE.findall(t.replace("\r\n", "\n"))) // 2 + 1)[:8])
