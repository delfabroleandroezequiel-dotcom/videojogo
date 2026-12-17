# Arte de salas: traspaso para la próxima sesión (2026-12-09)

Este documento resume lo que se hizo para vestir **MinaN01_Bocamina** y deja indicado cómo seguir con el resto de la Mina Nueva.
El detalle de diseño está en `DisenoNiveles.md` §6j y la memoria del proyecto está en `project_arte_cuatro_capas`.

## Qué quedó hecho

MinaN01 está vestida y el autor la aprobó: "es un golazo", y la deco de interior también le gustó.

- **Bordes de roca redondeados:**
  - Las tiras de piso, pared y techo siguen un contorno continuo.
  - Cada esquina, convexa o cóncava, lleva un arco de radio 14.
  - Detrás va un relleno liso (#191c22), horneado en un PNG por sala.
- **Decoración de interior:**
  - Marcos de madera (puntal + viga) en el plano de escenario, oscurecidos.
  - Faroles de pared en pares, cada uno con su PointLight2D cálida.
  - Tablones one-way dibujados con NinePatch.
- **Una sola paleta en todo el borde.** La pared azulada "desentonaba", así que se reemplazó por una nueva de PixelLab que usa como estilo el piso y el techo aprobados.
- **Lo que el autor descartó:**
  - Las siluetas colgantes de primer plano. Están desactivadas; `SILUETAS=1` las vuelve a poner.
  - Las esquinas en ángulo recto.
  - Mezclar paletas.

## Reparto acordado

| Quién | Qué |
|---|---|
| Claude | Bordes de piso, pared y techo, más la decoración de interior (marcos, faroles, tablones) |
| Autor, **al final del proyecto** | Fondos lejanos y decoración frontal con ChatGPT. La suscripción queda pausada hasta entonces. |
| Ambos | Luces con el patrón de la cueva (`project_lighting_pattern`) |

## Herramientas (`tools/arte/`)

| Archivo | Para qué |
|---|---|
| `capas_cueva.py <sala.tscn> <y_piso> [y_techo]` | Variante cueva verde de `capas_mina.py`. Agrega `CapaSiluetasCueva` (hongos gigantes, estalagmitas y arcos en ruinas; usa `CapaSiluetasVerdeSinTecho.png`, sin la franja de techo que dejaba un corte recto; escala 1.4, oscurecidas, parallax 0.75) y `RocasFrenteCueva` (techo con estalactitas y suelo con helechos, z 10, parallax -0.15). Piezas de PixelLab en `assets/backgrounds/CuevaCapas/`, repetidas en espejo. |
| `KIT=cueva vestir_sala.py` + `deco_cueva.py` | Cueva verde con la técnica de la mina (2026-12-16). Bordes de musgo en `assets/sprites/tiles/CuevaBordes/` (PixelLab 128x32, pieza + pieza espejada, relleno #071714), sin marcos ni faroles; las plataformas de un sentido usan `CuevaBordes/RaizPlataforma.png` (raíz con musgo) en vez del tablón de mina. `deco_cueva.py` reparte helechos, hongos que brillan y cristales (con luz verde) en pisos planos y raíces con musgo en techos; piezas en `assets/sprites/deco/CuevaKit/`, originales en `Referencias/PixelLab/CuevaBordes` y `CuevaKit`. Primera sala: `Cueva1/InteriorCueva1Esmeralda.tscn`, diseñada de cero con `tools/salas/salas_esmeralda.py` (no es copia de InteriorCueva1). Pipeline completo: exportar → vestir (KIT=cueva) → enchufar_arte → `capas_cueva.py <sala> 880 -40`. |
| `vestir_sala.py <sala.tscn> <arte.tscn>` | Genera `<Sala>_Arte.tscn` y `MinaBordes/Rellenos/Relleno_<Sala>.png` a partir de `Colisiones` (rects + rampas) y `PlataformasOneWay`. Variables de entorno: `ACHIQUE` (5 por defecto; achica el relleno para que no asome entre las piedras), `SILUETAS=1` y `CAUTIVOS=0` (sin cautivos, para salas fuera de la mina). |
| `unir_contornos.gd` | Lo llama el .py. Une los polígonos con `Geometry2D.merge_polygons`. No usar shapely: pip está bloqueado. |
| `render_sala.gd` | Abre la sala en una ventana propia de Godot y guarda tomas en PNG. Uso: `godot --path . --script res://tools/arte/render_sala.gd -- res://<sala>.tscn <dir> auto\|"x,y;x,y" [res://arte.tscn]`. El cuarto argumento opcional monta el arte encima sin tocar la sala. `SIN_OSCURIDAD=1` apaga los `CanvasModulate` y `QUITAR="NodoA,NodoB"` saca nodos (cinemáticas, veneno) para revisar el arte. |
| `montar_tomas.py <dir> <out.png> [cols] [w]` | Arma una hoja de contactos con las tomas. |

Rutas:
- Python: `C:/Users/delfa/AppData/Local/Programs/Python/Python312/python.exe` (no existe `python` a secas).
- Godot: `C:/Users/delfa/Desktop/GODOT/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe`.
- Después de crear PNG nuevos hay que importarlos: `--headless --path . --import`.

Assets:
- `assets/sprites/tiles/MinaBordes/`: BordeSuelo, BordePared, BordeTecho, Tablon y Rellenos/.
- `assets/sprites/deco/MinaKit/`: FarolPared, PuntalMadera, VigaMadera y otros.
- Los originales de PixelLab están en `Referencias/PixelLab/ArteMinaN01/`.

**Truco de depuración:** copiar el `_Arte.tscn` agregándole `self_modulate = Color(4,0,4,1)` al Relleno. El relleno se ve magenta y se nota enseguida si asoma o si falta.

## Cómo se viste una sala (lo que se hizo en N01)

1. `vestir_sala.py` sobre la sala, y después importar los PNG nuevos.
2. Render con el overlay (cuarto argumento) para revisar **sin tocar la sala**. Mirar las tomas: bordes, esquinas, manchas, marcos que tapen el paso, faroles.
3. Recién cuando se ve bien, se hacen las 3 ediciones en la `.tscn` de la sala:
   - `[ext_resource type="PackedScene" path="res://.../<Sala>_Arte.tscn" id="arte"]`
   - En el nodo `Visible`: `visible = false` (el greybox queda como guía).
   - `[node name="Arte" parent="." instance=ExtResource("arte")]`, justo después de `Visible`.
   - En N01, además, el `modulate` de `FondoMina` pasó de (0.55,0.55,0.62) a (0.85,0.85,0.92).
4. Render final sin overlay para confirmar.

## Próximo trabajo: N02 a N08

Todas las salas tienen la misma estructura (`Colisiones`, `Visible`, `FondoMina`), así que el script debería funcionar sin cambios.
**No hace falta gastar en PixelLab**: el kit de N01 alcanza.

Reglas a respetar:
- **N03_Andamios tiene ediciones del autor. Nunca regenerarla desde el greybox.** Vestirla con el overlay está bien, porque no toca su geometría, pero sí hay que revisar que el arte coincida con lo que el autor editó.
- Al arrancar la sesión, `git status` mostraba N02, N03 y N04 con cambios sin commitear. Pueden ser trabajo del autor: no pisarlos y hacer solo las 3 ediciones del paso 3.
- **No commitear** salvo que el autor lo pida.
- Editar `.tscn` existentes requiere el OK del autor. Si la sesión corre de noche sin él, lo seguro es generar los `_Arte.tscn` y los renders (archivos nuevos) y dejar las 3 ediciones de cada sala listas para que las apruebe. Si el autor autoriza explícitamente editar las salas en el pedido de la sesión, se pueden hacer.
- Si en alguna sala aparece algo raro (un marco tapando un camino, un farol en mal lugar, una vagoneta o una CrumbleFloor mal resuelta), anotarlo en vez de improvisar un parche feo.
- Dejar una hoja de renders por sala en `Diseno/MinaNXX_Arte.png` para que el autor revise a la mañana.

## Sesión 2026-12-09 (noche): N02 a N08 vestidas, más utilería y vida

**Hecho:**
- N02, N04, N05, N06, N07 y N08 tienen `_Arte.tscn` y ya llevan las 3 ediciones, más `FondoMina` a 0.85 como N01. Copia de cada `.tscn` previa en el scratch de la sesión.
- N03 tiene `MinaN03_Andamios_Arte.tscn` y su render con overlay, pero **la sala no se tocó**.
- `vestir_sala.py` ahora acepta nodos con `unique_id` (N03 los tiene).
- **Utilería nueva de PixelLab**, estilo anclado en el puntal, el farol y el piso de N01. Está en `assets/sprites/deco/MinaKit/`, a la mitad del tamaño generado: Barriles, SacosMineral, Herramientas, RielesRotos, CartelCalavera, RestosMinero, CristalesAmbar (con luz ámbar chica) y Polea. Los originales están en `Referencias/PixelLab/ArteMinaInterior/`.
- **Vida nueva.** Escenas en `scenes/world/Rehusables/`, frames en `resources/sprites/MinaVida/`.
  - `CautivoPico` (pica la pared), `CautivoSentado` (exhausto, de espaldas a la pared) y `CautivaSaco` (camina con `WanderingCritter`). Son los cautivos que los bandidos ponen a cavar, como a Capulino (DisenoMundo). Estilo anclado en el sprite de Capulino, a la misma escala 1.158. Son ambiente: sin diálogo ni colisión con el jugador.
  - `Salamandra` y `Escarabajo`, con `WanderingCritter`.
  - `MurcielagoDormido`, con script nuevo `scripts/world/MurcielagoDormido.cs`: cuelga, se mece y se va volando si te acercás.
  - Se reusan `Gota` y `CobwebDecoration` (telarañas en rincones de techo). Hay polillas (CPUParticles2D) en uno de cada tres faroles.
- Todo eso lo coloca solo `tools/arte/vida_mina.py`, que `vestir_sala.py` llama con `exec`; `VIDA=0` lo apaga.
  - Evita todo lo de juego que tenga posición (palancas, cofres, enemigos, transiciones), los postes de los marcos y las pozas de ácido o lava.
  - Los cautivos van contra paredes reales al final de un piso.
  - Es determinista por nombre de sala.
- N01 se regeneró con la vida. Con `VIDA=0` sale idéntica a la aprobada (verificado con diff), así que solo se le sumaron los nodos nuevos.
- `tools/arte/montar_sala.py <dir> <out.png> [ancho]` arma la sala entera, con cada toma en su lugar. Las hojas están en `Diseno/MinaN0X_Arte.png`.

**Ojo con el brillo de las capturas (encontrado 2026-12-09):** el proyecto usa `hdr_2d=true`, así que `get_image()` del viewport sale en espacio lineal. Las capturas de `render_sala.gd` se veían **unas 4 veces más oscuras que el juego real** (brillo medio 9 contra 37), y la hoja de N01 que se aprobó era de esas. Ya está corregido: ahora convierte a sRGB y coincide con lo que graba `--write-movie`. Las hojas `MinaN0X_Arte.png` se rehicieron con el color correcto; `MinaN01_Arte.png` (la aprobada) quedó como estaba.

**Video:** `tools/arte/video_sala.gd` recorre la sala en zigzag con el juego corriendo. Se graba con `--write-movie x.avi --fixed-fps 30`, y hay que recortar los primeros 4 s, que son de carga. El jugador va invisible junto a la cámara para que la vida reaccione. Tiene overlay opcional como `render_sala.gd`.

**N03: lo que falta para enchufarla** (son las mismas 3 ediciones que en las demás, más el fondo):
1. `[ext_resource type="PackedScene" path="res://scenes/world/Mapas/MinaNueva/MinaN03_Andamios_Arte.tscn" id="arte"]` después del último ext_resource.
2. En el nodo `Visible` (tiene `unique_id`), agregar `visible = false`.
3. `[node name="Arte" parent="." instance=ExtResource("arte")]` justo después del bloque de `Visible`.
4. Opcional, como N01: `FondoMina` `modulate` de (0.55, 0.55, 0.62) a (0.85, 0.85, 0.92).

El arte sale de las colisiones actuales de N03, con las ediciones del autor incluidas. Si el autor vuelve a mover bloques, hay que regenerar solo el `_Arte.tscn` y nunca la sala.

## Pendiente / sin verificar

- El autor no jugó N01 entera todavía; aprobó por capturas.
- Los marcos se repiten iguales (un solo diseño de puntal y viga). Si molesta, se pide una variante a PixelLab pasándole como estilo la pieza aprobada.
- Falta revisar cómo queda la TablonPodrido (CrumbleFloor dibuja su propio relleno) al lado de los bordes nuevos.
- El bloque DBG que quedó en `vestir_sala.py` es inofensivo.

**Rieles con textura (2026-12-09):** `MineRail.BuildVisual` dibuja ahora una tira de PixelLab, `assets/sprites/tiles/MinaBordes/Riel.png` (103x24, riel con durmientes y grava), como Line2D en modo tile. La cara de arriba del riel queda sobre los puntos del recorrido, que es donde apoyan las ruedas. Si falta la textura, vuelve al riel greybox de siempre. Vale para todos los carros, `MineCart` y `LooseMineCart`, y no se tocó `MineCart.cs`. Hoja de prueba: `Diseno/MinaRieles.png`. En los saltos (`TramosSalto`), la punta rota se dobla hacia abajo usando solo el hierro (`RielPunta.png`, las filas de arriba de `Riel.png`); los durmientes cortan en el borde. Hoy ninguna sala de la Mina Nueva tiene saltos. Hoja: `Diseno/MinaRielesSaltos.png`.

**Arreglos (2026-12-09, tarde-noche):**
- **N03 enchufada:** se hicieron las 3 ediciones (más FondoMina a 0.85), verificadas con diff contra el backup. Los cambios que tenía el usuario siguen intactos.
- **Cofre de N05:** `CofreOrilla` pasó de x=880, que caía adentro de Roca12, a x=928, sobre la orilla del lago de ácido.
- **Reja de N02:** `Door.cs` tiene un export opcional `Arte` (Texture2D) que se repite a lo largo de la puerta; si está vacío, la puerta se ve como siempre. En `RejaAtajo` va `assets/sprites/deco/MinaKit/Reja.png` (32x40, dos barrotes de hierro remachados, PixelLab). Con travesaños se leía como una escalera, por eso quedó solo con barrotes.
- **Pieza oscura de N06:** era la viga de un marco metida detrás de un tablón. `vestir_sala.py` ya no pone marcos detrás de una plataforma one-way. Se regeneraron N01, N04 y N06, con un marco menos cada una (también caía detrás de un tablón), y por eso esas zonas pierden dos faroles. Las demás salas salen byte-idénticas.
- **Salamandras:** `self_modulate` (0.62, 0.52, 0.46) en `Salamandra.tscn`, para que no se lean como huesos.

## Sesión 2026-12-14: oscuridad, faroles variados, utilería 2 y pinchos de mina

- **Oscuridad de cueva en toda la mina:** cada sala tiene un `Oscuridad` (`CanvasModulate` 0.05, 0.05, 0.08), igual que las cuevas. `exportar.py` lo genera. Las salas con pocas luces (N06, N11, N13, N14) quedan muy oscuras: falta decidir si llevan más faroles.
- **Fondo:** todas las salas usan `assets/backgrounds/fondoMIna.png` (el de N10). `exportar.py` también.
- **Faroles −40%:** energía 1.3 → 0.78.
- **Faroles variados** (`tools/arte/faroles_mina.py`, lo llama `vestir_sala.py` y también se corre suelto sobre un `_Arte.tscn`): cada par de faroles de un marco recibe una variante fija por sala, sin repetir la del par anterior. Variantes: `pared` (el original), `cadena` (FarolCadena), `antorcha` (AntorchaPared, parpadea fuerte), `vela` (VelaViga, luz pálida y chica) y `roto` (FarolRoto, sin luz ni polillas; a lo sumo uno por sala y nunca el primero). Las luces que parpadean usan `FlickerLight.cs`. Es idempotente (guarda `metadata/centro_y`).
- **Utilería 2** (al final de `vida_mina.py`, con su propio rng, así no mueve nada de lo anterior): `CarroVolcado` y `CajaDinamita` en el piso. **`VetaOro` y `VigasCruzadas` se sacaron (2026-12-14):** al autor no lo convencieron (la X parecía flotar en el aire); los PNG siguen en `MinaKit/` sin usar. En las salas ya vestidas se **inyectaron** solo los nodos `Extra*`, sin regenerar el resto. Originales en `Referencias/PixelLab/ArteMinaDeco2/`.
- **Pinchos de mina:** `PinchosFila` acepta un `Arte` (tira de pixel art: pinchos arriba, tablón abajo, `ArteFilaBase`, `ArteEscala`), y `SpikeAccordion` acepta una `Pieza`. `scenes/world/Rehusables/PinchosMina.tscn` es un SpikeTrap de 128 px con `assets/sprites/deco/MinaKit/Trampas/PinchosMina.png`. En N01 hay uno en el foso bajo el puente podrido (cosa `pinchos` en `salas.py`/`exportar.py`).
- **N01:** el puente 2 es un solo tablón podrido de 192 px (trampa `CrumbleFloor` con `node_paths` bien puesto y arte propio).

- **N01, rincón del Punk (2026-12-14):** `Enemigos/FogonPunk` en (1408, -352): olla colgada de un trípode sobre un fuego chico, con una rata ensartada (PixelLab, `MinaKit/OllaFogon_0-5`, 6 cuadros, escala 1.4) y una luz `FlickerLight` naranja tenue (0.45). El Punk mira a la derecha (`OrientacionInicial = 2`), hacia el fogón y de espaldas a quien llega por el camino alto. Ambiente `ColoniaMurcielagos` en (1040, -40).
- **Montacargas N02 y N14 (2026-12-14):** el auto quedaba 39 px bajo el piso (el origen de `Elevator.tscn` está 39 px arriba del piso del auto), la cadena terminaba en la parada de arriba en vez del techo y la palanca de arriba de N02 flotaba sobre el pozo. `exportar.py` ahora resta esos 39 px, calcula `DrawnDistance` hasta la primera roca sobre el pozo y apoya cada palanca en piso firme (una celda adentro del borde). En las dos salas se corrigieron solo esos tres nodos, sin regenerarlas.
- **Reja de mina (2026-12-14):** `MinaKit/RejaMina.png` (36×192), un rastrillo de PixelLab (original en `Referencias/PixelLab/ArteMinaDeco2/RejaMina_original.png`) armado a 192 px: cabeza + tramos lisos repetidos + 2 bandas remachadas + puntas. Reemplaza al tile `Reja.png` ("dos maderas", cutre). `Door.cs` ahora dibuja el arte con su propio ancho, aunque sea más ancho que el cuerpo de 32 px. `exportar.py` se lo pone a las rejas de las salas `MinaN*`; está dibujada para 6 tiles de alto, así que en una reja más baja se ve solo la parte de arriba.
