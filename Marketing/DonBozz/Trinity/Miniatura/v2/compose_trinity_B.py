"""Miniatura del Trinity v2 B (para "Probar y comparar"): Dexter en gris -> flecha ROJA ->
Trinity a color. Lee como el título: "el ÚNICO asesino que Dexter quería SER".
Dexter: recortes/dexter_manos.webp (Downloads/Morgan.webp, ya viene sin fondo).
Uso: py -3.12 compose_trinity_B.py  (desde esta carpeta)"""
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
dexter = ns["gray"](ns["outlined"](os.path.join(R, "dexter_manos.webp"), scale=1.0, outline=12, dark=4), contrast=1.25)
trinity = ns["pop"](ns["outlined"](os.path.join(R, "arthur_trinity_sin_hombro.png"), crop=(470, 0, 1440, 800), scale=1.0, outline=12, dark=4), sat=1.15, con=1.1)
RED = (225, 30, 30)
c = ns["bg_scene"](os.path.join(CU, "cena_40.png"), focus=(0.2, 0.2), zoom=1.3).convert("RGBA")
ns["place"](c, trinity, height=770, x=470, bottom=H + 25)
ns["place"](c, dexter, height=640, x=-20, bottom=H + 20)
ns["arrow"](c, (330, 120), (450, -10), (575, 120), color=RED)
c.convert("RGB").save(os.path.join(HERE, "Miniatura_Trinity_v2_B.png"))
c.convert("RGB").save(os.path.join(HERE, "Miniatura_Trinity_v2_B.jpg"), quality=92)
c.convert("RGB").resize((320, 180)).save(os.path.join(HERE, "preview_B.png"))
print("ok")
