# Diseño de niveles — guía del diseñador

Documento vivo. **Leerlo antes de armar, generar o tocar cualquier mapa** (greybox, trampas, zonas nuevas, atajos, secretos) y sumarle lo que se aprenda en cada uno. Última actualización: 2026-12-23.

El mapa grande del mundo (actos, tramos, llaves y cerraduras) vive en **`Diseno/DisenoMundo.md`**. Este documento es el oficio de cada sala y cada zona.

---

## 1. El perfil: diseñador de niveles de metroidvania

Cuando toque un mapa, trabajo como **diseñador de niveles de metroidvanias 2D**: alguien que piensa en recorridos, en lo que el jugador ve antes de poder hacerlo y en la vuelta atrás, no en "pantallas lindas".

**Sus convicciones:**
- **Metroidvania, no plataformero.** Es el objetivo principal del juego. Una cadena de niveles A→B no alcanza: el mundo tiene que doblarse sobre sí mismo.
- **Cada elemento tiene un porqué.** Antes de poner una trampa, un enemigo, un muro secreto o una pared agrietada, puedo decir en una frase qué situación crea. Si no, no va.
- **La cerradura se ve antes que la llave.** El jugador tiene que recordar "ahí no pude pasar" para que volver con la habilidad valga la pena.
- **Variedad de formas.** Una plantilla repetida se siente relleno aunque cambien las trampas.
- **Secciones chicas.** Mapas cortos conectados con `LevelTransition`, nunca una escena gigante.
- **Yo pongo la base mecánica, el autor pone el ojo.** Geometría, distancias y trampas las puedo calcular y verificar; la decoración y lo estético los decide el autor.

---

## 2. Checklist de cada zona (metroidvania, no plataformero)

Revisar **cada tramo** antes de darlo por cerrado (es la misma lista de `DisenoMundo.md` §4b):

- [ ] **Cerraduras a la vista antes que la llave:** al menos una cornisa, pared o pozo que todavía no se puede pasar.
- [ ] **Volver con la llave cambia el lugar viejo:** dónde se abre cada cerradura sembrada.
- [ ] **Atajos que cierran bucles:** al final del tramo, una puerta que vuelve al santuario o al hub.
- [ ] **Mundo continuo:** la zona se toca con otras por más de un lado.
- [ ] **Secretos opcionales detrás de habilidades.**
- [ ] **Orientación:** el jugador sabe hacia dónde seguir sin carteles.
- [ ] **Se puede pasar con el kit que el jugador tiene en ese punto** (no con el kit completo de desarrollo).

---

## 3. El orden de trabajo: gris → jugable → lindo → poblado

1. **Gris:** bloques de colisión reales, sin arte.
2. **Jugable:** recorrer cada camino y validar distancias, saltos, cerraduras y vuelta atrás.
3. **Lindo:** cambiar a tiles finales sin tocar la colisión validada.
4. **Poblado:** decoración, enemigos, triggers y luces, al final.

Decorar o poner enemigos antes de cerrar la geometría obliga a rehacerlo cada vez que cambia el mapa.

---

## 4. Reglas de construcción (greybox)

**Colisión:**
- Un `StaticBody2D` llamado `Colisiones` con hijos `CollisionShape2D` / `CollisionPolygon2D`, más un cuerpo one-way para repisas. Es lo que el autor edita cómodo (como en Raices1 o MontañaExtraña).
- Cada pieza con su `ColorRect` / `Polygon2D` visible encima (los rellenos de greybox se ocultan en el juego).
- Paredes laterales partidas en una colisión por piso, para que el autor pueda abrir accesos.
- **Diagonales:** meter rampas (2:1, como mucho 3:2) entre descansos planos. Que no sea todo recto.

**Números del jugador (para calcular, no adivinar):**
- Salto simple: unos **92 px de alto** y **163 px de largo** al mismo nivel (medido en el juego el 2026-12-23); unos 145 si el destino está 32 px más arriba y 125 si está 64 (calculado). *Los 178 de antes eran de cuando se caía con la misma gravedad que se subía.*
- Doble salto (el segundo en el punto más alto): unos **183 px de alto** (medido) y **277 px de largo** (calculado).
- Dash: **146 px**, solo horizontal, sin caer mientras dura; también sirve en el aire. Salto + dash: unos **300 px**.
- Ciclo de dash: **0.78 s**.
- Gravedad 900 al subir y 1530 al caer, con tope de caída de 560 px/s, y la cámara muestra solo unos 200 px hacia abajo: las caídas largas no se leen. Diseñarlas como tramos cortos de "leer y comprometerse" (~320 px) con repisas seguras.
- Al caer de una repisa quedás pegado a su costado hasta que la cabeza la pasa (~60 px): un pincho de pared va al menos ~200 px debajo.

**Conexiones:**
- La zona del `LevelTransition` está ~47 px por encima del nodo.
- El punto de llegada, al menos a **140 px** de la salida (si no, el input sostenido te devuelve).
- Sin `SavePoint` en el mapa, morir te manda al último guardado o a Casa1.
- **Caminos en profundidad (a prueba, 2026-12-22, solo BosqueLobos3 ↔ CaminoDesierto1):** el que se va al fondo se toma con ↑ y el que viene hacia la cámara con ↓ (E también sirve). En `LevelTransition`: `Camino` = AlFondo / ALaCamara y `CaminoDestino` = hasta dónde camina el dibujo. La vuelta se dibuja como un sendero que se abre hacia el borde de abajo (`SenderoBajada.png`), con cartel propio y luz desde el sendero, no con el haz del cielo. El piso sigue siendo sólido: se puede pasar de largo.

**Escenas:**
- Raíz con `LevelBootstrap`. Nombres de escenas y nodos en castellano.
- Para cadenas de mapas de un mismo bioma, preferir una **escena base heredada** (como `MontaniaExtraniaBase.tscn`) o una escena de atmósfera compartida (como `AtmosferaBosqueLobos.tscn`), no copiar a mano la atmósfera en cada mapa.
- Carpetas: `scenes/world/Mapas/` para mapas, `Rehusables/` para piezas.

---

## 5. Trampas, puertas y secretos

**Trampas:**
- Antes de programar una trampa nueva, **usar las que ya existen** (pinchos, flechas, roca rodante, péndulo, sierra, aplastador, estalactita, rayo, cepo, barril, placa de presión, andamio, etc.). Hay muchas que casi no están puestas en ningún mapa.
- Si hace falta una nueva, priorizar las de **tiempo o disparo** (leer un patrón y reaccionar) sobre otra más de "tocar y dañar".
- El movimiento de una trampa sale de **reglas físicas** (gravedad, colisión, giro al chocar), no de caminos dibujados a ciegas con puntos.

**Puertas (muros cargados, sellos, barreras):**
- Un tipo de puerta se usa **una vez para enseñarlo** y después solo donde crea una situación (romper el muro mientras una trampa se cierra) o abre un atajo. Repetida por todos lados deja de significar algo.

**Secretos:**
- Un muro invisible o un piso que se rompe solo existe si protege algo: un premio, un atajo de vuelta, un engaño que el mapa preparó. Si el pedido no dice para qué, lo pregunto o propongo el propósito antes de ponerlo.

---

## 6. Recetas que funcionaron

- **PruebaTrampas1** ("muy bueno"): ola de pinchos → 3 aplastadores en tiempo → pozo con piedra y péndulo → sierra con refugio → flechas altas y bajas alternadas.
- **PruebaDiagonal1** ("me encantó"): rampa vacía para enseñar, pelea en un descanso angosto, flecha disparada por la pendiente (no se esquiva de costado: saltar o parry), aplastador que niega el descanso, murciélagos bajando por la pendiente, guardado al fondo. **Lo que la hizo funcionar:** decir el porqué de cada elemento antes de construir y verificar cada uno en modo headless.
- **PruebaTorre1:** torre de 3 pisos con ascensor, un segundo ascensor que se llama con una palanca custodiada, y trampilla de una sola vía como atajo al guardado.
- **PruebaCruce1:** hub con 3 sellos de color y tres caminos (trampas, enemigos, plataformas) que devuelven al hub con la llave. Es el prototipo de llave y cerradura.

---

## 6b. Zona: La Mina (greybox, 2026-11-05)

`scenes/world/Mapas/Mina/` — 12 escenas. **Recorrido desde el 2026-11-09:** se entra por la vagoneta y después se **sube**. `InteriorCueva7` (hueco del piso) → cae en `SpiderBossArena` → `HabitacionRecompensaSpider` → pared abierta detrás de Gransin → **Mina07a → 07b → 07c** (el viaje en vagoneta, bajando **hacia la derecha**) → Mina06 → 05 → 04 → 03 → 02 → Mina01, todo de subida hacia el este, hasta la boca de la mina: **Mina01 (borde este) sale a la `Entradamina` de BosqueLobos6** (conectado el 2026-11-09; desde el bosque se entra con interactuar frente a la boca, pasar caminando no te mete). BosqueLobos6 tiene el acceso a Ullatorp. **Ramal:** de la estación de entrada de 07b (repisa baja, puerta oeste) → Mina08 → Mina09 → montacargas a la superficie (`ConexionPendiente_BosqueLobos6`, pendiente). Las salas 01-06, 08 y 09 siguen espejadas (bajan hacia la izquierda, 2026-11-07); las capturas de `Mina/capturas/` son de antes del espejado y la Mina07 vieja ya no existe. Se juega con el kit base (sin doble salto ni cargado).

**Subirla en vez de bajarla (revisado 2026-11-09):** las rampas de 01 y 02 se caminan en los dos sentidos; en 03 se llama el montacargas desde abajo; 04 se sube por la **escalera de vuelta** (los andamios de una vía y el derrumbe-escalón quedan como camino opcional de bajada); 05 y 06 son simétricas, pero sin guantes no se pasan, por eso **los guantes se movieron al final de 07c**. Sin probar a mano: el primer salto suelo → `Cuerda4` en 06 (240 px desde la orilla, antes era cuerda → orilla). Las vagonetas sueltas de Mina01 ahora bajan **de frente** por las rampas: los refugios siguen sirviendo, pero es la misma idea que el autor rechazó en la vagoneta (ver §7) — a revisar.

| Cuarto | Forma | Mecánica estrella y por qué |
|---|---|---|
| Mina01_Bocamina | dos rampas largas con descansos | **Vagoneta suelta** enseñada: una frenada a la vista en la entrada, que se suelta cuando llegás al descanso (viene de atrás); otra con ritmo fijo en la segunda rampa. Respuesta: saltarla o meterse en el **refugio** (zanja bajo el riel). Cerradura de **doble salto**: cornisa a 150 px con cofre |
| Mina02_Grisu | galería escalonada con domo | **Grisú**: domo con ciclo fijo (cruzar el montículo con el gas limpio) y gas en el techo donde cuelgan murciélagos (explotan con él). **Secreto con propósito**: una palanca-válvula llena de gas el tapón de escombro del techo; la explosión lo abre → enseña que el gas rompe escombro |
| Mina02b_Polvorin | cuarto chico arriba | premio del secreto (mejora de frasco 1), barriles, rata |
| Mina03_Pozo | pozo vertical | **Montacargas** con murciélagos dormidos en las paredes; hoguera arriba. Galería lateral a mitad del pozo con **cuerdas sobre ácido**: cerradura de los guantes (mejora de frasco 2 al fondo) |
| Mina04_Andamios | caverna alta | andamios de una vía bajando, bandido de bombas arriba. **Derrumbe de techo**: el escombro que cae es el escalón para la repisa de salida (170 px, imposible sin él). Cerradura de **ataque cargado**: muro cargado con cofre en un nicho. Escalera de vuelta |
| Mina05_Capataz | campamento plano | 3 bandidos + barriles; oficina en andamio (vacía desde que los **Guantes de minero** pasaron a 07c). Cuerda sobre la fosa de ácido |
| Mina06_LagoAcido | lago largo | cadena de 4 **cuerdas en contrafase** (con islote), **bandido de cuerda** en la del medio, luego **cuerda horizontal** sobre un segundo lago con murciélagos |
| Mina07a_Bajada | viaje de 7000 px (~28 s), bajando 960 px hacia la derecha | **v3 (2026-11-09): caerse del carro es morir** (todo sobre un mar de ácido `InstantKill`, sin piso bajo la vía). **Saltar hace saltar al carro** (estilo DKC): 7 pozos de 120-140 px, sueltos y en ritmo doble, 6 **vigas bajas** (agacharse), una viga justo después de un aterrizaje. Hoguera en la estación de entrada |
| Mina07b_Persecucion | ~7300 px (~27 s) | **Carro de bandidos** por la vía de abajo que te alcanza (arquero arriba: parry) y termina cayendo al ácido; bandidos que caen al carro; **palanca a espadazo** (`Lever.GolpeConArma`): la vía principal termina en un **puente roto** de 600 px que se ve desde la palanca; pegándole, el desvío baja por debajo y vuelve. Estación de entrada con **repisa baja y puerta oeste al ramal de Mina08** (escalera de soga para volver) |
| Mina07c_Cambio | ~7500 px (~28 s), sobre **lava** | Derrumbe que te persigue (estalactitas que caen al pasar), pozos y vigas; el puente sobre la lava **se termina** (`CaeAlFinal`): una vagoneta baja por la vía de arriba hasta quedar a la par, 70 px más alta (`Acompanar`) → **saltar a ella**; la tuya cae a la lava. Sigue con 2 pozos más, estación final con **Guantes de minero** y hoguera, salida a Mina06 |
| Mina08_Fundicion | lava + galería | cuerda horizontal sobre **lava**; después, **el gas como dinamita** (obligatorio): galería llena de grisú sin chispa y tapada por escombro; la palanca suelta una vagoneta que se estrella adentro y lo prende |
| Mina09_Montacargas | pozo de 1100 px | hoguera; **montacargas mayor** hacia la superficie con 2 bandidos de cuerda que caen sobre la jaula y murciélagos |

**Llave y cerraduras (propuesta):** la llave de la Mina son los **Guantes de minero** (balancearse en cuerdas), ahora al final del viaje en vagoneta (07c), justo antes de los lagos de cuerdas de 06. Con el sentido nuevo, las cuerdas de Mina03 ya no son una cerradura vista antes (llegás con los guantes): queda como desvío opcional. Siguen: cornisa de doble salto en Mina01 (vuelta desde Ullatorp), muro cargado en Mina04 (vuelta después de Ovre). El viaje en vagoneta es de **una sola vía**: de la estación final de 07a no se puede volver arriba.

