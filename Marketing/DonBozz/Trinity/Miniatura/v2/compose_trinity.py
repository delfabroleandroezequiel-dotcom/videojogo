"""Miniatura del Trinity v2: misma fórmula que Patricio/Chavo v2 (fondo de la escena
desenfocado, antes en gris -> flecha ROJA -> después a color, recortes con borde blanco).
Izquierda: Arthur padre ejemplar (gris). Derecha: Trinity iluminado (color).
Uso: py -3.12 compose_trinity.py  (desde esta carpeta)"""
import os
HERE = os.path.dirname(os.path.abspath(__file__))
lib = os.path.join(HERE, "..", "..", "..", "Chavo", "Miniatura", "v2", "herramientas", "compose_chavo.py")
src = open(lib, encoding="utf-8").read().split("R = V2 +")[0]
ns = {"__name__": "compose_lib", "sys": __import__("sys")}
ns["sys"].argv = ["x", HERE]
exec(src, ns)
H = 720
R = os.path.join(HERE, "recortes")
CU = os.path.join(HERE, "..", "cuadros")
# sacar el hombro: borrar a la izquierda de la línea mejilla→cuello (500,400)→(560,800)
from PIL import Image, ImageDraw
_t = Image.open(os.path.join(R, "arthur_trinity.png")).convert("RGBA")
_a = _t.getchannel("A"); ImageDraw.Draw(_a).polygon([(0, 400), (500, 400), (560, 800), (0, 800)], fill=0)
_t.putalpha(_a); _t.save(os.path.join(R, "arthur_trinity_sin_hombro.png"))
padre = ns["gray"](ns["outlined"](os.path.join(R, "arthur_padre.png"), scale=1.0, outline=12, dark=4))
trinity = ns["pop"](ns["outlined"](os.path.join(R, "arthur_trinity_sin_hombro.png"), crop=(470, 0, 1440, 800), scale=1.0, outline=12, dark=4), sat=1.15, con=1.1)
RED = (225, 30, 30)
# el corte vertical del hombro de Trinity queda tapado por Arthur padre (se dibuja después)
for name, bg, focus in (("A", "cena_40.png", (0.2, 0.2)),):
    c = ns["bg_scene"](os.path.join(CU, bg), focus=focus, zoom=1.3).convert("RGBA")  # zoom/foco dejan afuera la marca de agua
    # la foto original corta el pelo arriba y el pecho abajo: ambos bordes quedan fuera del cuadro
    ns["place"](c, trinity, height=770, x=380, bottom=H + 25)
    ns["place"](c, padre, height=540, x=-105, bottom=H + 16)
    ns["arrow"](c, (270, 175), (390, 20), (505, 150), color=RED)
    c.convert("RGB").save(os.path.join(HERE, f"Miniatura_Trinity_v2_{name}.png"))
    c.convert("RGB").save(os.path.join(HERE, f"Miniatura_Trinity_v2_{name}.jpg"), quality=92)
    c.convert("RGB").resize((320, 180)).save(os.path.join(HERE, f"preview_{name}.png"))
print("ok")
