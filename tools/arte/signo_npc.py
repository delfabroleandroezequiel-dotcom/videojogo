"""Dibuja los signos de pregunta que flotan sobre los NPC (misión / comentario).
Uso: python tools/arte/signo_npc.py   -> assets/sprites/ui/SignoMision.png y SignoCharla.png"""
from PIL import Image

FORMA = [
    "....#####....",
    "..#########..",
    ".#####.#####.",
    ".####...####.",
    ".###.....###.",
    ".##......###.",
    ".#......####.",
    ".......####..",
    "......####...",
    ".....####....",
    ".....###.....",
    ".....###.....",
    "......#......",
    ".............",
    "......#......",
    ".....###.....",
    "....#####....",
    ".....###.....",
    "......#......",
]
PALETAS = {
    # brillo, claro, medio, oscuro, borde
    "SignoMision": ["#fff6c8", "#ffd65a", "#f0a024", "#b45a12", "#2a1208"],
    "SignoCharla": ["#eef6fa", "#b9d0dc", "#86a3b4", "#546f82", "#141c26"],
}


def rgba(h):
    return tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)


alto, ancho = len(FORMA), len(FORMA[0])
lleno = lambda x, y: 0 <= y < alto and 0 <= x < ancho and FORMA[y][x] == "#"
for nombre, pal in PALETAS.items():
    brillo, claro, medio, oscuro, borde = map(rgba, pal)
    im = Image.new("RGBA", (ancho + 2, alto + 2))
    for y in range(-1, alto + 1):
        for x in range(-1, ancho + 1):
            if lleno(x, y):
                arriba, izq = not lleno(x, y - 1), not lleno(x - 1, y)
                abajo, der = not lleno(x, y + 1), not lleno(x + 1, y)
                c = claro if y < alto * 0.42 else medio
                if arriba and izq or (arriba and y < 3):
                    c = brillo
                elif izq:
                    c = claro
                if abajo or der:
                    c = oscuro if (abajo and der) or y > 4 else medio
                im.putpixel((x + 1, y + 1), c)
            elif any(lleno(x + a, y + b) for a in (-1, 0, 1) for b in (-1, 0, 1)):
                im.putpixel((x + 1, y + 1), borde)
    im.save(f"assets/sprites/ui/{nombre}.png")