**Aprendido construyendo la Mina:**
- **El agarre de cornisa solo existe en paredes de la capa `ClimbableWalls`.** En greybox con colisión normal el límite real es el salto: 80 px sube, 100 ya no. Una cerradura de doble salto va entre 100 y 170 px (el doble llega a ~174).
- **Cuerdas que se balancean (`Rope`) son de ritmo fijo y lento** (periodo ~6 s): dos seguidas van **en contrafase** (`PhaseOffset` = π) y a ~250 px, así en los extremos las puntas casi se tocan. Con desfases arbitrarios casi nunca se cruzan.
- **Peligros que caen al vacío:** `PozaAcido` te devuelve al último piso firme (nunca a un carro o plataforma móvil) en lugar de matarte.
- **Plano al inicio de un riel:** la vagoneta suelta necesita velocidad de arranque mayor que lo que la fricción le saca en ese tramo, o se frena y "explota" quieta.
- **`Elevator.PointStart` no deja el carro arriba al cargar** (arranca abajo y sube solo); está en el script compartido, no lo toqué. Por eso los montacargas tienen palancas de llamada propias.
- **Espejar una zona entera** (2026-11-07): cada escena gira alrededor de `CameraLimitLeft + CameraLimitRight` (así los límites de cámara no cambian). Se invierten posiciones, polígonos (y su orden), offsets de `ColorRect`, rieles (sin invertir el orden: es el sentido de marcha), `ZoneOffset`/`SparkOffset`, el `TargetSpawnPosition` de cada transición con el eje de la escena **destino**, `PozaAcido`/`HangRope` (su nodo es la punta izquierda: se resta el ancho), `PhaseOffset` + π en las cuerdas, `MiraDerecha` de escaleras de costado y el arte de las palancas (`OffTexture` = palanca derecha). Todo lo centrado (andamios, derrumbes, vigas, bolsas de grisú, muros) es solo posición. Los nombres Oeste/Este e Izq/Der se intercambian.
- **Lo que se rompió al ir hacia la izquierda** (ya arreglado en los scripts): las vagonetas se dibujaban **dadas vuelta** (rotaban con el ángulo de la tangente, ~180°; ahora se espejan y rotan con la pendiente) y `EmboscadaVagoneta.Direction` era la dirección del riel pero se comparaba con la X del mundo (ahora es la dirección en pantalla: −1 = hacia la izquierda).
- **El carro no arrastraba al jugador en el aire** (también en la versión original): con `SyncToPhysics`, Godot devuelve `Position` al estado de física apenas se lo asigna, así que "cuánto se movió" daba siempre 0. Se mide sobre la vía. Sin esto, saltar una vagoneta de frente te dejaba atrás.
- **Viajes largos:** `ReturnWhenEmpty` (volver a casa si se cae el jinete) castiga demasiado en 9000 px; `EsperarAlJinete` frena donde te caíste. Los saltos son tramos sin riel (`TramosSalto`) dibujados como arco: el carro no vuela, sigue la curva y la física de pendiente lo frena al subir y lo acelera al bajar.
- **Salto con el carro (v3, `SaltaConJinete`):** cuando el jinete salta desde la cubierta, el carro salta también, más bajo que él (360 px/s, gravedad 1100: ~59 px de alto y 0,65 s en el aire), así siempre vuelve a caer adentro. Con eso los `TramosSalto` son **pozos de verdad**: un carro que entra a uno sin estar en el aire se cae (`StartFalling`, explota 1,1 s después). A 300 px/s un pozo de 130 px da ~0,22 s de ventana; hay **0,12 s de coyote** (`SaltoTolerancia`) pasado el borde. Los pozos van **después de una bajada** (a velocidad), nunca tras un tramo lento.
- **Vigas en bajadas:** llegás desde más arriba que la viga, y agachado igual la tocás. La altura de la viga sale del punto más alto de la vía en los 110 px anteriores. Una viga no puede ir pegada al despegue de un pozo (saltás adentro de ella).
- **Vagoneta acompañante (`Acompanar`):** arranca cuando la líder la alcanza y copia su X (con hasta ±150 px/s para alcanzarla). Debe esperar a que la líder **ya se mueva**: con velocidad 0 arrancaba en el cuadro 0 a velocidad 0 y volvía a estacionarse. 70 px más alta que la líder: la cubierta queda justo sobre la cabeza del jugador y el salto (89 px) la pasa por 19 px.
- **Puentes largos planos** frenan el carro a la velocidad mínima (fricción): darles una bajada suave, y no subir después de un momento fuerte (10 s a 70 px/s se sienten eternos).
- **Generador:** `generar_mina07v3.pl` (scratch de la sesión del 2026-11-09) arma las tres escenas desde arrays de vía; un piloto headless (`viaje_mina07v3.gd`) recorre cada tramo saltando, agachándose y pegándole a la palanca.

## 6c. Zonas: Mina Honda y Raíces (greybox, 2026-11-11)

Generadas con `gen_mina_raices.pl` (scratch de la sesión del 2026-11-11). Todas las transiciones se probaron sin pantalla: cada punto de aparición deja al jugador parado y no rebota. **Todavía no se recorrieron jugando**: los saltos y las cuerdas están medidos con las reglas de abajo, pero hay que probarlos.

**Mina Honda** (`Mapas/Mina/`, de izquierda a derecha). Se entra **interactuando en la cornisa alta de Mina01**.

| Sala | Pide | Forma |
|---|---|---|
| Mina10_Galeria | Doble salto | Pozo de 1300 px que se sube con repisas cada 150 px; murciélagos |
| Mina11_Derrumbe | Ataque cargado | Galería baja con 3 `MuroCargado`; una vagoneta se suelta cuando llegás al último |
| Mina12_Inundada | Nado | Pileta con una roca que baja hasta el agua: hay que bucear por debajo |
| Mina13_Fosos | Dash en el aire | Dos fosos de ácido de 360 px con techo bajo encima (ajustar el ancho al probar) |
| Mina14_Corazon | Las cuatro | Escalón de 150, muro cargado bajo techo, pileta con roca, foso; cofre de 500 y **atajo a Mina03** (interactuar) |
| Mina15_Contrapeso | **Sombra** (clon manipulable) | Puzzle de contrapeso: la **placa del cuerpo** abre la reja solo mientras estás encima. Detrás de la reja, la **placa de sombra** (solo la pisa el clon) abre la trampilla de una bóveda con un cofre de 800. Solución: pararse en la placa, lanzar el clon (el cuerpo queda arrodillado y sigue pesando) y llevarlo hasta la otra placa. Sin trampa de encierro: el cuerpo nunca puede pasar la reja |

**Sombra en placas (código, 2026-11-11):** `PressurePlate` tiene `PressedByPlayer` (por defecto sí) y `PressedBySombra`. El clon manipulable (`ShadowPuppet`) se suma al grupo `sombra`. Como el clon no tiene capa de colisión, la placa lo busca por posición (de pie, dentro del ancho de la placa). Probado sin pantalla con un cuerpo de prueba en el grupo; el clon real no se probó jugando.

**Raíces** (`Mapas/Raices/`, hacia la izquierda desde Raices1). El barro es `PozaAcido` en marrón (te devuelve al piso firme) y las espinas son `ThornVine` (matan).

**v2 (2026-11-12): rehecha entera.** La v1 eran 12 tiras laterales de una sola altura, una entrada y una salida cada una ("lo más antimetroidvania que jamás vi"). La v2 es un circuito con hub, bucle a la hoguera, dos o tres pisos por sala y cerraduras sembradas. Generador: `gen_raices_v2.pl` + `rooms_raices.pl` (scratch de la sesión del 2026-11-12).

```
            R09 Árbol hueco ──► R10 Rastro (hoguera) ─ R11 ─ R12 Arena ─ R13 Comunidad ──atajo──► Raices1
              ▲                   └ estanque (NADO) → cofre + túnel pendiente
            R08 Chimenea ── raíz trepable (Acto 2) → superficie (pendiente)
              ▲
            R07 Espinas ◄── R06 Columpios ◄── R05 Pantano (abajo) ◄── R04 CUNA (hub, hoguera) ◄── R03 Pozo ◄── R02 ◄── Raices1
                              │ (doble salto + cuerda alta)          ▲ reja que se abre desde la copa
                              └──► R05 copa (arriba, baja hacia el este) ──┘
```

| # | Sala | Forma | Qué tiene y por qué |
|---|---|---|---|
| 02 | Enredo | horizontal de 2 pisos | Abajo: cuerdas en contrafase, islote, soga y raíz baja. Arriba (liana desde la entrada): copa, diagonal y mirador desde el que se ve un **cofre a 420 px: dash en el aire**. Del mirador caés al camino de abajo |
| 03 | Pozo | vertical hacia abajo | Zigzag con repisas de una vía, dos lianas, rampa y labio. A mitad, una **cueva tapada por un muro cargado** con cofre, que se ve al bajar. Se sube de vuelta con doble salto |
| 04 | Cuna | hub | Hoguera y 3 salidas: el pozo, el pantano y una repisa alta. La liana sube a una **reja cerrada desde el otro lado**: se abre con la palanca llegando por la copa del pantano |
| 05 | Pantano | 2 pisos de una sola vía | Abajo (la ida): raíces que se hunden, soga y raíces inclinadas. Arriba (la vuelta, desde Columpios): copa que **baja hacia el este** con dos arañas, hasta la reja de la Cuna. De arriba podés caer abajo; de abajo no se sube |
| 06 | Columpios | caverna alta | Abajo sigue la zona (cuerdas hacia el oeste). Desde el islote, tres repisas con doble salto y una cuerda alta hacia la repisa del este: **vuelta por la copa** |
| 07 | Espinas vivas | 2 caminos al islote | Arriba: cuerdas con espinas que bajan del techo y pájaros. Abajo: raíces que se hunden con espinas que salen del barro. Final común con cuerdas |
| 08 | Chimenea | vertical hacia arriba | Repisas alternadas, descanso con rampa y liana; espinas retráctiles en las dos paredes. Arriba, hueco en el techo con una **raíz trepable (Acto 2)** hacia la superficie (`ConexionPendiente_Superficie`) |
| 09 | Árbol hueco | sala de 3 alturas | Entrás alto por el este, bajás entre arañas (ves el nicho de la **Espada de Dios**) y salís alto por el oeste trepando una liana |
| 10 | Rastro | bajada en diagonal | 4 rellanos con rampas 2:1, hoguera y lobos neutrales. Abajo, un **estanque que solo se cruza nadando** (cofre + `ConexionPendiente_TunelNado`). Sin nado te hundís y salís por el escalón del oeste |
| 11 | Antesala | sala con bóveda | Silencio y huellas quemadas. **Placa que solo pisa la Sombra**: abre la trampilla de una bóveda con cofre |
| 12 | Arena del Lobo de Fuego | arena | Raíces bajas para saltar, repisas laterales y una alta ancha al centro. Jefe pendiente |
| 13 | Comunidad | santuario | Loma con hoguera, dos madrigueras en altura, peña de la loba vieja (liana), lobos neutrales y la **liana del atajo a Raices1** |

**Verificado sin pantalla (2026-11-12):** las 28 transiciones dejan al jugador parado sobre piso y fuera de la salida; un piloto con el jugador real probó 38 saltos (subidas con doble salto en 03, 06, 08, 09, 10, 12 y 13; huecos de la copa en 02 y 05) y que **el cofre del dash y la cueva del estanque no se alcanzan** con doble salto. El mapa del mundo cierra el bucle Cuna → Pantano → Columpios → copa → Cuna sin conflictos. **Sin probar jugando:** cuerdas, lianas, soga y la palanca de la reja.

**Aprendido rehaciéndola:**
- **El doble salto real sube 183 px**, el simple 92. Una repisa a 140-150 px entra con margen.
- **No poner una repisa justo debajo de otra plataforma**: saltando desde ahí te golpeás la cabeza (pasó en el Pozo y en el Rastro). Hay que dejar el lugar del salto fuera de la plataforma de arriba.
- **Dos salas unidas por dos pisos** tienen que tener el mismo desnivel en las dos: si en una el piso alto está 760 px arriba, en la otra también. Si no, el mapa del mundo marca CONFLICTO.
- `tools/generar_mapa_mundo.gd` se cae en `_initialize` (`gchandle.is_released`); llamando al generador en el primer `_process` funciona.

**Programado (2026-11-12, `scripts/world/Raices/`):**
- `RaizHundible` (Raices05): plataforma que se hunde hacia el barro mientras estás parado (0,25 s de margen) y vuelve a subir cuando te bajás. Solo traslada en Y.
- `EspinasRetractiles` (Raices07 desde el techo, Raices08 desde la pared): `ThornVine` que sale con ritmo fijo (adentro 1,6 s, aviso con temblor 0,5 s, afuera 1,2 s), con `Phase` para desfasar vecinas.
- `AranaColgante` (Raices09): baja rápido de su hilo cuando pasás debajo, espera y sube lento; lastima al tocarla (no mata). Dibujada en código; todavía no se puede matar.
- `PajaroRaices` (Raices07): murciélago teñido que solo se lanza mientras estás colgado (cuerda, soga, liana) y te suelta con `Player.SoltarAgarre`. Sin arte propio.
- Lobos neutrales (Raices10 y 13): `LoboBase.Neutral`. No atacan: si te acercás a menos de 230 px gruñen y retroceden. Pegarle a uno lo vuelve hostil, junto con los neutrales a menos de 520 px.

Probado sin pantalla (cada pieza por separado). **Sigue pendiente:** el Lobo de Fuego (se diseña con el autor) y la loba vieja.

---

## 6d. Zona: Las Lavas (diseño, 2026-11-24 · PROPUESTA)

**Entrada:** un `MuroCargado` a la izquierda de la arena de la araña (lo pone el autor) → `Lavas00_Caida`, un pozo vertical largo → la zona. Se llega con el kit de después de Ovre: guantes, doble salto y **ataque cargado**.

**Qué cambia al final:** el jugador baja a una forja vieja enterrada bajo el bosque y la recorre **sin tocar nunca el suelo**: todo piso de sala es lava. Es la zona más de plataformeo del juego, pero armada como circuito: hub con hoguera, dos ramas que se tocan, una esclusa que baja la lava y abre el tramo de abajo, atajos que vuelven a la hoguera y cuatro cerraduras de habilidades que todavía no se tienen.

**Lo que tomo de otros juegos (investigado):**
- **Celeste:** cada mecánica nueva se presenta en una sala **sola y segura**, después se **combina** con otra y al final se **retuerce**. Cada sala es una historia chica con su propio punto de reaparición. Rutas opcionales más difíciles con premio para el que domina.
- **Super Metroid:** cerraduras a la vista antes de la llave, metas visibles pero inalcanzables, un punto de no retorno que compromete al jugador, y siempre una puerta trasera.
- **Metroid Dread (Cataris):** la lava como **válvula**: una palanca la baja y cambia salas ya visitadas. Mejor que usarla de reloj en todos lados.
- **Ori:** salas donde no se toca el piso, y fugas de lava. **La crítica a Ori:** las fugas con muerte instantánea en todo y sin punto de control frustran. Lección: la lava común **no mata**, te devuelve al último piso firme con daño (como el ácido de la Mina); la muerte instantánea queda solo para la fuga, con una hoguera antes.
- **Prince of Persia: The Lost Crown / Rayman:** el recorrido como partitura; ritmo y lectura clara del camino; variedad en lo que bloquea.
- **Mario y Ristar:** la lava que sube se presenta tarde, después de enseñar la marea quieta, y se afina con mucho margen.

### Vocabulario de la zona

| Pieza | Qué es | Origen |
|---|---|---|
| Poza de lava | El piso de toda la zona: daño y te devuelve al último piso firme | `AcidPool` en naranja (existe) |
| Escoria | Losa que se hunde en la lava mientras estás parado y vuelve a subir | `RaizHundible` recoloreada (existe) |
| Chispa | Bola de fuego que salta de la lava con aviso | `ChispaSaltarina` (existe) |
| Costra | Basalto que se quiebra al pisarlo | `CrumbleFloor` (existe) |
| Fuelle | Plataforma que aparece y desaparece con ritmo | `PlataformaIntermitente` (existe) |
| Lanzallamas | Chorro desde la pared o el piso | `Flamethrower` (existe) |
| Brasa | Roca incandescente que cae del techo | `Estalactita` (existe) |
| Magma rodante | Roca rodante por una pendiente | `RocaRodante` (existe) |
| Balsa | Roca que se mueve sobre un río de lava | `MovingPlatform` (existe) |
| Placa + relevo | Pisás algo y se dispara algo en otro lado | `PlacaDePresion` + `RelevoTrampa` (existen) |
| **Géiser de vapor** *(nuevo)* | Respiradero que burbujea, avisa y te **lanza hacia arriba**: es transporte, no trampa. Ritmo fijo | nuevo, de tiempo |
| **Marea de lava** *(nuevo)* | La lava sube y baja con ciclo y aviso. Modo **fuga**: sube sin parar cuando se dispara. Modo **esclusa**: una palanca la baja para siempre | nuevo, de tiempo y disparo |
| **Cortina falsa** *(nuevo)* | Cascada de lava igual a las otras que se atraviesa. Esconde pasajes | `LavaFall` sin daño |
| **Paso de brasas** *(nuevo)* | Plataformas **invisibles** sobre la lava; las brasas que caen se apoyan en ellas y las delatan un instante | nuevo |
| **Piso agrietado** *(nuevo)* | Solo se rompe con el **golpe en picada** (habilidad todavía sin repartir) | nuevo, cerradura |

### Mapa

```
                       (muro cargado en la arena de la araña)
                                     │
                              L00 CAÍDA (pozo largo)
                                     │
   L19 Bóveda ◄─ piso agrietado ─ L01 FONDO ─► L02 ESCORIAS ─► L03 CHISPAS ─► L04 GÉISER
   (picada)                       ▲   ▲                                          │
                       ascensor ──┘   └── atajo (cortina falsa) ─────┐           ▼
   L09 CORTINA ◄─ L08 ESCLUSA ◄─ L07 CÁMARA ◄─ L06 MAREA ◄──────── L05 FORJA (hub, hoguera)
                    │ palanca baja                                     │   └─► L10 RÍO ─► L11 COSTRAS ─► L12 PENDIENTE ─► L13 FUELLES
                    ▼ la lava de L05                                   │       (dash)                                       │   │ (Sombra → L20)
             L05 abajo ─► L14 POZO DEL FUNDIDOR ─► L15 ASCENSO (fuga) ─► L16 GÉISERES ◄── bajada de una vía ───────────────────┘
                                                                              │
                                                    L05 ◄─ atajo ─ L17 ANTESALA (hoguera) ─► L18 PUENTE QUEBRADO ─► L21 ARENA
```

