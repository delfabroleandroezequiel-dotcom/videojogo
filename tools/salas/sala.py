"""Grid room model for the new mine. 1 cell = 32 px. Row 0 is the top.
Cells: '#' rock, '.' air, '=' one-way plank (its top edge is the cell top).
Ramps are kept apart (triangles) and their cells are marked 'a'..'d' for drawing/reach."""
T = 32


class Sala:
    def __init__(self, nombre, W, H, origen_fila):
        self.nombre, self.W, self.H = nombre, W, H
        self.g = [['#'] * W for _ in range(H)]
        self.R0 = origen_fila           # row whose top edge is world y = 0
        self.rampas = []                # (x0, fila_base, n, sube_derecha)
        self.cosas = []                 # dicts: tipo, cx, cy (standing air cell) + props
        self.salidas = []               # dicts: nombre, lado, cx, cy, destino, llegada
        self.escaleras = []             # (cx, fila_arriba, fila_abajo)  ladder column, inclusive air rows

    # ---- carving -------------------------------------------------------------------------
    def aire(self, x0, y0, x1, y1):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.g[y][x] = '.'

    def roca(self, x0, y0, x1, y1):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.g[y][x] = '#'

    def tablon(self, x0, x1, y):
        for x in range(x0, x1 + 1):
            self.g[y][x] = '='

    def piso(self, x0, x1, fila, techo):
        """Carve a corridor: air from `techo` down to fila-1, rock at fila (floor)."""
        self.aire(x0, techo, x1, fila - 1)
        self.roca(x0, fila, x1, fila)

    def rampa(self, x0, fila_baja, n, sube_derecha=True):
        """2:1 ramp, n rows tall, 2n cells wide. fila_baja = floor row at its low end.
        Rising right: low end at x0, high end (floor row fila_baja-n) at x0+2n.
        Falling right: high end at x0 (floor row fila_baja-n), low end at x0+2n."""
        self.rampas.append((x0, fila_baja, n, sube_derecha))
        for i in range(n):
            fila = fila_baja - 1 - i
            for k in range(2):
                x = x0 + 2 * i + k if sube_derecha else x0 + 2 * (n - 1 - i) + k
                self.g[fila][x] = ('a' if k == 0 else 'b') if sube_derecha else ('c' if k == 0 else 'd')
                for yy in range(fila + 1, fila_baja):
                    self.g[yy][x] = '#'
                # Encima de la diagonal, hasta el piso alto, va aire: si la rampa se tallaba en roca
                # maciza quedaba un bloque flotando sobre ella (LlaveVerde1, 2026-12-17).
                for yy in range(fila_baja - n, fila):
                    self.g[yy][x] = '.'

    # ---- content ---------------------------------------------------------------------------
    def cosa(self, tipo, cx, cy, **p):
        self.cosas.append(dict(tipo=tipo, cx=cx, cy=cy, **p))

    def salida(self, nombre, lado, cx, cy, destino=None, llegada=None, **p):
        self.salidas.append(dict(nombre=nombre, lado=lado, cx=cx, cy=cy, destino=destino, llegada=llegada, **p))

    def escalera(self, cx, fila_arriba, fila_abajo):
        self.escaleras.append((cx, fila_arriba, fila_abajo))

    # ---- world helpers ---------------------------------------------------------------------
    def wx(self, cx):  # centre of the cell
        return cx * T + T // 2

    def wy_piso(self, cy):  # bottom edge of standing cell cy = floor surface
        return (cy + 1 - self.R0) * T

    def solido(self, x, y):
        if x < 0 or y < 0 or x >= self.W or y >= self.H:
            return True
        return self.g[y][x] == '#'

    def ascii(self):
        return "\n".join("".join(r) for r in self.g)
