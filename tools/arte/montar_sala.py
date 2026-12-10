# Une las tomas de render_sala.gd en una imagen de la sala entera, cada toma en su lugar.
# Uso: python montar_sala.py <dir_tomas> <salida.png> [ancho_final]
import sys, glob, os, re
from PIL import Image
d, out = sys.argv[1], sys.argv[2]
ancho = int(sys.argv[3]) if len(sys.argv) > 3 else 1920
tomas = []
for f in sorted(glob.glob(os.path.join(d, "toma_*.png"))):
    m = re.search(r"toma_\d+_(-?\d+)_(-?\d+)\.png$", f)
    tomas.append((int(m.group(1)), int(m.group(2)), Image.open(f).convert("RGB")))
ESC = 1.5  # zoom de la camara: 1 px de mundo = 1.5 px de pantalla
iw, ih = tomas[0][2].size
hw, hh = iw / ESC / 2, ih / ESC / 2
x0 = min(t[0] for t in tomas) - hw; y0 = min(t[1] for t in tomas) - hh
x1 = max(t[0] for t in tomas) + hw; y1 = max(t[1] for t in tomas) + hh
lienzo = Image.new("RGB", (int((x1 - x0) * ESC), int((y1 - y0) * ESC)))
for x, y, im in tomas:
    lienzo.paste(im, (int((x - hw - x0) * ESC), int((y - hh - y0) * ESC)))
k = ancho / lienzo.width
if k < 1: lienzo = lienzo.resize((ancho, int(lienzo.height * k)), Image.LANCZOS)
lienzo.save(out)
print(out, lienzo.size)