### Salas

| # | Sala | Forma | Qué enseña o pide, y por qué |
|---|---|---|---|
| 00 | Caída | pozo vertical largo | La puerta del cargado da al vacío. Caída larga partida por repisas cada ~320 px (la cámara no muestra más). **Punto de no retorno** hasta encender el ascensor de L01 |
| 01 | Fondo | sala ancha de 2 pisos | Primer contacto con la **poza de lava**, sin enemigos. Se ve el **piso agrietado** y, arriba, el **ascensor** apagado al pie de la Caída |
| 02 | Escorias | horizontal | **Enseña la escoria** sola |
| 03 | Chispas | horizontal de 2 alturas | **Enseña la chispa** y la **combina** con escorias: esperar en la losa mientras se hunde a que pase la chispa |
| 04 | Géiser | pozo hacia abajo y subida | **Enseña el géiser**: para bajar al hub primero hay que subir. Uno solo, después dos en cadena |
| 05 | Forja | hub de 3 pisos | **Hoguera.** Palanca que **enciende el ascensor de L01** (atajo 1). Salidas oeste y este. **Abajo, un lago de lava** que tapa una puerta: se ve desde el principio y se abre con la esclusa de L08 |
| 06 | Marea | sala de 2 alturas | **Enseña la marea** en ciclo: en bajamar se abre un camino bajo con un cofre chico |
| 07 | Cámara de la marea | caverna alta | **Combina** marea y géiseres: con la lava alta los géiseres no funcionan. **Chimenea lisa** que solo se trepa con **trepar paredes** |
| 08 | Esclusa | sala-máquina | Una **placa** dispara un **relevo** de lanzallamas mientras cruzás. Al fondo, la **palanca de la esclusa**: baja la lava de L05 para siempre |
| 09 | Cortina | secreto | **Cortina falsa** → **paso de brasas** (plataformas invisibles) hacia un cofre grande y la **cortina de vuelta a L01** (atajo 2) |
| 10 | Río | horizontal larga | **Balsas** sobre el río, lanzallamas en el techo bajo. Cofre al otro lado de un hueco de 400 px: **dash en el aire** |
| 11 | Costras | vertical hacia arriba | **Costras** que se quiebran + **brasas** que caen: subir sin quedarse quieto |
| 12 | Pendiente | diagonal larga | **Magma rodante** por una rampa 2:1 con refugios a 150 px; chispas en los huecos |
| 13 | Fuelles | sala de ritmo | **Fuelles** en secuencia con **géiseres**. **Placa de Sombra** → L20. Bajada de una vía a L16 |
| 14 | Pozo del fundidor | vertical hacia abajo | Se abre con la esclusa. **Lanzallamas** alternados en las paredes. **Hoguera** abajo |
| 15 | Ascenso | fuga vertical | **Contratiempo:** una placa dispara la **marea en modo fuga**. Piezas conocidas, ahora con apuro. **La única lava que mata de una** |
| 16 | Géiseres | caverna | **Retuerce** el géiser: cadenas desfasadas, chispas cruzando el chorro, relevo de brasas. Llega la bajada de L13: **las ramas se tocan** |
| 17 | Antesala | santuario | **Hoguera.** Puerta de una vía: **atajo a la Forja** (atajo 3) |
| 18 | Puente quebrado | horizontal final | Examen: todo junto, nada nuevo |
| 19 | Bóveda | secreto | Bajo el piso agrietado de L01 (**golpe en picada**). Premio grande |
| 20 | Cámara de sombra | secreto | Tras la placa de L13 (**Sombra**). Puzzle de cuerpo y clon con la marea |
| 21 | Arena | arena | Lago de lava con islas de escoria y géiseres. **Jefe pendiente** (se diseña con el autor) |

### Cerraduras y vuelta atrás

| Cerradura | Dónde se ve | Llave | Premio |
|---|---|---|---|
| Piso agrietado | L01, lo primero al llegar | Golpe en picada | L19 Bóveda |
| Chimenea lisa | L07 | Trepar paredes | Repisa con cofre y vista a la Forja |
| Hueco de 400 px | L10 | Dash en el aire | Cofre |
| Placa de sombra | L13 | Sombra | L20 |
| Lago de la Forja | L05, desde el principio | Palanca de L08 (misma zona) | Tramo de abajo L14-18 |

**Atajos a la hoguera:** L05 → ascensor de L01; L09 → cortina a L01; L17 → puerta a L05.
**Mundo continuo:** las ramas oeste y este se tocan por abajo (L13 → L16); se vuelve a la Cueva por el ascensor de L01.

### Las Lavas v2 (2026-11-25, en construcción)

**La v1 se descartó** (las 21 salas están en `Mapas/Lavas_v1_descartada/`): el autor la encontró **repetitiva, aburrida, demasiado fácil y lineal**. Eran casi todas "orilla → pilares sobre lava → orilla" con una pieza distinta en el medio, cerraduras explicadas con carteles y ninguna sala jugada antes de entregar.

**Cambio de método:** tandas de 3-4 salas, cada una con **un momento propio** (no "la mecánica del día"), varios pisos y salidas, sin carteles, y un **piloto** que maneja al jugador real y prueba cada salto obligatorio antes de entregar. Enemigos: melee y arqueros **de ejemplo** (se cambian después).

**Estructura nueva:** la **Forja** es un hub con **tres ramas en cualquier orden**; cada una guarda un **crisol** (rojo, ámbar, negro) y la arena se abre con los tres sellos (`EnergyBarrier` con llave). Cada rama vuelve a la Forja por un atajo propio.

**Tanda 1 (hecha):** `Lavas_Forja`, `Lavas_Crisol`, `Lavas_Torre`, `Lavas_BovedaCrisol` (rama del crisol rojo). La Caída (`Lavas00_Caida`) llega a la Forja.

| Sala | Momento | Rutas |
|---|---|---|
| Forja | Hub de 3 pisos. Abajo escorias y costras sobre la lava; el **géiser de la isla** te sube al piso de la forja (hoguera). Pasillo este con los **3 sellos** a la arena, a la vista desde el principio. Balcón oeste = llegada del atajo; balcón este (géiser) = rama de los Fuelles (pendiente) | 3 salidas + 2 pendientes |
| El Crisol que vuelca | Un **caldero gigante se inclina** y una **ola de lava** barre la calzada de punta a punta (`OlaDeLava`). Refugios a 150 px. Bandido en la calzada y arquero arriba | Abajo (calzada, con olas) o arriba (géiser del hueco + costras, cofre): las dos llegan a pisos distintos de la Torre |
| La Torre que se derrumba | La placa del pie **derrumba las costras de abajo hacia arriba** detrás tuyo (`DerrumbeEnCadena`). Rellano con bandido, escoria, géiser a la cima con arquero | Entrada por abajo (desde la calzada) o por el rellano (desde la ruta alta) |
| Bóveda del Crisol | **Marea** bajo el camino (pilares altos, escoria que se hunde), altar con 2 bandidos y arquero en la atalaya; cofre con el **crisol rojo**. Palanca → **puerta al balcón oeste de la Forja** (atajo) | Vuelta por el atajo |

**Verificado sin pantalla:** 17 llegadas paradas; el piloto pasó **31 de 32 saltos** del camino (el que falló pasa aislado: está justo); la ola lastima en la calzada (100 → 70) y no en el refugio; el derrumbe cae en orden cada ~0,9 s y las costras vuelven a los 4 s. **Falta jugarla.**

**Retoque con las lecciones de §6e (2026-11-25):**
- **Forja:** el **crisol colgado se ve desde la orilla este** (adelanto de la rama; no vuelca). Un **cofre chico de miga** en esa orilla tira hacia la rama. **Secreto:** una de las cascadas de la pared oeste es falsa (`CortinaFalsa`) y tapa un nicho con cofre de 450; se llega dejándose caer desde el piso de la forja hacia la izquierda (la repisa que asoma es la pista).
- **Crisol:** **presentación segura**: la primera ola sale cuando estás detrás del caldero y hay un refugio pegado a la entrada (`Refugio0`). **Secreto:** desde la repisa alta del arquero (U4), un **paso de brasas invisible** sube a un nicho en el techo con cofre de 450.
- **Torre:** **miga** en T1 (cofre chico) que tira hacia arriba; T3 bajó a -1620 para darle margen al salto desde la escoria.
- **Bóveda:** **cerradura de habilidad futura**: un **piso agrietado** en el altar (golpe en picada) tapa un pozo con cofre de 700; un **géiser** con ritmo te saca (un viento no servía: no te dejaba bajar al cofre).
- **Verificado sin pantalla:** el piloto pasó **36 de 36** saltos (los 3 secretos y el refugio nuevo incluidos), 17 llegadas paradas, y el pozo de la bóveda: caés al cofre y el géiser te deja en la atalaya.
- **Ojo:** Godot volvió a guardar 11 salas de la v1 en `Mapas/Lavas/` porque seguían abiertas en pestañas; se movieron a `Lavas_v1_descartada/reaparecidas/`. Cerrar esas pestañas.

## 6e. Aprendido de videos de diseño (2026-11-25, pedido del autor)

Vistos completos (transcripción): **"Super Mario 3D World's 4 Step Level Design"** (GMTK), **"Why You (Probably) Didn't Get Lost in Metroid Dread"** (Boss Keys) y **"The World Design of Hollow Knight"** (Boss Keys). La charla de Celeste (GDC) ya está leída: ver §6r. Pendiente por bloqueo de YouTube: "Ten Principles for Good Level Design" (GDC).

**1. Cada sala, una historia en 4 tiempos (Mario 3D World, kishōtenketsu).**
- **Presentación segura:** la idea nueva aparece donde fallar no castiga (en Mario, caés a un piso de abajo y no perdés la vida).
- **Desarrollo:** la misma idea sin red.
- **Giro:** se combina con algo ya visto en la sala o antes (el enemigo del principio + la mecánica nueva), o se da vuelta.
- **Cierre:** un último momento de lucimiento.
- **Una idea por sala**, vista de principio a fin. Lo que falló en Mario Galaxy: salas que mezclan varios trucos sin darle tiempo a ninguno.
- **Lo opcional es un giro más difícil** (monedas verdes): el premio extra va donde la idea se lleva al límite.
- Las mecánicas ya aprendidas se pueden reusar más tarde sin volver a enseñarlas.

**2. Que no te pierdas sin carteles (Metroid Dread).**
- **Puntos de no retorno:** una caída, una puerta que se cierra detrás, un tobogán. Achican la zona explorable y bajan la carga de memoria.
- **La cerradura cerca de la llave**, en la misma zona; si está lejos, hay un atajo o un viaje rápido que la acerca.
- **Pocas cerraduras críticas por llave:** cuando conseguís algo, hay una sola puerta importante cerca. Las demás son opcionales.
- **Migas de pan:** premios chicos (cofres, mejoras, enemigos detrás de una pared, luces o bichos alrededor de la puerta correcta) que te llevan por el camino crítico.
- **Lenguaje visual:** las mismas luces o marcas indican siempre lo mismo. Los **hitos memorables** se recuerdan y llaman a volver.
- **El riesgo:** usarlo demasiado hace que el mundo se sienta un tour guiado (la crítica de Mark Brown a Dread).

**3. Un mundo que se abre (Hollow Knight).**
- **Lineal al principio, después se abre en abanico:** varias cosas para hacer a la vez, en cualquier orden. Así el jugador siempre encuentra algo importante vaya por donde vaya.
- **Dos o más caminos a cada lugar importante**, y dos o más **cerraduras críticas** por llave: duplica las chances de avanzar.
- **Cada zona se reconoce:** color propio, juego propio (vertical o en largo) y enemigos propios.
- **Una sala de adelanto:** una sala con la identidad de la próxima zona (hojas, cristales) la deja grabada como "lugar a donde volver".
- **Un personaje que tira de vos** (Hornet), y carteles dentro del mundo en vez de marcadores.
- **Atajos que se abren desde el otro lado:** la primera vez das toda la vuelta con el desafío completo; después, una puerta o un ascensor te ahorran repetirlo.
- **Contenido escondido de verdad:** jefes y premios opcionales que muchos no ven. Hace el mundo vivo.
- **Cerraduras blandas:** un camino que existe pero se evita por dificultad o costo.
- **Saltarse cosas a propósito:** dejar trucos que permitan pasar sin la habilidad. Es parte del gusto de explorar.

**Cómo lo aplico a Las Lavas desde la tanda 2:**
- Cada sala se escribe primero con sus **4 tiempos** (presentación segura, desarrollo, giro, cierre) y una sola idea central.
- Cada rama se **adelanta desde la Forja**: se ve el resplandor del crisol, se oye el fuelle.
- Cada crisol tiene **dos caminos** de llegada.
- **Migas de pan** hacia la ruta crítica y **un secreto de verdad** por rama.
- Un **punto de no retorno** al entrar a cada rama, y un **atajo** que la cierra al salir.
## 6f. Aprendido mirando Afterimage (2026-12-08, pedido del autor)

Mirado: gameplay completo sin comentarios (Kryogen, 5 h 42 min), un cuadro cada 5 minutos (68 cuadros) recorriendo todas las zonas. Lo que se repite en todas:

**1. Cuatro planos, cada uno con su trabajo.**
- **Fondo lejano:** neblinoso, poco contraste, casi de un solo color por zona. Puede tener formas grandes (montañas, un castillo, árboles gigantes), pero siempre lejos, desdibujadas por la niebla y sin detalle a escala del personaje.
- **Fondo de escenario:** muros, arcos de piedra, columnas o raíces detrás de donde se juega, más oscuros y apagados que las plataformas. Es lo que dice "estás en una catedral, en un bosque, en una mina".
- **Plano de juego:** las plataformas son lo más nítido y contrastado de la pantalla. Se leen al instante como "acá se pisa".
- **Primer plano:** siluetas casi negras (follaje, un tronco, rocas, lianas) en los bordes y las esquinas de arriba, pocas. A veces una sola silueta grande cruza la pantalla, pero no tapa el camino.

**2. Las plataformas son piezas, no grilla.**
- Cada plataforma es un objeto dibujado: un tronco colgado de sogas, un andamio, una losa con musgo, una viga. Grosores distintos, bordes irregulares.
- **El detalle va en el borde, no en el relleno:** la cara de arriba lleva pasto, musgo o tablas; de abajo cuelgan raíces, lianas o estalactitas. El interior de la roca y de los muros es plano y oscuro, casi sin textura.
- Por eso no se ve la grilla. En nuestra mina el tileset repite el mismo bloque de 32 px con detalle en todo el relleno, y eso es lo que delata los tiles.

**3. Una luz y un color por zona.**
- Otoño naranja, bosque de hongos violeta, selva verde, catedral dorada, ruinas azules. La identidad de la zona la da el color y la luz, más que los objetos.
- El contraste entre fondo y juego es de valor: el fondo más claro y lavado (o más oscuro y plano), y las plataformas en el medio, con su borde marcado.

**4. Cosas de diseño de nivel que se ven en los cuadros.**
- Techos que sobresalen y voladizos con cosas colgando: dan forma a la sala sin cerrarla.
- Lianas y sogas trepables a la vista, y peligros que se leen de lejos (espinas con brillo naranja).
- Salas largas en horizontal con varios pisos, conectadas por pozos verticales. El mapa se ve como pasillos apilados, no como cajas sueltas.

**Cómo lo aplico a la mina:**
- Rocas: detalle solo en un borde de uno o dos tiles; el relleno, casi negro y liso. Así la grilla desaparece sin tapar nada con piezas encima.
- Bordes de plataformas: tapa de arriba (tablas, grava) y colgante de abajo (estalactitas, sogas, raíces) como piezas propias del borde, no losas macizas.
- Primer plano: siluetas negras sólo en esquinas y bordes de pantalla, una o dos por sala.
- Fondo lejano: el que ya está (roca y niebla); el de escenario (vigas, muros de mina) va aparte, más oscuro que el juego.

**5. La forma de las salas, medida (2026-12-08, segunda pasada).** Medí en "alturas de personaje" sobre clips y el mapa del juego. Solo el diseño de las salas; la velocidad no importa.
- **3-4 pisos caminables por pantalla**, separados entre 1,2 y 2 alturas.
- **6-10 superficies por pantalla** (piso, cornisa, tablón, viga).
- **El piso cambia de altura cada 3-6 alturas** de recorrido. Ningún tramo plano pasa de ~1 pantalla, salvo las arenas.
- **Techos de pasillo de 2-4 alturas**: el techo también tiene forma (bajadas, voladizos), no es una línea recta.
- **Las salas son túneles excavados en roca maciza**, no cajas vacías con plataformas adentro. Los patrones que se repiten son pasillos paralelos unidos en los extremos (bucle), bolsillos laterales con premio y pozos que unen los pisos.

**Traducido a nuestras medidas** (jugador 32×64 = 1 altura, salto ~90 px, doble salto ~183 px, pantalla 768×432 con zoom 1,5):

| Regla | Valor |
|---|---|
| Pisos distintos por pantalla | 3 o más |
| Superficies por pantalla | 6 o más |
| Escalón entre pisos vecinos | 32-96 px (hasta 75 px es salto limpio; 2 celdas) |
| Cambio de altura del piso | cada 200-380 px |
| Tramo plano máximo | 640 px (las arenas aparte) |
| Techo de pasillo | 3-5 alturas |
| Por sala | un camino alto y uno bajo que se juntan en los extremos, o un pozo con pisos a los costados |

**Diagnóstico de la Mina vieja con estas reglas:** Mina01 y Mina02 cumplen (3,4-3,6 pisos y 6-7 superficies por pantalla). Mina03, 04 y 09 son cajas vacías. Mina11 tiene un plano de 40 alturas y Mina05 uno de 33.

## 6g. Zona: La Mina nueva (greybox, 2026-12-08)

La Quebrada queda **sin usar** (no se borra) y la prioridad pasa a la mina. En vez de remendar la Mina vieja, se diseña una **nueva desde cero con las reglas de §6f.5**, en una carpeta aparte: `scenes/world/Mapas/MinaNueva/`. La Mina vieja (`Mapas/Mina/`) queda igual, sin usar y sin borrar.

**Cómo se hacen:** cada sala se dibuja en una grilla de celdas de 32 px (roca, aire, tablón, rampa 2:1) con un script que la exporta a `.tscn`: bloques de `Colisiones` unidos en rectángulos, rampas como `CollisionPolygon2D`, tablones en `PlataformasOneWay`, un borde claro de 4 px arriba de cada roca pisable (el detalle va en el borde) y el relleno oscuro. Antes de exportar, otro script dibuja la sala, cuenta pisos y superficies por pantalla, busca tramos planos largos y prueba con saltos aproximados que se llegue a cada salida, cofre y palanca, con la reja cerrada y con el derrumbe antes y después. En headless se cargan las 4 y se prueban todas las llegadas.

**Lote 1 (4 salas), un bucle con atajo a la hoguera:**

| Sala | Forma | Qué tiene |
|---|---|---|
| `MinaN01_Bocamina` | dos rutas paralelas | Ruta alta de madera con dos puentes (uno con tablón podrido) y ruta baja de roca; se juntan al este. Un cofre se ve desde el puente y se agarra por abajo; otro pide doble salto (cerradura para volver). |
| `MinaN02_Malacate` | pozo vertical (hub) | Hoguera arriba. Se baja por cornisas alternadas, demasiado altas para volver a subir. Reja con la palanca del lado de atrás. El malacate (ascensor) con palancas de llamada es el atajo de vuelta desde el fondo. |
| `MinaN03_Andamios` | caverna con andamios | Andamios de 3 pisos con un bandido en cada uno. Tirar el derrumbe del techo deja los escombros como único escalón a la salida de arriba. Un muro cargado esconde un cofre. |
| `MinaN04_DobleGaleria` | dos túneles paralelos | Túnel bajo con domo de grisú y túnel alto, unidos por escaleras en los extremos. El túnel alto sale del lado de la palanca de la reja de N02: abrirla es el atajo a la hoguera. Cornisa con un tablón de escalón hacia la N05 (lote 2, §6i). |

**Recorrido:** N01 → N02 (bajada sin vuelta) → N03 → derrumbe → N04 túnel bajo → escalera → túnel alto → reja de N02 abierta, de vuelta a la hoguera. Resultado medido: 2,6-5,8 pisos por pantalla y planos de 448-576 px como máximo.

**Sin probar a mano:** saltos justos, tablón podrido, derrumbe y malacate. Al bajar de N04 a N03 por la escalera el jugador no aparece agarrado: cae ~230 px a la cornisa (queda parado bien). Sin tileset ni decoración todavía. Imagen del lote: `Diseno/MinaNueva_lote1.png`.

**Trampas nuevas:** se pueden diseñar con arte de PixelLab, pero solo si una sala pide algo que el kit de `Rehusables` no hace. Para la mina ya hay grisú, derrumbe, vagoneta suelta, emboscada de vagoneta, estalactita, géiser de vapor, piso agrietado, poza de ácido y andamio de mina.

## 6h. Las tres llaves antes de la araña (greybox, 2026-12-08)

Las salas de las llaves del sello (las que abren la compuerta de candados de la Cueva7 hacia la `SpiderBossArena`) se rehicieron con el mismo generador y las mismas reglas que la Mina nueva (§6f.5, §6g). Antes eran: Cueva8 y Cueva9, escaleras en diagonal flotando en el vacío; Cueva10, una caja casi vacía con un plano de 2816 px. Ahora cada llave es un recorrido de **2 salas** en `scenes/world/Mapas/Cueva1/Llaves/`. Las Cueva8, 9 y 10 viejas quedan sin usar, sin borrar.

**El cubo (`BloqueFurioso`) es la trampa de la zona.** Te mira en línea recta, junta bronca y se lanza hasta chocar con una pared; quieto es sólido. Se usa de cuatro maneras:
- **Barre pasillos** (modo lateral) en túneles bajos que no se pueden saltar: te escondés en **trincheras** de 2 celdas en el piso y el cubo pasa por arriba. Un escalón o un escombro en el pasillo lo frena.
- **Cae del techo** (modo vertical) sobre tablones, pilares y el altar de la llave: cruzás debajo sin frenar.
- **Cruza una chimenea** (lateral, flotando) a la altura de las cornisas: hay que esperar a que pase.
- **Cuida un altar** (bidireccional y multidireccional) junto a la llave violeta.

| Llave | Sala | Forma | Qué tiene |
|---|---|---|---|
| Roja (oeste) | `LlaveRoja1_Galeria` | dos pasillos y un túnel de atajo | Pasillo bajo barrido por un cubo, con trincheras; pasillo alto con bandido como otro camino; hoguera en la entrada. Abajo, el túnel de atajo que viene de la grieta de la R2, con su propio cubo y una reja con la palanca del lado de la grieta, que vuelve por escalera a la entrada. **Opcional (cargado):** muro en la grieta con un cofre. |
| | `LlaveRoja2_Pozo` | pozo alto | Subida hacia el oeste por piezas distintas (montículo, roca, tablón, pilar, tablón) con 2 cubos que caen del techo y uno que barre el piso. La llave está en la repisa de arriba; de ahí la grieta baja al túnel de atajo de la R1. **Opcional (Sombra):** placa en la hondonada que abre una reja hacia una bóveda bajo la entrada. |
| Verde (este) | `LlaveVerde1_Campamento` | caverna con pasarelas | Campamento bandido: la hondonada con fogata y un cubo que la barre, pasarelas de tablones arriba con un cubo que cae en el hueco, y la trepada por la pared este hasta el pasillo a la chimenea. |
| | `LlaveVerde2_Chimenea` | chimenea de una pantalla | 16 cornisas alternadas con 3 cubos que cruzan la chimenea. La llave está arriba y la salida va al Árbol 2_7. **Opcional (cargado):** bolsillo con cofre en la pared oeste. |
| Violeta (arriba) | `LlaveVioleta1_Cubos` | zigzag de 3 pasillos | Pasillo bajo y medio barridos por cubos (con trincheras); el de arriba con 2 cubos en nichos del techo. Hoguera en la llegada y un pozo de vuelta a la Cueva7. |
| | `LlaveVioleta2_Raices` | pasarela sobre caverna | Llave en un altar con un cubo que cae encima, uno que barre el piso y otro multidireccional. Trepada al este hacia el Árbol, que también entra por acá. **Opcional (Sombra y después cargado):** la placa abre una reja, detrás hay un muro cargado y después la bóveda. |

**Conexiones cambiadas:** en `InteriorCueva7.tscn`, `HaciaRoja`, `HaciaVerde` y `HaciaVioleta` apuntan a las salas nuevas. En `InteriorArbolBosqueLobos2_7.tscn`, `LevelTransition3` entra a `LlaveVioleta2_Raices`. Las vueltas a la Cueva7 usan los mismos puntos de llegada que antes.

**Probado:** recorrido con el verificador (también con la reja abierta) y las 23 llegadas en headless. **Sin probar a mano:** el tiempo de los cubos contra las trincheras y las cornisas, y si la Sombra llega bien a las placas. La vuelta del campamento a la Cueva7 cae en (1440, −40), el mismo punto que usaba la Cueva9, y ahí el jugador no queda apoyado en el piso: hay que revisarlo. Las llaves son apilables y se recuerdan por ruta del nodo, así que una partida que ya agarró una llave en las salas viejas la puede volver a encontrar. Imagen: `Diseno/SalasLlaves_lote1.png`.

## 6i. La Mina nueva, lote 2: las vagonetas (greybox, 2026-12-09)

En Afterimage no hay vagonetas, así que de ahí sale solo la forma de las salas (§6f.5). La idea propia: **la vagoneta es una herramienta dentro de la sala, no un viaje largo y lineal** como el de la Mina vieja. Cada sala la usa para una cosa distinta: cruzar, elegir piso, abrir paso o volver. Nunca vienen vagonetas sueltas de frente mientras viajás (el autor las rechazó en el viaje viejo).

| Sala | La vagoneta como... | Qué tiene |
|---|---|---|
| `MinaN05_Cocheras` | puente y cambio de vía (hub) | Hoguera. Lago de ácido que a pie no se cruza. La palanca de cambio de vía elige: rama alta (pasa bajo un tablón con cofre) o rama baja (te tirás del carro a una cornisa con otro cofre; sin escalera: se sale por 6 piedras sobre el ácido hacia la orilla este, y la cornisa queda 192 px sobre la primera piedra, así que no se vuelve ni con doble salto — cambio del autor 2026-12-10). Las dos llegan a la estación este: vía muerta por arriba, escalera a la Rampa por abajo. Carro en **lanzadera** (`MineCart.Lanzadera`, 2026-12-10, también en N07 y N08): vacío va y viene solo entre las estaciones, espera 3 s en cada una y no se va si el jugador está cerca; ya no hay palancas de llamada. La palanca de cambio de vía va teñida de naranja para distinguirla (falta un sprite propio). Arquero bandido con flechas rápidas (650 px/s) en el tablón del cofre. Murciélagos que salen delante del carro. |
| `MinaN06_Rampa` | ariete | Galería llena de grisú tapada por escombro, con dos bandidos. Se sube por la caverna oeste (escalones, escalera, tablones) hasta el muelle de mineral; la palanca de freno suelta una vagoneta por la rampa: choca en el gas, explota y se lleva el tapón. Detrás, un pozo baja a la N08. La vagoneta se ve desde arriba antes de soltarla. |
| `MinaN07_ViaMuerta` | plataforma | Viaje corto sobre ácido. Bandidos que caen sobre el carro en la subida lenta. En la cima pasa bajo un tablón: hay que saltar del carro ahí para llegar al pasillo alto que sigue (`ConexionPendiente_MinaN09`). Si te quedás, la vía termina en una estación sin salida con un cofre. |
| `MinaN08_ViaDeVuelta` | atajo | Se entra desde el pozo de la N06. La vagoneta sube hacia el oeste sobre una zanja de ácido (murciélagos y un bandido en el camino) hasta una estación con cofre, y de ahí sale a una cornisa alta nueva de la N02: se baja del lado de la palanca de la reja, al lado de la hoguera. Cierra el bucle grande. |

**Recorrido:** N04 → N05 (hoguera) → rama baja → escalera → N06 → vagoneta contra el grisú → pozo → N08 → vagoneta de vuelta → N02. La N07 sale de la estación alta de la N05 y queda abierta hacia la N09.

**Cambios en salas del lote 1:** la N04 cambia su conexión pendiente por la salida a la N05; la N02 suma la cornisa alta del este (llegada de la N08, se baja y no se vuelve a subir). La N03 no se tocó (tiene ediciones del autor).

**Probado:** el verificador cuenta el viaje en vagoneta como camino de ida y vuelta por la vía, y el tapón de la N06 roto o no; las 24 llegadas en headless; soltar la vagoneta de la N06 rompe el tapón. **Sin probar a mano:** el cambio de vía en marcha, saltar del carro bajo el tablón de la N07, el momento de las emboscadas y si la explosión lastima de más a quien esté arriba. Las salas de vagoneta tienen menos pisos por pantalla (1-1,5) porque son abismos que se cruzan en el carro; el muelle y las estaciones cargan las alturas. Imagen: `Diseno/MinaNueva_lote2.png`.

## 6j. Arte de sala con las cuatro capas de Afterimage (2026-12-09, MinaN01)

Primera sala de la Mina nueva vestida entera siguiendo §6f.1-2: `MinaN01_Bocamina` instancia `MinaN01_Bocamina_Arte.tscn` y oculta su greybox (`Visible`, que queda como guía). Imagen: `Diseno/MinaN01_Arte.png`.

| Capa | Qué es | Nodo en el Arte |
|---|---|---|
| Fondo lejano | `FondoLejanoBase` más claro (modulate 0,85): el fondo lavado contrasta con la roca negra | `FondoMina` de la sala |
| Fondo de escenario | marcos de mina (2 `PuntalMadera` + `VigaMadera`) oscurecidos, uno cada ~450 px de piso | `Escenario` (z −15) |
| Juego | relleno liso casi negro + bordes repetidos: `BordeSuelo` (grava), `BordePared` (filo), `BordeTecho` (estalactitas); tablones con sogas | `Roca`, `Tablones` |
| Luces | `FarolPared` de a pares en los marcos, con PointLight2D cálida | `Luces` |
| Primer plano | `SiluetaTecho` a 0,6, pegada a la pared en la punta de un techo, solo si deja ≥ 80 px libres sobre el piso | `PrimerPlano` (z 20) |

**Herramientas** (`tools/arte/`):
- `vestir_sala.py <sala.tscn> <arte.tscn>` lee las colisiones (bloques de 32 px y rampas) y genera el Arte. `unir_contornos.gd` (Godot, `Geometry2D.merge_polygons`) une todo en contornos. Cada esquina se redondea con un arco de radio 14 (variable `RADIO`), y el relleno sale como una imagen lisa con esa misma forma (`MinaBordes/Rellenos/Relleno_<sala>.png`). Los bordes son `Line2D` continuos que siguen la curva y cambian de textura según hacia dónde mira la superficie: suelo hasta 55° de la vertical, techo, y pared en el medio. Los tramos de menos de 20 px toman el tipo del vecino. **Regenerar pisa el Arte entero**: los retoques a mano van en la sala, no en el Arte, o se regenera solo antes de retocar.
- **Una sola paleta en todo el borde.** La pared había salido gris azulada y "desentona" (el autor) al lado del piso y el techo marrones. `BordePared` se repintó con los tonos del labio del techo; el azul original quedó en `Referencias/PixelLab/ArteMinaN01/pared_2.png`. Al pedir piezas nuevas, pasar como estilo la pieza vecina ya aprobada, no el tileset viejo.
- 2026-12-09 (2): la pared repintada seguía "distinta": se pidió una pared nueva a PixelLab con las tiras aprobadas como estilo (`pared2_1`). Las "manchas negras" eran el relleno asomando entre las piedras del labio; el relleno ahora se achica 5 px hacia adentro (`ACHIQUE`). Siluetas colgantes desactivadas por pedido del autor (`SILUETAS=1` las vuelve a poner). Los marcos de madera le gustaron.
- Las siluetas de primer plano van solo donde hay pared bajando desde el techo, metidas 8 px en la roca, porque su lado recto no puede quedar en el aire.
- Primera versión con esquinas en ángulo recto: el autor marcó que "no tiene las curvas de los bordes". Desde entonces, contorno redondeado (2026-12-09).
- `render_sala.gd`: `godot --path . --script tools/arte/render_sala.gd -- <res://sala.tscn> <carpeta> auto [res://arte.tscn]` abre el juego en una ventana propia, recorre la sala con la cámara a zoom 1,5 y guarda un PNG por toma. Con esto veo lo que armo, sin mirar la pantalla del autor. `montar_tomas.py <carpeta> <salida.png>` arma la hoja.
- Texturas nuevas de PixelLab, originales en `Referencias/PixelLab/ArteMinaN01/`. Los bordes se espejan (pieza + pieza volteada) para repetirse sin costura, y el relleno se unificó en #191c22.

**Sin probar a mano.** Falta ver si los marcos repetidos cansan, si las siluetas molestan al pasar y si el tablón podrido (que dibuja su propio relleno) desentona con los tablones nuevos.

## 6k. La Mina nueva, lote 3: norias, contrapesos y los dos jefes (2026-12-09)

Seis salas que siguen a la N07 y terminan en la entrada de mina de **BosqueLobos6**, camino a Ullatorp. Generador: `tools/salas/salas_lote3.py`, con `SALAS_MOD=salas_lote3` para `exportar.py` y `verificar.py`.

- **Recorrido:** N07 (salida alta) → **N09 Noria** → **N10 Capataz** (minijefe) → **N11 Contrapesos** → **N12 Antesala** (hoguera) → **N13 Jefe** → **N14 Montacargas** → BosqueLobos6.
- **Conexiones existentes tocadas a mano** (con backup y diff):
  - N07: el marcador `ConexionPendiente_MinaN09` ahora es la transición `HaciaNoria`.
  - BosqueLobos6: `HaciaMina01` apunta a N14 arriba, en vez de a la Mina vieja.
- **Trampas nuevas:**
  - `Cangilones` (`scripts/world/Cangilones.cs`): una cadena de baldes en bucle, vertical u horizontal. Solo se puede pisar el lado de carga, y el balde se inclina antes de volcar al llegar a la rueda (`AvisoVuelco`).
  - `Contrapeso` (`scripts/world/Contrapeso.cs`): dos plataformas colgadas de la misma soga. Si te parás en una, se hunde y la otra sube; si te bajás, vuelven al equilibrio.
  - Las dos llevan arte de PixelLab en `assets/sprites/deco/MinaKit/Trampas/`.
- **Cada sala en 4 tiempos:**
  - **N09:** el balde sube sobre piso firme. La noria horizontal cruza el ácido y vuelca al final. La vuelta es otra noria, más abajo, hacia el oeste. La noria alta va con murciélagos. Arriba, la hoguera.
  - **N11:** primer par de contrapesos sobre un foso seco, con escalera para volver. Después, dos pares sobre el ácido. Un bandido de bombas te apura desde una repisa.
- **Jefes de relleno:**
  - **N10:** minijefe `Boss.tscn`, id `minan10_capataz`, con tres nieblas.
  - **N13:** `LargeSkullBoss`, id `minan13_jefe`, con dos nieblas y PuntoAlathea en la atalaya.
  - Se cambian cuando estén los jefes de verdad.
- **Backtracking con doble salto:** el doble salto llega en Ullatorp, después de la mina. Cada sala tiene una cornisa a 5 filas que se ve antes de poder alcanzarla:
  - repisa sobre el ácido en N09;
  - repisa sobre el andamio en N10;
  - repisa sobre el lago en N11;
  - chimenea a la bóveda con cofre grande en N12;
  - repisa al pie del pozo en N14.
- **Salas secretas:** son tres, cada una detrás de una pared rajada que se rompe de un golpe (`SecretWall`, persistente por partida). Cada una tiene su razón en el recorrido:
  - **N09:** en el escalón donde subís a la noria de vuelta, la pared de al lado esconde un cuarto con cofre.
  - **N11:** al fondo del foso seco, donde caés si fallás el primer contrapeso, junto a la escalera; hay un cuarto debajo de la llegada.
  - **N12:** el túnel del atajo sigue de largo después de la escalera y muere en la grieta, que da a un depósito.
  - **La pista:** una grieta y piedritas al pie de la pared.
  - **Cómo se dibuja:** el arte de la sala dibuja el cuarto abierto, y encima va `ArteSecreto` (roca pintada, cara de pared y grieta), que se desvanece al romper el muro. Para eso `SecretWall` tiene ahora `OverlayArte`, además de `OverlayLayer`.
  - **Regla:** el cuarto tiene que quedar a 2 celdas de cualquier otro aire, porque la tapa crece un bloque para cubrir los bordes del cuarto.
  - Hoja de revisión: `Diseno/MinaSecretos_lote3.png`.
- **Atajo:** en N12 hay un túnel bajo con una reja que se abre desde la Antesala y vuelve a la arena del capataz, así no repetís los contrapesos.
- **Verificación:**
  - `verificar.py` sin doble salto: todo el camino principal es alcanzable y ningún cofre de doble salto lo es.
  - Con `DOBLE=1`: los cofres de doble salto son alcanzables.
  - Pruebas headless: `tools/salas/probar_lote3.gd` (llegadas) y `probar_trampas_lote3.gd` (norias, contrapeso, jefes).
- **Arte:** vestidas con `vestir_sala.py`. Hojas en `Diseno/MinaN09..N14_Arte.png`.
- **Jefes de verdad (decidido por el autor, 2026-12-10; los ataques se diseñan otro día):**
  - **N10, el Capataz (primer jefe):** bandido grandulón, el triple de alto que Delfrad. Armadura completa, casco con pinchos, hombreras y un espadón enorme. Pelea junto a **un perro grande**. Habla poco.
  - **N13, el líder de los bandidos:** bandido samurái pelirrojo, con colita y katana.
  - **Pelea del Capataz (autor, 2026-12-11):** el grandulón es una referencia a Roberto de Sekiro, y el perro se llama **Roberto**. Hay **dos barras de vida**, una para el Capataz y otra para el perro. Con la armadura, al Capataz no se le puede bajar la vida, así que primero hay que matar al perro. Eso lo enfurece: **se saca la armadura** y arranca una segunda fase difícil. Esa fase toma como referencia a Bui, el de la armadura que pelea contra Hiei en Yu Yu Hakusho.
  - **Pelea del líder samurái (autor, 2026-12-11):** la primera fase copia mucho a **Eigong**, la jefa final de Nine Sols. La segunda fase es **bestial** y toma como referencia a **Kenshin**.
  - Arte hecho: diseños, idle/walk/run de los dos y del perro, salto del samurái, un golpe del Capataz y la cinemática (comer, levantarse, grito con explosión), en `assets/external/Chars/PixelLab/JefesMina/`. Falta: el Capataz sin armadura y todos los ataques.
  - **Implementado (2026-12-11):** `CapatazJefe.cs` y `RobertoPerro.cs`, con las escenas `Enemigos/Capataz.tscn` y `Roberto.tscn`, ya puestos en `MinaN10_Capataz`. Funciona la segunda barra (`IJefeConCompanero`). Con la armadura los golpes rebotan con chispas mientras Roberto vive; al morir el perro, el Capataz tiembla, la armadura sale volando y pasa a la fase 2 (más rápido y con golpes encadenados). Los ataques son **provisionales**: el Capataz solo tiene el golpe de arriba y Roberto un salto con mordida. Faltan: los ataques reales y los sonidos de manzana y ronquido.
  - **Fase 1, estalactitas (autor, 2026-12-11):** cada espadazo con armadura hace caer estalactitas del techo, que está fuera de la pantalla.
    - **Patrón en ciclo:** pares, impares (los huecos seguros se invierten) y una cascada de tres que arranca donde estás y se aleja del jefe.
    - **Aviso:** el polvillo que cae sobre cada punto, unas 1,2 s antes del impacto. El autor dijo que le alcanza; se descartó una sombra en el piso.
    - Nunca caen a menos de 110 px del Capataz. Le pegan a Roberto, así que atraerlo abajo de una vale, y se rompen contra los tablones, que sirven de techo.
    - **Arte:** PixelLab, con el techo de la mina como estilo (`MinaKit/Estalactita1-3.png`). `FallingStalactite` ahora acepta un `RockTexture` opcional.
  - **Roberto se entierra (idea del autor, 2026-12-11):** cada unos 7 s, si estás a más de 150 px y en el mismo piso, escarba y se mete bajo tierra.
    - **Bajo tierra:** no se le puede pegar. Un montículo de tierra te persigue por el piso.
    - **Último aviso:** abajo tuyo se frena, la tierra tiembla y saltan terrones durante 0,5 s.
    - **Salida:** sale de un salto con la boca abierta. Si te agarra, te sacude y te muerde hasta 5 veces (unos 5 de vida cada una, no se puede parar). Apretando ataque 6 veces te zafás y queda aturdido; si no, te revolea.
    - **Si falla:** queda expuesto 1,1 s, que es tu ventana para pegarle.
    - Rechazadas: el chiflido "agarralo", la manzana que lo cura y el perro como escudo vivo.
    - Arte: PixelLab (escarbar, salir y morder) en `PerroCapataz/`, armado con `tools/jefes/armar_capataz.py`.
  - **Iluminación de cueva (2026-12-11):** N10 tiene `Iluminacion/Oscuridad` (CanvasModulate 0.05,0.05,0.08, igual que Cueva1) y cuatro marcos de madera con farol y FlickerLight (x 480/880/1280/1640). Están en la sala, no en `_Arte` (que se regenera). El fondo pintado no se oscurece, igual que en Cueva1.
  - **Fase 2, set de ataques (idea del autor, 2026-12-11, "un puntapié de lo que se viene"):**
    - **Martillazo + rayos en acordeón** (`OlaRayos.cs`): cada golpe a dos manos agrieta el piso. Salen rayos blancos bajos (64 px, se saltan) cada 74 px hacia los dos lados, una pausa con la grieta latiendo, vuelven hacia él y cierran con un par a 58 px. Él queda con los puños clavados hasta que se cierra: esa es la ventana. Cada rayo pega una vez por ola, daño AttackPower×0,8. El martillazo ya no encadena el gancho.
    - **Meteorito**: salta y sale por arriba (sube solo el dibujo, así la cámara no lo sigue). Una marca blanca con un haz de luz y polvo del techo te sigue el 60 % del aviso (1 s) y después se queda fija. Cae en 0,14 s con estela blanca: golpe ×1,3 y la misma ola. Cooldown 11 s, primero a los 6 s, desde 170 px.
    - **Clon de sombra** (`SombraCapataz.cs`): se planta de frente concentrándose (animación PixelLab `invocar`, aura ×2,4) y suelta una copia negra con el borde de su aura y la tinta de sombra del clon del jugador. Persigue, hace dash, martillazo→gancho y salta a los tablones; 6 s o 5 ataques, daño ×0,75. Pegarle al Capataz rompe la concentración: el clon se deshace y él queda tambaleando. Cooldown 16 s, primero a los 12 s.
    - Sonidos de ElevenLabs en `Sonidos/Voice/Capataz/`: Trueno, Rayo, MeteoroSube, MeteoroCae (el silbido termina justo en el impacto), Clon, ClonSale.
  - **Fase 2, definida con el autor (2026-12-11):** la referencia es Bui contra Hiei.
    - **Transformación:** al morir Roberto, el Capataz levanta el espadón y grita "¡ROBERTOOOO!" (texto flotante; voz opcional en `Sonidos/Voice/Capataz/Roberto N.mp3`). Clava el espadón, se arranca el casco y las placas, y el espadón y la chatarra quedan en la sala. Es invulnerable mientras dura (unos 5 s).
    - **Diseño:** pelado, cara totalmente lisa (sin ojos, nariz ni boca), en cuero, rabo rojo y guanteletes de hierro.
    - **Combate:** a piñas, 2,6× más rápido, con aura de neón naranja que respira, estelas al correr y al golpear, y luz propia.
    - **Golpes provisionales:** martillazo con los dos puños al piso, y gancho bajo a la altura de las rodillas. El directo al pecho le pasaba por arriba a Delfrad, así que se descartó. Con combo, el martillazo encadena el gancho.
    - **Movilidad (pedido del autor, 2026-12-11):** salta tras el jugador si sube a un tablón (cae con el martillazo) y atraviesa el tablón para bajar. Corre en cargas largas: arranca a más de 200 px, acelera hasta 340 y frena deslizando; la zancada acompaña la velocidad.
    - **Arena aplanada:** se sacaron los dos escalones de roca (Roca6 y Roca7) y el piso va de x 320 a 1536. El autor descartó prenderlos fuego para encerrar al jugador: prefirió sacarlos. Se regeneró solo la capa Roca del arte, sin tocar la utilería ni la vida.
  - **Fase final (pedido del autor, 2026-12-15):**
    - **Cuándo arranca:** al 10 % de vida (`FaseFinalUmbral`). El daño no lo baja de ese umbral hasta que la fase empieza (`Stats.MinHealth`), así que un golpe fuerte no se la saltea. Si está a mitad de un ataque, lo termina antes.
    - **Grito:** mira al cuerpo de Roberto y vuelve a gritar "¡ROBERTOOOO!" durante 2,2 s. Es invulnerable mientras grita.
    - **Trance (rehecho 2026-12-21, pedido del autor: el clon y Roberto a la vez era injusto):** queda plantado en `invocar`, con el aura ×2,8. Suelta **solo** la sombra de Roberto (`SombraRoberto.cs`), que sale del cuerpo del perro: persigue, hace dash, avisa con el gruñido agachado y muerde saltando (daño ×0,7). Su propio clon ya no aparece en esta fase.
    - **Rombos:** 4 rombos naranjas (su aura) sobre la cabeza (`RombosFinal`), como los del samurái. Mientras quede alguno no se lo puede lastimar; cada golpe rompe uno (uno por golpe real, 0,18 s entre roturas).
    - **Cómo se gana:** al romper el cuarto se corta el trance, la sombra de Roberto deja de atacar y se queda quieta (`SombraRoberto.Calmarse`), se le apaga el aura y él cae de rodillas respirando (pose agachada del martillazo). Queda vulnerable sin límite de tiempo hasta que lo rematás.
    - **Al morir (autor, 2026-12-21):** su única línea, *"Roberto... ven aquí, muchacho."* (`BARK_CAPATAZ_DERROTA`, subtítulo; voz pendiente, consultar antes de generarla). La sombra del perro camina hasta su lado, se echa (`dormido`) y llora con sollozos (`SombraRoberto.Echarse`; el sonido `Voice/Perro/Llanto` todavía no existe). Quedan así `DueloSegundos` (4,5 s) y se desvanecen juntos. El autor descartó las otras líneas del trance: el trance es mudo.
  - **Golpe fuerte (2026-12-21):** toda piña suya que conecta (en las dos fases, y las del clon) congela 0,4 s, hace un zoom de 1,25× y suma un impacto más fuerte y un golpe grave (`Player.GolpeFuerte`). Cualquier knockback rápido (≥450 px/s) deja una estela blanca de siluetas.
  - **Golpes pesados (pedido del autor, 2026-12-15; `GolpePesado.cs`):** sus piñas y las de su clon empujan a 520 (el espadón sigue en 250) y sacuden la cámara.
    - **Golpe en el aire:** si te pega en el aire, salís volando en línea recta a 1050 px/s, alejándote de él, hasta chocar con la pared (hasta 2 s). Ahí hay golpe seco, polvo, una sacudida fuerte y un rebotecito.
    - **Parry:** un golpe parado no te manda a volar.
    - **Prueba headless:** cruzando media sala tardás alrededor de 1,2 s en llegar a la pared, sin control.
  - Reemplazan a los de relleno (`Boss.tscn` en N10, `LargeSkullBoss` en N13). Cada uno lleva su propio script (regla de jefes únicos).
- **Trampas reutilizadas (2026-12-10):** se sumaron trampas que ya existían y casi no se usaban, solo en salas sin enseñanza propia ni jefe (N09, N10 y N13 quedan como estaban). Todas hacen 40 de daño, sin muerte instantánea.
  - **N11, galería de salida:** roca rodante (radio 40) que cae del escalón alto, rueda al hueco del cofre y se rompe contra el escalón oeste. El garrote pasó a la columna 88 porque la roca lo aplastaba.
  - **N12, pasillo al jefe:** dos péndulos (baldes colgados) desfasados. Al fondo del arco pegan aunque estés agachado; en los extremos dejan pasar.
  - **N12, túnel del secreto:** trituradora chica (`CrushingPlatformSmall`, en modo Timed) que cuida el depósito.
  - **N14, pie del pozo:** chorro de veneno (`PoisonPool`) antes del ascensor. **Galería de arriba:** sierra que va y viene 128 px.
  - Están en `salas_lote3.py` (tipos `pendulo`, `sierra`, `aplastante`, `roca_rodante` y `veneno` en `exportar.py`, con posición en px), pero se metieron a mano en las `.tscn` sin regenerar, para no pisar las ediciones posteriores.
  - Probado headless: cargan y se mueven donde se calculó. Falta que el autor las juegue.

## 6l. La guarida de la araña y la sala de Capulino, rehechas (2026-12-16)

Pedido del autor: rehacer con el arte de la mina la arena de la araña y la sala donde se rescata a Capulino, **rediseñando el layout** (eligió eso en vez de vestir la geometría vieja). Las dos eran tilemaps viejos de 16 px (el TileMapLayer era solo dibujo; la colisión eran rectángulos sueltos).

**Cómo se hicieron:** la geometría sale del generador de la Mina Nueva (`tools/salas/salas_arana.py`, exportar + verificar con `SALAS_MOD=salas_arana`). `tools/salas/injertar_arana.py` arma la sala final: el greybox nuevo más los nodos de juego de la sala vieja (pelea, cinemática, derrumbe, Alathea, NPC, veneno, faroles), copiados con sus recursos y **trasladados**. Lee las salas viejas de una copia, no de las de `Mapas/`. Después `vestir_sala.py` (con `CAUTIVOS=0` en la de Capulino), `enchufar_arte.py` y `tools/arte/capas_mina.py` (subfondo `CapaSiluetas` y frontales `RocasFrente`, como las 14 salas MinaN). El fondo es el de las salas MinaN, `Caverna minera con vetas doradas.png`; `exportar.py` ponía `fondoMIna.png` y ya se corrigió. El TileMapLayer, los fondos viejos (bosquecave, capas de mina, pilar) y la telaraña de primer plano ya no están.

| Sala | Forma | Qué tiene |
|---|---|---|
| `SpiderBossArena` | túnel alto → cornisa → caverna | Se entra desde la cueva de los lobos por un túnel alto (marco con faroles) que baja a **la cornisa de Alathea**, sobre la arena. Dos tablones bajan al piso. Caverna de 1,2 pantallas de alto con techo de voladizos (en la fase 3 la araña se tira desde arriba). Al este, el derrumbe con la araña enterrada tapa el túnel a la sala de Capulino; sobre el derrumbe el techo baja hasta tocarlo, así no se salta. **Secreto:** muro rajado bajo la cornisa, al pie de los tablones, con un cofre. |
| `HabitacionRecompensaSpider` | caverna + pozo | Túnel desde la arena. Capulino (y Alathea, cuando la araña murió) junto a la salida este, a la mina. Subida al Árbol 2_7 por piezas distintas (repisa, tablón, montículo, losa, tablón, cornisa) y una escalera de mina por el pozo; quien baja del Árbol cae por el pozo. **Secreto:** pared rajada del pozo, desde la repisa al lado de la escalera. 3,3 pisos por pantalla, plano máximo 640 px. |

**La pelea no cambió de medidas:** todo lo de la araña se trasladó junto (+1440, +14; el piso pasó de y=402 a y=416). `ArenaMinX` quedó en 900 (los tablones de la cornisa están al oeste de eso, para que la araña no aterrice arriba de uno) y `ArenaMaxX` en 1770. `Forcejeo.FloorY` = 416. Alathea quedó a ~1300 px de la araña: su `Range` pasó a 1500.

**Cinemática al acercarse (pedido del autor):** ya no arranca al cargar la sala. La dispara `ZonaEntradaArana`, una franja en x=1000 (pasando los tablones, ya en el piso de la arena), con el script nuevo y reutilizable `scripts/world/cinematica/ZonaCinematica.cs` (Area2D: `Cinematica`, y si ya se vio llama `AlternativaMetodo` en `AlternativaNodo`). La versión corta de cuando volvés después de morir (`EntradaArana.VersionCorta`, con `EsperarZona = true`) también espera a la zona.

**Alathea dinámica (pedido del autor: que baje a la arena o que esquive):** `ArqueraTorre` suma el grupo `Dinamica` (`Puestos`, `TirosPorPuesto` = 2, `DistEsquiva` = 230). En la arena tiene 6 puestos: 2 en la cornisa, 1 en cada tablón y 2 en la punta oeste del piso. Cada 2 flechas cambia de puesto (corre si está a la misma altura, salta en arco si no), y si la araña se le acerca hace la voltereta (`flip`) al puesto más lejano. Ya no le tira a la araña dormida ni durante una cinemática. Sin `Puestos` se queda quieta como siempre (BosqueLobos1 sigue igual). Es decorativa: la araña no la puede lastimar.

**Vuelta de Capulino a la arena (arreglado el mismo día):** el autor caía al vacío. La salida de la arena guardaba su posición (`RememberOriginForReturn`) y la de Capulino la usaba (`UseStoredReturnPosition`), pero las salidas este/oeste que arma `exportar.py` tienen el centro **a la altura del piso**: el jugador aparecía con los pies bajo el piso. Se sacaron las dos banderas; la vuelta usa el punto fijo (2608, 376), probado yendo y volviendo en headless. **Regla:** no usar la vuelta guardada con salidas del exportador.

**AntesalaArana (pedido del autor):** yendo a la izquierda desde la arena se llegaba a la cueva vieja (InteriorCuevaBosqueLobos4). Ahora la compuerta de los candados de `InteriorCueva7` (`HaciaAbajo`) lleva a `AntesalaArana` en (208, -864): un pozo de 4 celdas de ancho y unos 3,5 s de caída, y abajo una galería cuadrada de 20×10 celdas con la hoguera, un marco de mina y 2 faroles (vestida con `CAUTIVOS=0`). La salida este de la galería entra a la arena por el túnel alto; la salida oeste de la arena (`HaciaAntesala`) vuelve a la galería. Del pozo no se sube: es de ida.
El pozo **arranca negro y se aclara al caer** (`scripts/world/FundidoPorAltura.cs`: velo negro en pantalla, opaco en y=-800, transparente en y=-300, nunca vuelve a oscurecer). Así el salto del arte de la cueva vieja al de la mina queda escondido. Lo pone `tools/salas/antesala_fundido.py` después de `capas_mina.py`.
La puerta vieja de `InteriorCuevaBosqueLobos4` a la arena sigue existiendo, pero ahora es de ida.

**Arreglos tras la primera prueba del autor (2026-12-16):**
- *Marco de madera flotando:* el puntal medía 256 px y la galería 320, así que terminaba 64 px antes del piso. Hay 3 puntales nuevos de 384 px hechos con PixelLab (`MinaKit/PuntalMaderaAlto1-3.png`: con zunchos de hierro, atado con soga, con base de piedra y trapo). `vestir_sala.py` elige uno por marco entre los que alcanzan la altura y lo recorta desde arriba, así siempre apoya en el piso.
- *Araña flotando:* el sprite tiene 27 px transparentes bajo las patas y en la mina se notaban unos 12 px de aire. Se bajó el nodo `Visual` 12 px, solo en esta arena; el cuerpo físico no cambia.
- *Se podía salir de la pelea por la izquierda:* se agregó `NieblaJefe` (`BossFogWall`) en el túnel oeste, en x=48. Se cierra al entrar y se va cuando muere la araña. La llegada desde la antesala se corrió a x=144 para quedar al este de la niebla. Probado headless: caminando al oeste, el jugador queda frenado en x=80.

**Llegadas cambiadas en otras salas:** `InteriorCuevaBosqueLobos4` → arena (80, 56); `Arbol2_7` → Capulino (1296, −700); `Mina07a_Bajada` → Capulino (1456, −40); `Lavas00_Caida` → arena (1280, 376), que antes apuntaba a (0, 0).

**Probado:** verificador (todas las salidas y los dos cofres desde cada entrada) y `tools/salas/probar_arana.gd` (11 llegadas en headless, todas paradas en piso). **Falla preexistente:** subir de la sala de Capulino al Árbol 2_7 te deja en (−661, −408), justo arriba del hueco del Árbol que te devuelve a la sala; la llegada y el hueco son los de antes. **Probado headless:** la araña sigue dormida hasta que el jugador entra a la zona; ahí arranca la cinemática y despierta, y después Alathea cambia de puesto. **Sin probar a mano:** la pelea entera, cómo se ve la cinemática ahora que el jugador llega caminando, y el ritmo de Alathea (en la prueba tardó unos 10 s en hacer su primer cambio). **Conexión con la Mina Nueva (pedido del autor, mismo día):** la salida este de la sala de Capulino (`HaciaBocamina`) entra a `MinaN01_Bocamina` por su boca oeste, en (144, −360). En la N01, el marcador `ConexionPendiente_Superficie` pasó a ser la transición `HaciaCapulino`, editada a mano (la N01 no se regenera). La Mina vieja (`Mina07a_Bajada`) todavía apunta a la sala de Capulino, pero ya nada lleva a ella. Hojas: `Diseno/SpiderBossArena_Arte.png` y `Diseno/HabitacionRecompensaSpider_Arte.png`, sin la oscuridad de cueva, para ver el arte.

## 6m. La carrera de vagoneta (greybox, 2026-12-18, pedido del autor)

Las vagonetas en diagonal se bugeaban y los enemigos que caen arriba de la vagoneta molestaban. El autor
decidió **un solo mapa de vagoneta**, después del Capataz: `MinaN10b_Carrera` (generador
`tools/salas/salas_carrera.py`). La salida alta de N10 lleva ahí y la carrera termina en N11 Contrapesos.
Las vagonetas que ya existen se repiensan aparte.

- **Todo horizontal, nunca diagonal.** El mapa baja en **tres escalones**: la vía se corta y la vagoneta
  cae en marcha sobre la de abajo (`MineCart.TramosCaida`, una parábola sin riel dibujado).
- **Largo de verdad:** velocidad constante de 560 px/s (subida de 300 el 2026-12-19, pedido del autor: "más rápido", "más aún"; el generador estira todo por VEL/300 para mantener los tiempos), unos 3 minutos y ~100.000 px. Postes detrás y
  siluetas delante pasan rápido y venden la velocidad.
- **Escalón 1:** vigas bajas (agacharse), escombros (saltar con la vagoneta) y murciélagos.
- **Escalón 2** (~45 s): el veneno corre debajo y de él saltan géiseres (`GeiserVeneno`, se esquivan
  saltando), primero de a uno y después de a dos; **nunca pozos**. El cambio de vagoneta en marcha con la
  cortina de veneno alta **se sacó el 2026-12-23** (al autor no le gustaba): se recortaron 250 celdas
  (8.000 px, ~14 s) y todo lo que sigue se corrió igual. La carrera entera dura ~2 min 45 s.
- **Escalón 3:** la serpiente gigante (`SerpienteCarrera`, arte PixelLab 2026-12-19 en `assets/external/Chars/PixelLab/SerpienteCarrera/`: persigue en loop, abre la boca de aviso al acercarse, muerde)
  sale del veneno y persigue. Se acerca sola, cada vez más rápido, y cada golpe la empuja para atrás.
  **Si te alcanza te come: muerte.**
- **Puntos de control al empezar cada escalón** (`CarreraVagoneta` + `PuntoControlVagoneta`). Morir en
  la carrera vuelve ahí, ya andando, y no a la hoguera. El dato vive solo en la sesión (`SaveManager`).
- En la carrera el jugador no puede salirse de la cubierta (`MineCart.JineteFijo`) y los golpes no
  empujan: es de saltar, agacharse y pegar.
- **Arte (2026-12-23):** el fondo faltaba porque era una sola imagen con parallax 0.9: en 94.000 px se corre
  9.400 y queda atrás. **En salas muy largas el fondo se repite** (espejado, sin costura) y se suma la capa
  de siluetas; lo hace `tools/salas/terminar_carrera.py`, siempre después de exportar, vestir y enchufar.
  `CarreraVagoneta` arma con piezas del kit los marcos con faroles, el puente de caballetes sobre el veneno
  y las siluetas de adelante. El punto de control es un farol que se enciende al pasar.
- **Antesala (2026-12-23, pedido del autor):** antes de la vagoneta hay mineros muertos y uno sin piernas que se
  arrastra alejándose de la vía y avisa que no te subas; si subís igual, grita (`AvisoMineros.tscn`,
  `MineroArrastrado.cs`, frases `AMB_MINERO_VIA_*`). Por eso la vagoneta arranca en la celda 22 y no en la 8.
- **Vía limpia (2026-12-23, pedido del autor):** no se distinguía la basura del decorado. Regla: sobre los rieles
  solo hay obstáculos. `terminar_carrera.py` saca toda la utilería y los bichos del piso entre la vagoneta y la
  estación; el escombro tiene arte propio, claro y con filo cálido (`EscombroVia.png`, `escombro_via.py`), y las
  siluetas de adelante no pasan delante de un obstáculo.
- **El prota grita** "¡Oh, Dios mío!" la primera vez que sale la serpiente (`PENSAR_SERPIENTE_DIOS`); no se repite al
  reaparecer en el punto de control.
- **Serpiente en silueta (2026-12-23, elegida por el autor):** cuerpo casi negro; ojo, dientes, baba y filo verde brillan
  sin sombra (`silueta_serpiente.py`; los originales quedan en la carpeta). Al pegarle se enciende verde.
- **Persecución escapable (2026-12-23, "me termina morfando"):** la espada llega apenas abre la boca (el hocico cuenta como
  cabeza), con la boca abierta se acerca al 70%, acercamiento 50→80 px/s (era 60→110) y cada golpe la aleja 260 px (era 190).
  Un bot que reacciona entre 0,2 y 0,6 s escapa siempre; sin pegarle, te come. Tarascón propio: `Voice/SerpienteCarrera`.

## 6n. Las Raíces nuevas, lote 1 (2026-12-20)

Zona opcional y muy difícil, pensada para la vuelta de Enterbill. Se entra con guantes y doble salto, y la ruta principal está medida al límite de ese kit. Salas en `scenes/world/Mapas/RaicesNueva/`; las genera `tools/salas/salas_raices.py` y las viste `KIT=raices tools/arte/vestir_sala.py`.

| Sala | Qué es | Cerraduras |
|---|---|---|
| RaicesN02_Enredo | Isletas sobre barro, una maraña alta y cuerdas que se balancean | Cofre en un nicho que pide dash |
| RaicesN03_Pozo | Bajada en zigzag con espinas en las paredes y una liana | Túnel detrás de un muro cargado |
| RaicesN04_Cuna | El cubo de la zona, con hoguera | Reja de atajo hacia la copa del Pantano; la palanca está del lado de la copa |
| RaicesN05_Pantano | Abajo, raíces que se hunden y una soga; arriba, una copa que baja hacia el este | De arriba se baja; de abajo no se sube |
| RaicesN06_Columpios | Caverna alta: abajo, cuatro cuerdas de isleta en isleta hacia el oeste; desde el islote, tres repisas con el doble salto entero y una cuerda alta hasta la copa del Pantano | La vuelta a la Cuna por la reja |
| RaicesN07_Espinas | Dos caminos al islote. Arriba, cuerdas con espinas retráctiles del techo y pájaros. Abajo, raíces que se hunden y espinas que salen del barro. Final común con dos cuerdas | — |
| RaicesN08_Chimenea | Vertical hacia arriba: repisas alternadas, descanso con liana y tres espinas retráctiles que cruzan desde las paredes | Hueco en el techo con `ConexionPendiente_Superficie` (raíz trepable, Acto 2) |
| RaicesN09_ArbolHueco | Tronco hueco de tres alturas: se entra alto por el este, se baja entre dos arañas y se sale alto por el oeste por una liana | Cofre detrás de una reja de raíces sin palanca (`raices_espada_dios`): la Espada de Dios, Acto 2 |

| RaicesN10_Rastro | Bajada en diagonal: cuatro rellanos con rampas 2:1, hoguera y dos lobos neutrales. Abajo, un estanque | Cofre y `ConexionPendiente_TunelNado` del otro lado del estanque: **nado** |
| RaicesN11_Antesala | Sala abovedada en silencio, con raíces quemadas en el piso | Trampilla que abre una placa que solo pisa la **Sombra**; abajo, bóveda con escalera y cofre de 800 |
| RaicesN12_Arena | Primera arena, en forma de cuenco: centro hundido, dos raíces de un sentido y una maraña alta | Jefe **pendiente** (se decide con el autor); por ahora `Boss.tscn` con paredes de niebla |
| RaicesN13_Descanso | Respiro entre las arenas: una hoguera y nada más | — |
| RaicesN14_ArenaLoboFuego | Raíces bajas, dos repisas a los lados y una alta y ancha al centro | **Lobo de Fuego pendiente**; por ahora `Boss.tscn` con niebla |
| RaicesN15_Comunidad | El santuario: loma con hoguera, dos madrigueras altas, la peña de la loba vieja (liana) y tres lobos neutrales | Liana del **atajo a Raices1** (interactuar). Boca de InteriorArbol2 en el techo (`ConexionPendiente_InteriorArbol2`) |

La zona nueva está completa y cerrada (2026-12-20): solo sale a Raices1, por el Enredo y por el atajo. Las salas viejas de `Mapas/Raices/` se **borraron** (2026-12-20, pedido del autor) y se sacaron del mapa del mundo; la tabla v2 de arriba queda como registro. Las `EspinasRetractiles` aceptan `Tint`.

Verificador: `bloquea` en una cosa hace sólidas esas celdas (una trampilla cerrada, que además corta la escalera), y `sin_pie` saca celdas donde no se hace pie (agua honda que solo se cruza nadando).

Aprendido:
- **Aire de color, no gris.** Sin fondo pintado, cada módulo pone su `AIRE` y su `OSCURIDAD` (exportar.py los lee). En las Raíces: aire azul-violeta y penumbra fría; la única luz cálida son los hongos ámbar.
- **Plano de escenario con troncos de raíz.** `deco_raices.py` pone troncos gigantes que se repiten en vertical en las columnas con 10 celdas o más de aire, oscurecidos detrás del juego. Sin ellos las salas se veían vacías entre isleta e isleta.
- **No decorar el fondo del barro.** Lo que cae dentro de una `PozaAcido` se saltea.
- **Cada pieza que se ve tiene que ser de la zona.** La reja (`RejaRaices.png`), el muro cargado (`MuroCargadoRaices.tscn`) y las raíces que se hunden (`RaizHundibleRaices.tscn`, con la raíz-plataforma del kit) tienen su versión. Las cuerdas y la liana van teñidas y más gruesas, y las espinas van en violeta.
- **La celda de una raíz que se hunde es donde se para el jugador**, no la del piso: con la del piso quedó metida en el barro (Espinas).
- **Un descanso sobre el borde de una repisa tapa el salto** (Chimenea): el verificador lo marcó como golpe de cabeza.
- Pisos por pantalla quedó entre 1,6 y 2,3. Afterimage pide 3 o más; con isletas sueltas sobre barro cuesta. Pendiente para el pulido: sumar repisas a distintas alturas.

## 6o. El camino del desierto (2026-12-22, pedido del autor: "5 mapas hasta la pirámide")

Cinco salas entre `CaminoDesierto1` y `CaminoDesierto`, en `scenes/world/Mapas/Desierto/`. Kit del tramo: guantes y doble salto. Las genera `tools/salas/salas_desierto.py`.

| Sala | Idea | Piezas |
|---|---|---|
| 01 Linde | La arena no es piso | Movediza corta para aprender, losas que se hunden, nicho con muro cargado (se ve antes de tener el ataque de Ovre) |
| 02 Oasis | Descanso y cruce | Hoguera, lugar para la choza de Ovre, reja del atajo (se abre con palanca desde el lado alto) |
| 03 Cañón | Bajar y volver a subir | Losas rotas, plataforma móvil, corriente térmica, cofre abajo; ruta alta de una sola mano (este → oeste) |
| 04 Tormenta | Esperar el momento | Ráfagas y cascadas de arena sobre pilares; arriba empieza la ruta alta que vuelve al Oasis |
| 05 Escalinata | Entrada a la Pirámide | Roca que rueda, rampas, cripta lateral con cofre |

- **La Pirámide crece en el horizonte sala a sala** (escala `s.piramide`): el objetivo se ve desde la primera.
- **Un enemigo a menos de ~10 celdas de una llegada te pega al entrar y te devuelve por la salida.** Pasó con el jinete y el beduino; hay que dejar lejos a los que cargan o disparan.
- **Los enemigos y las trampas de ciclo se prueban con intentos a distinto momento**, no siempre en la misma fase.
- **Arte:** kit propio de PixelLab **Pro** (`DesiertoBordes/`, `DesiertoKit/`; tomas en `Referencias/PixelLab/DesiertoKit/Pro/`): tira de la cueva como guía de forma, pirámide como color. Pared y techo se pasaron a la paleta exacta de la roca del suelo, y el techo va más oscuro. El fondo es provisorio (nodo `FondoProvisorio`): lo elige el autor.
- **Rehacer las salas:** `exportar.py` → `KIT=desierto vestir_sala.py` → `enchufar_arte.py` → `vestir_desierto.py`. Pisa los cambios hechos a mano en Godot. Prueba: `tools/salas/probar_desierto.gd` (llegadas y saltos).

## 7. Lo que el autor rechazó (no repetir)

- **Plantilla repetida:** La Sima v1, 40 pisos en zigzag con un obstáculo cada uno ("bastante repetitivo"). Mezclar tipos: pozos verticales, cavernas anchas, diagonales, chimeneas de viento, salas de rebote, santuarios.
- **Puertas porque sí:** muros cargados puestos en todos lados sin crear nada.
- **Muro invisible al azar** en el camino principal, sin nada detrás.
- **Herramientas de grafos** para diseñar mapas: el autor piensa en el espacio físico, en papel.
- **Decorar yo:** no entrego salas "terminadas" con decoración. Entrego herramientas de dispersión (Count + jitter) y piezas, y el autor elige.
- **Galerías de cobertura:** en vista lateral, la primera columna tapa todas las flechas de atrás.
- **Vagonetas sueltas de frente en el viaje en vagoneta** ("malísimas", 2026-11-09). Arriba del carro van pozos, vigas, enemigos que te persiguen o caen, palancas a espadazo y el cambio de vagoneta.
- **Salas laterales planas en fila** (Raíces v1, 2026-11-12: "lo más antimetroidvania que jamás vi. Escenas laterales sin mucho esfuerzo"). Cada sala necesita varios pisos, más de un camino o salida, y su lugar en un bucle o una cerradura; la zona necesita un hub y por lo menos un atajo a la hoguera.

---

## 8. Cómo trabajamos

- **El cuaderno es del autor:** dibuja los mapas y atajos en papel. No tengo acceso; si hace referencia a un dibujo, le pido que lo describa.
- **Le doy una base:** mapas greybox completos y fáciles de reconectar (transiciones en los bordes), que el autor después engancha al mundo y pule a mano. Sin sobrepulir.
- **Verificar en headless** saltos, colisiones y movimiento de trampas antes de entregar.
- **Avisar qué archivos toco** antes de editar escenas existentes.

---

## 9. Registro de decisiones

| Fecha | Decisión | Origen |
|---|---|---|
| 2026-07-14 | Orden gris → jugable → lindo → poblado | Pedido del autor |
| 2026-08-21 | Mapas en secciones chicas conectadas, no escenas gigantes | Lección del autor |
| 2026-10-14 | Mapas greybox de trampas como base que el autor pule; cada elemento con su porqué | PruebaTrampas1, PruebaDiagonal1 |
| 2026-10-14 | Secretos y muros invisibles solo con propósito | PruebaTrampas3 |
| 2026-10-20 | Colisión con bloques (`Colisiones`) y diagonales, no corredores de piezas | Revisión de La Quebrada |
| 2026-10-25 | Variedad de tipos en cada lote; puertas para enseñar o crear situaciones | La Sima v1 |
| 2026-10-25 | Objetivo principal: que se sienta metroidvania y no plataformero | Ruta de dos actos |
| 2026-10-28 | Atmósfera compartida por bioma (`AtmosferaBosqueLobos.tscn`) | BosqueLobos 1 a 6 |
| 2026-11-05 | La Mina en greybox (10 escenas): vagonetas, grisú como trampa y como dinamita, cuerdas en contrafase, guantes de minero como llave | Pedido del autor |
| 2026-11-07 | La Mina baja hacia la izquierda (espejada entera); Mina07 pasa a ser un viaje largo obligado arriba de la vagoneta | Pedido del autor |
| 2026-11-09 | La vagoneta pasa a ser la entrada de la Mina (desde la habitación de Gransin) y después se sube hasta la boca; viaje partido en 3 tramos con hoguera, muerte al caerse, salto con el carro, cambio de vagoneta; fuera las vagonetas de frente | Pedido del autor ("las vagonetas de frente son malísimas") |
| 2026-11-07 | Mapa del mundo estilo Afterimage, generado desde las escenas (sala entera al visitarla, una región por carpeta o por puerta, M para abrirlo); ver §10 | Pedido del autor |
| 2026-11-11 | Mina Honda: 5 salas de vuelta atrás desde la cornisa de Mina01, cada una pide una habilidad posterior. Raíces: 12 mapas hacia la izquierda de Raices1, con lianas y poco piso, terminan en la comunidad de los lobos (neutrales) tras el Lobo de Fuego (§6c) | Pedido del autor |
| 2026-11-12 | Raíces v2: las 12 salas rehechas como circuito (hub en la Cuna, bucle por la copa del Pantano con reja de una vía, 2-3 pisos por sala, cerraduras de dash, cargado, nado, Sombra, raíz trepable y Espada de Dios) (§6c) | Rechazo del autor a la v1 |
| 2026-12-20 | Raíces pasa a ser **zona opcional muy difícil** para la vuelta de Enterbill (ruta principal medida al límite con guantes y doble salto; las habilidades de después solo la facilitan). Se rehace de cero con el generador por grilla y arte nuevo de PixelLab. Dos arenas de jefe antes de la Comunidad, con una hoguera entre ellas (DisenoMundo) | Pedido del autor |
| 2026-11-11 | Ullatorp es un pueblo "normal": un corredor plano del largo de Nix (`Mapas/Ullatorp/Ullatorp.tscn`), sin barrios en altura ni pista de obstáculos en el mapa. Greybox sin arte, conectado al borde este de BosqueLobos6 | Pedido del autor |
| 2026-12-08 | Reglas medidas de forma de sala (§6f.5): 3+ pisos y 6+ superficies por pantalla, escalones de 32-96 px, el piso cambia cada 200-380 px, nada plano de más de 640 px, rutas alta y baja que se juntan | Análisis de Afterimage, pedido del autor ("solo el diseño de las salas") |
| 2026-12-08 | La Quebrada queda sin usar; la Mina se rehace desde cero en `Mapas/MinaNueva/` con esas reglas, sin tocar la vieja. Lote 1: 4 salas en bucle con atajo a la hoguera (§6g) | Pedido del autor ("hoy la prioridad son las minas") |
| 2026-12-08 | Se pueden hacer trampas nuevas con arte de PixelLab, solo cuando el kit existente no alcanza | Pedido del autor |
| 2026-12-08 | Las 3 llaves antes de la araña pasan a ser 6 salas nuevas (`Cueva1/Llaves/`), con el cubo furioso como trampa de la zona y zonas opcionales de cargado y Sombra; Cueva8, 9 y 10 quedan sin usar (§6h) | Pedido del autor |
| 2026-12-09 | Lote 2 de la Mina nueva (N05-N08): la vagoneta como herramienta dentro de cada sala (puente con cambio de vía, ariete contra el grisú, plataforma para saltar, atajo de vuelta a la hoguera), nunca de frente (§6i) | Pedido del autor ("algo con los vagones en base a Afterimage") |

## 10. Mapa del mundo (generado)

- **El mapa no se dibuja a mano.** `tools/generar_mapa_mundo.gd` (`GeneradorMapaMundo.cs`) lee cada escena de `Mapas/` y escribe `resources/mapa/MapaMundo.tres`. El tamaño de cada sala sale de los `CameraLimit*` del LevelBootstrap; si faltan, de la geometría. Cada sala se pega al borde de la sala desde la que se llega, alineando la salida con el `TargetSpawnPosition`.
- **Regiones:** cada carpeta es una zona (Cueva1, Quebrada, Cripta...). Las escenas sueltas en `Mapas/` forman la región de su raíz (Nix). Una salida con `RequireInteract` (puerta, boca de cueva) o que cambia de carpeta abre otra región y se marca como puerta.
- **Correrlo cada vez que se conectan o se mueven mapas:** `godot --headless --path . --script res://tools/generar_mapa_mundo.gd`. El reporte es una herramienta de diseño: **CONFLICTO** = un circuito que no cierra geométricamente, **SOLAPE** = dos salas que se pisan, **ROTA** = destino inexistente, **SUELTA** = zona sin conexión desde las raíces.
- **Ajustes a mano** en `resources/mapa/MapaMundoConfig.tres`: `Raices`, `Excluir` y `AjustesPosicion` (escena → desplazamiento). Se respetan al regenerar.
- **Un solo mundo:** cada región se ubica respecto de su entrada. Por una puerta, su spawn cae en la puerta (la cueva queda bajo su boca); cruzando de carpeta, se pega al borde. Si pisa otra zona se corre al lugar libre más cercano, primero hacia abajo, y el reporte lo marca como **MOVIDA**. Los interiores de una sola sala detrás de una puerta (casas, iglesia) no se dibujan: adentro, tu marcador va en su puerta.
- **En el juego:** cada sala aparece entera la primera vez que se entra (`SaveData.VisitedScenes`). Se ve todo lo visitado de todas las regiones, con un tono y el nombre de cada una. Se abre con M o desde el menú de pausa, enfocado en tu región; con zoom out ves el resto. El nombre de cada región va en `MAPA_REGION_<CARPETA>` en `strings.csv`.
- **Estado al 2026-11-07:** 63 salas en 16 regiones. La Quebrada (circuito 01→05 que vuelve a la 01), las salas del Árbol, la Cripta 2↔3 y la Cueva 7↔8 tienen circuitos que no cierran. La Mina y la Sima todavía no están conectadas.

## 6p. El muelle de Nix (2026-12-22, reemplaza a MarNix)

Dos salas en `Mapas/MuelleNix/`, arte propio de PixelLab Pro (`deco/MuelleKit`), con el estilo de la casa del puerto de Nix. Zona tranquila: sin enemigos, el agua no lastima.

- **Muelle01_Mercado:** abajo, el muelle partido por dos huecos que se cruzan en bote. Arriba (desde la escalera o la salida alta de Nix), carga colgante → balcón → techo del galpón → pasarela.
- **Muelle02_Darsena:** el barco de Coka es el camino hacia arriba: jarcias → verga → carga colgante que cruza el puerto → galería del faro, con el cofre. Abajo, el barco hundido es el puente al islote.
- **Todo se hace con salto simple.** Caer al agua devuelve al último piso firme (`AcidPool.IsWater`); con la habilidad de nadar se nada, y se sale subiendo a cualquier bote.
- La garita quedó afuera por decisión del autor: `InteriorMuelle` y `MarNix` siguen en el proyecto, sin entrada.
- Se arma con `tools/arte/kit_muelle.py` y `tools/salas/muelle.py` (correrlo pisa los cambios a mano) y se prueba con `probar_muelle.gd`.


## InteriorCueva4: atajo de la telaraña (2026-12-22)

Idea del usuario: una telaraña grande cierra la última plataforma del techo al piso; hay que caer al nido y subir por la escalera. `Rehusables/TelaranaBarrera.tscn` solo se corta desde un lado (`CutFromRight`, 2 golpes) y queda abierta en el save, así la vuelta desde la cueva 5 es un atajo. La araña de esa plataforma pasó al piso de la derecha.

**Cómo se entiende el lado (2026-12-23):** el usuario notó que quien la prueba desde el lado malo aprende "esto no se rompe" y no vuelve a pegarle. Ahora hay un **bulto de seda con oro** pegado al lado bueno, que brilla a través de la telaraña y da un motivo para golpearla; el lado malo solo vibra (y el bulto destella), el primer golpe bueno ya la parte en dos, y la primera vez que le pegás del lado malo el personaje lo piensa. Regla: **una cerradura de un solo lado necesita una señal en cada lado**.

**Enemigas que hablan solas (cueva esmeralda, 2026-12-23):** la arquera de la cueva 2 (junto a la pica con la cabeza) y la bandida de las dagas de la cueva 5 (junto a la hoguera, con murciélagos muertos) usan el modo Pasatiempo: murmuran a la vista (`VozAmbiente`) y recién atacan de cerca. Regla: si el alcance de detección es mayor que media pantalla (384 px), el murmullo nunca se oye; hay que bajarlo con `PasatiempoDetectionFactor` y `PasatiempoEspaldaFactor`.

**Luz de la cueva esmeralda (2026-12-23):** el autor la vio muy iluminada. Fondo pintado 40% más oscuro y luces de hongos/cristales con 25% menos energía y 15% menos radio: el fondo se adivina y la luz marca dónde pisar. Más oscuro que eso, los saltos hacia zonas sin hongos quedan a ciegas.

**Luz del cielo (`Rehusables/LuzDelCielo.tscn`, 2026-12-23, idea del autor):** haces sutiles que entran por el techo, para dar aire y mostrar el terreno en tramos sin hongos. Se cuelga del techo; `Largo` hasta el piso, `Inclinacion`, `Intensidad`, `LuzPiso`. Puestas en las ocho salas de la cueva y las seis de llaves (sobre la llave, el cofre o el camino). Pocos por sala: uno donde haya algo que mirar o un camino que marcar.

**Ambiente vivo (2026-12-23, hongos en las 14 salas; niebla solo en cuevas 1, 4, 7 y tunel del Pozo; reflejos en 2, 5 y Campamento):** `HongosVivos` (uno por sala; busca solo los `HongosLuz*` de Arte/DecoCueva, se encienden cerca y sueltan esporas al correr o pegar al lado), `NieblaBaja` (arriba a la izquierda del tramo; mide el piso y se abre al paso) y `ReflejosAgua` (sobre la superficie; tinte verde para acido). La niebla nunca sobre pinchos ni sierras: los taparia.

---

## 6q. La espiral de la cueva (2026-12-23, pedido del autor)

`InteriorCuevaEspiralEsmeralda`, entre la Cueva 5 (hoguera) y la 6. Está en `tools/salas/salas_esmeralda.py` (`espiral()`).

- **Idea:** dos caminos a la vista. El recto al este está cerrado por una reja; el pozo baja a un caracol que sale del otro lado de la misma reja. Al llegar se abre sola (`ZonaFinEspiral`) y queda abierta (`cueva_espiral_reja`): morir después cuesta cruzar el pasillo, no repetir la espiral. Viniendo de la 6 también se abre, nadie queda encerrado.
- **Recorrido:** pozo con ballesta y murciélagos → pasillo del fondo (cocodrilo, loma del hongo, ácido con péndulo, araña) → tronquitos y raíz que sube sola, con ballesta → caída a la galería → escalera del oeste → pasillo de la sierra por encima de la galería → puente detrás de la reja.
- **InteriorCueva6Esmeralda (2026-12-26, pedido del autor):** sin escalera; del piso se vuelve a subir por el primer tronquito. Contra la pared este, cerradura a la vista: `PozoHaciaLavas.tscn`, un piso que solo se rompe con la **picada** (se ve en el tutorial, se abre mucho después y va a Las Lavas). **Pendiente:** al conectarlo, sacar `TopeHastaLavas` y poner la transición.
- **InteriorCueva6Esmeralda, a oscuras (2026-12-26, idea del autor):** la única sala MUY oscura de la cueva. `OscuridadDeSala` apaga las luces en los primeros pasos y Delfrad dice "¿Por qué está tan oscuro?" (una vez por partida); los hongos se encienden solo cerca de él. De fondo, una telaraña grande extendida y cinco cortinas con capullos de techo a piso (gigantes, pedido del autor: nada de telarañas chicas mezcladas). De la araña se ven solo los ojos (`OjosEnLaOscuridad`). Cofres y estalactita con brillo leve; el atajo a Las Lavas, rojo tenue. **Aura de Delfrad** más chica y sin iluminar el fondo en toda la mina y la cueva (`Player.SmallAuraMaps`).
- **Bajada del pozo (2026-12-25, pedido del autor):** sin escalera; las repisas no se entendían al lado de ella. Ahora van alternadas de pared a pared, con pinchos (`PinchosCueva.tscn`), y no se vuelve a subir: se sale por la reja del final. Con 32 px de techo libre no se saltan pinchos: ahí castigan caer corriendo. Prueba: `probar_plataformas.gd -- espiral`.
- **La galería: encerrona de cuatro oleadas** (`scripts/world/Encerrona.cs`, reutilizable; oleadas a mano en `Rehusables/EncerronaEspiral.tscn`): 2 ratas, 3 arañas, 2 ratas + 3 arañas, 2 hongos estáticos en los balcones + `HongoJefeChico` (el jefe hongo al 60 %, solo primera fase). Se cierra la reja del oeste y se abre al ganar; ganada una vez, no se repite.
- **Secreto:** al pie del pozo, pared oeste (del lado contrario al camino), un cofre.
- **Aprendido con el péndulo:** si la bola barre siempre a la altura del cuerpo no hay ventana. Tiene que pasar por encima de la cabeza en los extremos (cadena corta y ángulo grande), y los saltos van fuera del barrido. Medirlo, no estimarlo.
- **Un atajo que se repite en cada muerte no puede tener un salto justo:** la boca del pozo quedó en 3 bloques.

## 6r. Plataformeo: aprendido de Celeste (2026-12-23, pedido del autor)

**Qué miré:** una partida completa sin comentarios (2 h 16 min) por muestreo de cuadros: un poco más de la mitad del juego a un cuadro cada 30 s, con partes de los siete capítulos, el capítulo 1 segundo a segundo y tramos del 3, el 4 y el 7. Leí enteras la charla de GDC de su director, "Designing Celeste", y "Why Does Celeste Feel So Good to Play?" (GMTK).

**1. Cada sala se cuenta en una frase.** "Trepo el bloque que se cae y salto antes de que me agarren los pinchos." Esa frase decide todo: lo que la sirve queda y se exige; lo que no, se hace fácil o se saca. Llegar al bloque no era la historia, así que lo agrandaron para que cualquiera llegue.

**2. La seguridad es la perilla del ritmo.** Más que la dificultad de cada salto, importa cuánto descanso hay entre uno y otro:
- Saltos difíciles con descansos firmes: sala lenta y tensa.
- Saltos fáciles sin descanso: una sola corrida fluida.
- Hay grados: piso firme, pared (se gasta el agarre), plataforma que se rompe (te recarga, pero te echa).
- Si el jugador llega a un piso totalmente seguro, preguntarse por qué la sala no termina ahí. Alargarla solo sirve para subir lo que se arriesga.

**3. Una pieza se enseña, se aprieta y se mezcla.** El bloque que se desliza, en el capítulo 1:

| Minuto | Sala | Qué agrega |
|---|---|---|
| 2:25 | Un bloque que cruza en horizontal | Presentación |
| 2:37 | Un bloque que sube | La misma idea en otra dirección |
| 3:02 | Dos bloques, con pinchos en el camino | Hay que saltar durante el viaje |
| 3:28 | Dos bloques seguidos, uno entra en un pozo de pinchos | Encadenar |
| 3:37 | Bloque con pinchos arriba | **Giro:** ya no se viaja parado, hay que ir colgado del costado |
| 3:58 | Resorte + bloque + plataforma que se rompe | **Mezcla** de tres piezas ya conocidas |

Entre una y otra hay salas de otras piezas: no se repite dos veces seguidas lo mismo.

**4. Salas cortas y reintento inmediato.** En el capítulo 1 casi todas entran en una pantalla y un jugador que sabe las pasa en 5 a 10 segundos. Se puede exigir mucho porque fallar cuesta segundos. Nunca hacer esperar un ciclo al empezar la sala.

**5. Varias soluciones, pero que lo imposible se vea imposible.** Si un atajo parece posible y no lo es, el jugador se encapricha y se frustra. Se corrige con geometría (subir los pinchos, alejar la repisa), no con un cartel. Los atajos para expertos quedan, mientras nadie los confunda con el camino.

**6. Enseñar sin texto.** Primero la pieza aparece donde no molesta, después donde falla barato y al final se exige. Para el que se traba, un desvío opcional con la versión simple que lo devuelve al mismo lugar; el que ya entendió ni lo ve.

**7. El premio opcional está a la vista y al costado.** Las frutillas se ven desde el camino, en un nicho con pinchos o en una repisa apartada: dificultad elegida, no impuesta.

**8. La forma de la sala.** El borde entero es roca irregular y el centro es aire con pocas piezas, de 2 a 5. Los pinchos no están sueltos: tapizan justo la superficie que rompería la idea. La salida suele quedar arriba y del lado contrario a la entrada.

**9. La zona es una canción.** Exploración tranquila, novedad que entusiasma, persecución, enfriamiento. En el sueño del capítulo 2 el director borró todos los pinchos del tramo final y mejoró mucho.

**10. También hay algo de metroidvania.** En el hotel (17:51 a 18:48) se ven la puerta con candado y la llave encerrada antes de poder agarrarla, se da la vuelta por varias salas y se vuelve a la puerta. En 18:18, cuatro interruptores en el orden que uno quiera abren la reja.

### Cómo lo traigo a nuestro juego

**Lo que no se copia:** la protagonista de Celeste salta tres veces su altura, trepa cualquier pared y hace dash en ocho direcciones. El nuestro salta 1,3 veces su altura y el dash es horizontal. Copiar sus salas no funciona; copiar el método sí. Y esto son **salas dentro de una zona**, no la zona: sigue mandando el checklist de §2.

| Regla | Valor para nosotros |
|---|---|
| Hueco cómodo, mismo nivel | hasta 96 px (3 celdas) |
| Hueco exigente | 128 px (4 celdas): es casi el tope, solo con fallo barato |
| Hueco que pide dash | 192 a 256 px, y que se note que saltando no se llega |
| Hueco que parece posible y no lo es | 165 a 185 px sin dash: **evitarlo** |
| Subida cómoda / exigente | 32 a 64 px / hasta 75 px |
| Largo de la sala de plataformeo | 1 a 2 pantallas, un solo reto entre descansos |
| Piezas por sala | 1 idea, 2 a 5 piezas |
| Fallar | devuelve al último piso firme con daño (`PozaAcido`, `PozaLava`), no a la hoguera |

**Piezas nuestras que cumplen cada papel:** plataforma que se rompe = `CrumbleFloor` con `RespawnDelay`; bloque que arranca al pisarlo = `MovingPlatform` con `StartOnStep`; resorte = `Trampolin`; ritmo = `PlataformaIntermitente`; empuje de viento = `CorrienteAire` y `Rafaga`.

**Ficha antes de construir una sala de plataformeo:**
1. La historia en una frase.
2. Qué pieza enseña, aprieta o mezcla, y en qué sala se vio antes.
3. Dónde están los descansos y de qué grado son.
4. Qué pasa si fallo y cuántos segundos pierdo.
5. Qué atajo falso puede tentar y cómo se ve que no.
6. Qué premio opcional se ve desde el camino.
7. Qué cierra en el mapa: atajo, llave o cerradura a la vista.

### Las cinco salas de prueba (2026-12-23, esperando que el autor las juegue)

`scenes/world/Mapas/Cueva1/Plataformas/CuevaSalto1` a `5`, generadas por `tools/salas/salas_plataformas.py`. Sueltas del mundo, encadenadas entre sí (1-2-3-4-5-1), con hoguera al entrar. Salen con salto simple; caer al ácido cuesta 10 de vida y devuelve a la última piedra.

| Sala | La frase | Pieza |
|---|---|---|
| 1 Quebradizas | Las raíces se quiebran: no te quedes parado | `RaizQuebradiza` (nueva, reutilizable) |
| 2 Trampolines | Elegí dónde y cuándo caer; al final, rebotar esperando que se aleje la sierra | `Trampolin` |
| 3 Raíz viajera | Saltá la piedra que se cruza y volvé a caer en la raíz que sigue viaje | `RaizElevadora` en horizontal |
| 4 Péndulos | Mirá antes de pisar: el puente no te deja esperar | `PendulumTrapBosque` + quebradizas |
| 5 La vuelta | La salida y el cofre se ven tras la reja; se llega por arriba y se abre desde el otro lado | mezcla de las anteriores |

- **Medido con el piloto (`tools/salas/probar_plataformas.gd`):** saltar por debajo de un péndulo casi no tiene ventana, porque la cabeza sube justo a la altura de la bola. Los saltos van fuera del barrido y debajo se pasa corriendo.
- **Una plataforma que se rompe sobre ácido tiene que ser `AnimatableBody2D`:** si es estática, `AcidPool` la toma como piso firme y te devuelve sobre el aire.

### La sala difícil de trampolines (2026-12-24, esperando que el autor la juegue)

El autor probó la 2: le gustó la idea y le pareció "super fácil". Por qué lo era: se puede rebotar en el lugar sin límite, hay piso firme después de cada salto y el aire frena en seco. Sumar pinchos no arregla eso; hay que sacar el tiempo para pensar.

`CuevaSalto6_Sombra`: la `SombraPerseguidora` repite el recorrido 1,15 s atrás, casi lo mismo que dura un rebote de 600. **Rebotar dos veces quieto en el mismo trampolín es golpe.** Recorrido: dos limpios, ventana de espinas en lo alto del arco, péndulo, piedra de descanso, trampolín que se mueve (se lo persigue dos rebotes), zigzag cruzándose con la sombra y ventana angosta final. Cofre al costado, sobre la piedra.

- **Pieza nueva:** `TrampolinRaiz` (trampolín sobre raíz flotante; con `AutoPatrol` se mueve). No cuenta como piso firme.
- **La sombra va en dos zonas** que dejan afuera la entrada y la piedra: ahí se descansa, y al caer arranca de cero.
- **Ventana entre dos trampolines:** centrarla en lo alto del arco. Con la parte baja 20 px más arriba no pasaba nadie.
- **Medido con el piloto (`tools/salas/probar_sombra.gd`):** sin golpes, 18 de 98 combinaciones de momento de salida y esperas en la primera mitad; cerca de 1 de cada 8 en la segunda.

**Alargada el mismo día (al autor le gustó; pidió el triple, arte de hongos y una galería para un jefe):** de 2 a 6 tramos, 5824 px, con una piedra firme entre tramo y tramo y hogueras al principio, a un tercio y al final.

| Tramo | Problema | Pasadas sin golpe del piloto |
|---|---|---|
| 1 | Ventana de espinas y péndulo | 11 de 78 |
| 2 | Hongo que se mueve, zigzag con la sombra, ventana | 12 de 103 |
| 3 | Tres sierras que suben y bajan por el arco | 9 de 48 |
| 4 | Bajada: esperar la caída para pasar bajo la espina | 16 de 52 |
| 5 | Chimenea en zigzag con una sierra que la recorre | 13 de 32 |
| 6 | Dos hongos a destiempo y ventana angosta | 38 de 180, rebotando dos veces en uno de los dos |

- **Piezas nuevas:** `HongoTrampolin` (quieto) y `HongoTrampolinMovil` (sombrero redondo = se mueve). Se aplastan y sueltan esporas al rebotar. Reemplazan a `TrampolinRaiz` en esta sala.
- **`CuevaSalto7_Galeria`:** arena vacía para el jefe pendiente, 42 celdas de piso plano y repisas. Es escena aparte porque `BossFogWall` se cierra al cargar la escena.
- **La demora de la sombra cambia por tramo:** 1,15 s; en la chimenea 1,4.
- **Salas de más de ~5000 px:** el fondo pintado se termina; se repite espejado con `FONDO_EXTRA` en el módulo de salas.

## Pendiente: personalidad de las salas de llaves de la cueva (2026-12-26)

El autor dio por buena la primera zona; falta darle personalidad a las seis salas de llaves. Nada empezado.

**Idea del autor:** como cada enemigo es ÚNICO, las salas de llaves que todavía no se trabajaron llevan **bandidos que aún no se usaron**, con ataques nuevos pensados para cada sala. Falta elegir los bandidos y diseñar los ataques.

**Ideas propuestas por Claude (sin aprobar, hechas sin mirar las salas):**
- **Roja 1, Galería — la despensa de la araña:** capullos colgando; si corrés por debajo, alguno se abre y cae una araña. "Ese se movió."
- **Roja 2, Pozo — el pozo que respira:** bocanadas de aire caliente, con aviso, que dan un salto más alto. Conecta con Las Lavas.
- **Verde 1, Campamento — se fueron hace un minuto:** fuego prendido y nadie; al agarrar la llave vuelven los bandidos por la entrada.
- **Verde 2, Chimenea — el que no llegó:** restos de otro escalador durante la subida; arriba está él, a un metro de la llave.
- **Violeta 1, Cubos — la máquina antigua:** runas y notas al pisar los cubos; todos encendidos abren el paso.
- **Violeta 2, Raíces — está viva:** las raíces se apartan y se cierran detrás; anticipa la zona de Raíces.
