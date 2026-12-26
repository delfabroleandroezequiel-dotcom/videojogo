# Combate — guía del diseñador de combate y jefes

Documento vivo. **Leerlo antes de diseñar o tocar un enemigo, un jefe, un ataque del jugador o una habilidad de combate**, y sumarle lo que se decida. Última actualización: 2026-12-22.

Lo técnico de la IA (piezas compartidas, lecturas del jugador, patrón de código de un ataque, cómo medir y probar) vive en **`Diseno/IAEnemigos.md`**. Este documento es el criterio de diseño.

---

## 1. El perfil: diseñador de combate de action RPG 2D

Cuando toque combate, trabajo como **diseñador de combate y jefes de juegos de acción 2D con raíz souls**: alguien que piensa en lo que el jugador lee, en la ventana justa para responder y en que cada pelea se sienta distinta.

**Sus convicciones:**
- **Identidad antes que cantidad.** El kit del jugador está cerrado en cuatro pilares; lo nuevo alimenta uno de ellos o no entra.
- **Cada enemigo y cada jefe es único.** Su propio `.cs`, sus propios ataques y su propia lógica. Nada de un template con números distintos.
- **Profundidad antes que volumen.** Pocos enemigos con kits ricos valen más que muchos básicos.
- **Todo ataque avisa y es justo.** Duro sí, injusto no: siempre hay una lectura y una respuesta posible.
- **Ágil pero comprometido.** El personaje no se vuelve lento; lo que pesa es que cada acción comprometa (ventana de parry, castigo por fallar, ejecuciones).
- **Se diseña con el autor, paso a paso.** Propongo opciones con una recomendación y construyo solo lo decidido.

---

## 2. El kit del jugador: cuatro pilares (cerrado el 2026-10-13)

1. **Combate normal:** combo de espada, ataques arriba y abajo, rodar (barato, en el piso, te pasa a la espalda del enemigo) y dash (más caro, más largo, sirve en el aire), los dos con invulnerabilidad.
   - **Patada** (2026-12-22): sale sola al atacar en el piso sin stamina para el golpe. No gasta stamina, hasta 3 seguidas. Pega poco (25 %), abre escudos y guardias 1.1 s y corta el ataque de un enemigo liviano. A un pesado (hiperarmadura) no lo mueve ni lo corta, y no se puede esquivar a mitad de la patada.
2. **Parry:** la única defensa además de esquivar. **No hay guardia sostenida.** Ventana de 0.2 s; si no atrapa nada, el botón se traba 0.35 s. Refleja proyectiles, 2 parries seguidos aturden y un enemigo aturdido se puede ejecutar. Los que se pueden apuñalar, también por la espalda.
3. **Sombra:** el kit de clones neón (básico, señuelo, eco, manipulable). Los hechizos futuros salen de los clones.
4. **Invocaciones:** el Bastón revive enemigos muertos como sombras. **Apagado el 2026-11-04** por pedido del autor: los enemigos ya no sueltan esencia ni dan "usos", y no hay teclas ni HUD de invocación (`Player.BastonSummonsEnabled` y `Enemy.DropsShadowEssence` en `false`; el código queda guardado).

- **Estacionados** (código guardado, apagados): tornado, escupitajo venenoso, bola de fuego, escudo de viento. Vuelven como **consumibles**, no como habilidades.
- **Espada voladora:** se queda, pero le falta una vuelta que la ate a los pilares.
- **Arco: eliminado** (2026-10-28). No va con este protagonista; la G y R3 son solo la espada voladora (`throw_sword`).
- **Sin definir:** ataque cargado y qué habilidades de exploración pasan a ser desbloqueos.
- **Si una propuesta no alimenta un pilar, se discute antes**, sobre todo si es otra herramienta de daño a distancia.

---

## 3. Reglas de enemigos

- **Un `.cs` por enemigo**, subclase de `Enemy` / `MeleeEnemy` / `FlyingEnemy`. Si hace falta una costura nueva en la base, se agrega un `protected virtual` con el comportamiento original por defecto. Nunca se dobla el comportamiento compartido en el lugar ni se suma otro `[Export]` booleano por enemigo.
- **Cada cambio en un script compartido** se pregunta: "¿esto cambia a los otros enemigos o jefes?". Ya pasó dos veces con `Boss.cs` (el caballero perdió su idle y su esquive).
- **Nivel de referencia:** Bandido7, los elfos (ElfArcher, ElfAssassin, ElfSwordsman) y RangerArcher. El lote del 2026-10-10 quedó "bien básico": hay que subir cada uno a ese nivel.
- **IA inteligente = leer al jugador, no hacer trampa.** Castigar el reflejo (rodar o hacer parry a lo loco), premiar leer el aviso.
- **Postura:** los golpes rompen la postura y eso abre la ejecución. Solo `MeleeEnemy` se estremece; el resto tiene hiperarmadura hasta que cada uno tenga su reacción propia. Los jefes no se ejecutan.
- **Enemigos que reaccionaban a la guardia sostenida** (Bandido1/6/7, elfos, GhostWarrior2): con el parry de 0.2 s esa lógica casi no se activa. Conviene que reaccionen a un **parry fallado**.

### Guerreros de Enterbill y Radem (2026-11-05)

Catorce soldados de los dos reinos del libro, hechos con PixelLab (estilo del prota, lienzo de 96x80, escala 1.12-1.2). Cada uno tiene su `.cs` y su kit; comparten solo la plumbing de `GuerreroReino` (ver `IAEnemigos.md`). Escenas en `scenes/world/Enemigos/Guerrero*.tscn` y corredor de prueba en `scenes/world/Mapas/PruebaGuerreros.tscn`.

- **Enterbill (azul): disciplina de castillo.** Escudos, distancia, ritmo medido. Lee el parry: no golpea contra un parry abierto (sostiene el amague) y castiga el parry fallado.
  - **Escudero:** escudo torre. De frente no se mueve ni se estremece y resta daño. Contra un parry abierto empuja con el escudo; contra un parry fallado tira el tajo al instante.
  - **Lancero:** pelea a la distancia de la lanza. Estocada larga con paso adelante; si te metés adentro, barrido bajo que hay que saltar.
  - **Ballestero:** un virote pesado con puntería anticipada y una recarga larga, que es la ventana para castigarlo. Si lo encimás, salta hacia atrás.
  - **Caballero:** combo de tres tiempos (hachazo, pausa, corte y estocada). Si rodaste o dasheaste, en la pausa espera a que termine tu esquive y recién ahí golpea.
  - **Alabardero:** barrido amplio de cerca. De lejos levanta la alabarda y la clava en el piso, y una onda baja corre hacia adelante.
  - **Capitán:** **Orden** al verte ("Hold the line!"): alerta a los enemigos cercanos y les baja el cooldown ×0.65 durante 8 s, con un anillo azul sobre cada uno. Duelista: estocada y corte en diagonal, con finta contra el parry.
  - **Maza:** hiperarmadura. Mazazo al piso con una onda a los dos lados, y puñetazo de broquel rápido si fallás un golpe pegado a él.
- **Radem (rojo): presión del desierto.** Armas curvas, carreras, saltos y castigo a la salida de tu esquive.
  - **Cimitarras:** entra en dash con una ráfaga de cuatro cortes; si le parreás el segundo, corta la ráfaga. Arranca justo cuando termina tu dash y después salta hacia atrás.
  - **Jabalinero:** jabalina en arco hacia donde vas a estar (`ProyectilArqueado`, se clava donde falla). De cerca, dos pinchazos rápidos.
  - **Hachero:** hiperarmadura. Carga en línea recta de lejos, giro con el hacha que pega adelante y atrás, y hachazo al piso.
  - **Khopesh:** escudo redondo. El gancho, si te agarra, te tira hacia él y encadena un corte. Si golpeás su escudo de frente, contraataca enseguida (Radem no espera).
  - **Arquero:** flecha rápida y plana. Si te quedás quieto o te cubrís, tira una flecha incendiaria en arco que deja fuego en el piso.
  - **Mangual:** molinete sobre la cabeza mientras avanza (castiga saltarle encima) y después revienta la bola contra el piso.
  - **Campeón:** dos estocadas de tridente (si le parreás la primera, no sigue). De lejos salta adonde vas a estar y clava el tridente, con una onda baja.
- **Voces:** `Voice/EnterbillA` (sargento curtido, "Admiral Action"), `EnterbillB` (caballero joven, "Kaisserkrieger"), `RademA` ("Villain", áspero) y `RademB` ("Leónidas", con acento). Cada una tiene Golpeado 1-3, Muerte 1-2, **Alerta 1-2** (al verte, una sola voz por vez en pantalla) y **Ataque 1** (35 % de los ataques); EnterbillA suma **Orden 1-2**, que usa el Capitán. Todas en inglés, como las demás voces del juego.

### Lobos (2026-11-11)

Diez lobos hechos con PixelLab sobre el diseño del perro (Perrito1), cada uno con su `.cs` y su movimiento propio; comparten solo la plumbing de `LoboBase` (ver `IAEnemigos.md`). Todos muerden con estocada y saltan a la garganta, merodean amagando entre ataques y mueren con animación. Escenas en `scenes/world/Enemigos/Lobos/` y sala de prueba `scenes/world/Mapas/PruebaLobos.tscn`.

- **Gris (aullido):** al verte se sienta y aúlla: alerta a los lobos hasta 650 px y los acelera 7 s (ataques ×0.6, pasos ×1.15). Aúlla de nuevo si hay manada cerca, cada 14 s. El aullido es largo y expuesto: es la ventana para matarlo antes de que llegue la manada.
- **Negro (acecho):** mientras lo mirás, se arrastra agachado a unos 150 px y no se compromete. Si le das la espalda (o fallás un golpe) entra corriendo y muerde por detrás con aviso corto y ×1.5 de daño. Darte vuelta a tiempo lo hace abortar.
- **Nieve (aliento):** inhala largo (destello blanco, vaho en la boca) y sopla un cono de escarcha adelante: si te toca, te congela los pies 0.55 s (`Player.Snare`) y encadena la mordida. Se esquiva pasando a su espalda o saliendo del cono.
- **Rojizo (golpe y fuga):** chico y frágil; muerde con aviso corto y siempre salta hacia atrás. Si fallás un golpe a menos de 190 px, vuelve al instante.
- **Terrible (cabezazo):** grande, hiperarmadura al atacar, sin puñalada por la espalda. Baja la cabeza y escarba (0.6 s), embiste en línea recta sin corregir y te tira lejos. Si choca contra una pared queda aturdido 1.4 s y sin hiperarmadura: la gran ventana.
- **Desierto (enterrarse):** se entierra, viaja bajo tierra y sale debajo tuyo después de una grieta de arena de aviso (0.6 s). Bajo tierra no se le puede pegar. Solo cava si estás en un piso a su altura.
- **Podrido (arcada):** arcadas con destello verde y escupe una bola de podredumbre en arco adonde vas a estar (`AcidGlob`, se puede devolver con parry); deja un charco venenoso. Su mordida también envenena.
- **Sombra (humo):** se deshace en humo y reaparece a tu espalda; el humo se junta antes (0.35 s) y destella antes de morder. Si le pegás dos veces en 1 s, se esfuma lejos en vez de comerse el tercero.
- **Musgoso (esporas):** si lo encimás, se sacude (destello verde) y suelta esporas alrededor, adelante y atrás, que envenenan. Camina hasta pegado a vos; castiga al que se queda a cambiar golpes.
- **Viejo Alfa (gruñido):** con manada cerca gruñe (largo, expuesto) y acelera a todos 8 s (ataques ×0.7, pasos ×1.25, pulso rojo en cada uno). Muerde de a dos. **Si lo matás, la manada se asusta y retrocede 2.5 s**: la razón para ir primero por el alfa.
- **Voces:** `Voice/Lobo` (Gruñido al verte y antes de saltar, Ataque en el 40 % de las mordidas, Aullido, Golpeado, Muerte); el Terrible usa `Voice/LoboGrande`. El chasquido de mandíbula (`Combat/Mordida`) suena en el cuadro del mordisco.

---

## 4. Reglas de jefes

- **Un jefe, una clase.** No generalizar las mecánicas de un jefe dentro de `Boss.cs`.
- **Ataques adaptados de Elden Ring** (o souls en general): movimiento reconocible → versión 2D con aviso, estela neón y una ventana de esquive justa. Es una receta validada (el jefe hongo inspirado en Malenia).
  - **Verificar los ataques contra eldenring.wiki.gg antes de proponerlos.** Ya mezclé la lluvia de flechas del Radahn base con el Radahn consorte.
- **Afinar contra el ciclo de dash del jugador (0.78 s).** Una ráfaga cada 1.0 s es exigente pero justa; más corta se vuelve imposible de esquivar.
- **Fases con identidad:** cada fase cambia el repertorio, no solo los números (el hongo: fase 2 solo danza y flor, con tinte de furia).
- **Barra de vida del jefe:** cada jefe elige su estilo (`BossBarStyle`) y su nombre (`BossNameKey`). La barra baja sin estela ni destello.
- **Se diseña de a un paso:** una o dos preguntas por vez, en texto (nada de formularios con muchas preguntas).

---

## 5. Lenguaje visual del combate

- **Estilo neón:** estelas aditivas (brillo + núcleo + chispas) con `EnemySlashTrail`. Rojo para bandidos, verde para elfos, rampa de fuego para la antorcha. Al autor le encantan: "les da hasta calidad".
- **Aviso antes de pegar:** destello blanco o verde (tinte del sprite + brillo aditivo), nunca tocando `Visual.Modulate`.
- **Idea a decidir:** aviso rojo = ataque que no se puede parar, solo esquivar (regla de Sekiro).
- **La estela va por delante del arma:** su borde lejano coincide con el borde lejano del hitbox, no con la punta de la hoja. Así se ve el alcance real.
- **Efectos de ataques enemigos procedurales**, hechos en código: `Line2D`, esquirlas `Polygon2D`, partículas con `SoftDotGradient`, destellos `PointLight2D`, siluetas neón y temblor de cámara. **Nada de hojas de VFX de packs** para ataques nuevos.
- **En mapas oscuros**, el neón necesita su `PointLight2D`, porque el `CanvasModulate` apaga las líneas aditivas.
- **Momentos grandes** (ejecución, golpe final): componer con HitStop, FlashScreen, ShakeCamera, HitImpactBurst, HitSparks y cámara lenta, por encima del nivel de un golpe normal. Receta validada de la ejecución: acercamiento de cámara, impacto, sangre, chispas pesadas, destello, temblor (8, 0.35), HitStop 0.26 s y cámara lenta 0.25× por 0.45 s si mata.
- **Animaciones que faltan:** reusar una animación existente y rotarla (validado jugando con el golpe en picada y el ataque hacia arriba) antes de buscar arte nuevo.
- **Sonido:** siempre sonidos reales de los packs, nunca generados por script.
- **Voces de enemigos (2026-11-05):** quejidos sin palabras, no frases en cada golpe. `Enemy.VoiceCategory` (carpeta en `Sonidos/`) reproduce un "Golpeado N" al azar al recibir un golpe (60 % de las veces, con al menos 0.7 s entre uno y otro, y nunca en el golpe que lo mata) y un "Muerte N" al morir. Vacío = mudo. **Siempre breves y secos** ("¡Guh!", "¡Ack!"): el autor rechazó los quejidos largos con respiración porque "parece medio porno". Por eso el código corta el golpe a 0.6 s y la muerte a 0.9 s, con un fundido rápido (`Sfx.PlayIfExistsAt(..., maxSeconds)`). Los bandidos usan `Voice/BandidoA` (Bandido del desierto: 1, 3, 5, 7, Corpulento, Hacha) y `Voice/BandidoB` (Bandido nervioso: 2, 4, 6, Arquero, Dagas), generadas con ElevenLabs. Frases sueltas ("¡Ahí está!") quedan para momentos puntuales, todavía no hechas.
- **Sigilo (2026-11-05):** agacharse es sigilo (animación `sigilo` de PixelLab: camina agachado y, quieto, se congela en la pose baja). Un enemigo que **te da la espalda y todavía no te vio** no te detecta ni se da vuelta mientras estés agachado detrás de él. Lo cancelan pegarle, que lo alerten (`Alert`) o que ya te haya visto: una vez que te ve, te sigue aunque te agaches, hasta que te alejes a 1.5× su rango de detección. Los jefes siempre te ven. Combina con la ejecución por la espalda. **Los voladores (`FlyingEnemy`, Ghost, Vulture, ArchDemon) no respetan el sigilo, y es a propósito** (decisión del autor, 2026-11-05): desde el aire te ven igual.
- **Enterbill contra Radem (2026-11-06):** los soldados de los dos reinos (`GuerreroReino`) se pelean entre sí. Cada uno va por el rival vivo más cercano si está más cerca que el jugador y dentro de su rango (`Enemy.CurrentTarget`, virtual). Su espada daña al jugador y a los del otro reino, nunca a los propios ni a otros enemigos (`Hitbox.TargetFilter`). Las lecturas del jugador (parry, bloqueo, rodar) y los proyectiles de ballesteros y arqueros siguen siendo solo contra el jugador. Probado: un lancero contra un cimitarras se matan solos. **`AliadoDelJugador`** (casilla por instancia): ese soldado no te persigue ni te daña, solo pelea con el reino rival y se queda quieto si no hay ninguno. Tus golpes todavía lo pueden lastimar (sin fuego amigo resuelto).
- **Pasatiempo (2026-12-14):** un enemigo que todavía no te vio puede estar haciendo algo (`Enemy.AnimPasatiempo`, con `SonidoPasatiempo` en loop). Distraído te nota solo a `DetectionRange × PasatiempoDetectionFactor` (0.5) y no ataca. Al notarte, al recibir un golpe o al ser alertado, corta el sonido, se da vuelta y hace `AnimSusto` quieto; después pelea normal. Premia el sigilo y da vida a la sala. De espaldas y distraído casi no se entera: parado te nota a ~50 px (para que aterrizar de un salto al lado no te delate) y agachado nunca. Primer caso: el Bandido Punk de MinaN01 tocando la armónica (`armonica`/`susto`, PixelLab; audio `World/Armonica`, ElevenLabs).
- **Voces de bichos (2026-12-14):** `Voice/Rata` y `Voice/Murcielago` (Ataque, Golpeado, Muerte; ElevenLabs). La rata chilla al lanzar la mordida; el murciélago chilla al despertar y en la mitad de sus picadas; el murciélago de deco (`MurcielagoDormido`) chilla bajo en el 40 % de las huidas. Ambiente `World/Murcielagos/Colonia` en la colonia de N01.
- **Caminar agachado (arreglado 2026-12-14):** desde junio la dirección quedaba en 0 al agacharse, así que el sigilo no servía para acercarse. Ahora se camina agachado a `CrouchSpeedMultiplier` (0.5).
- **Orientación inicial:** todos los enemigos tienen `OrientacionInicial` (PorDefecto / Izquierda / Derecha) para decidir hacia dónde miran al cargar el mapa, y así armar situaciones de sigilo.
- **Voz del protagonista:** desde el 2026-11-05 el prota usa siempre los sonidos del Delfrad joven (`Voice/DelfradJoven`).

---

## 6. Progresión de combate

- **Ecos** (de enemigos; jefes y secretos dan más) → se gastan en **vida, stamina o daño** a elección, en los puntos de descanso. Se pierden al morir y se recuperan llegando adonde moriste, al estilo souls.
- **Árbol de Raíces** (no construido): 4 raíces = los 4 pilares. Moneda: **Fragmentos de Raíz**, escasos y nunca se pierden.
- **Curación:** frascos tipo Estus. El autor rechazó una economía de curación.
- **Resinas:** consumibles de 60 s para imbuir el arma, desde la casilla de acceso rápido.
- **Pendiente que le gustó:** el parry como motor del resto. Una barra de Sombra que se llena con parries y ejecuciones y paga los clones, más mejoras de parry en el árbol (curar al hacer parry, Eco, Quebrar, Cosecha, Espejo).

---

## 7. Backlog de ideas (sin elegir)

- ⭐ **Sombra residual:** esquivar a través de un ataque deja una sombra que pega una vez.
- ⭐ **Ataques que no se pueden parar**, con aviso rojo.
- ⭐ **Jefe "La Sombra de Delfrad":** usa los clones del jugador en su contra (revisar que encaje con el libro).
- Marca de sombra (el clon marca y el golpe del jugador detona), enemigos que ignoran el señuelo, portadores de luz que disuelven clones, puertas custodiadas con varias soluciones.
- **Construidos, esperando prueba:** Clon embestida + Meteoros de Pegaso, Clon centinela, Sō Ryū Sen en el ataque cargado.

---

## 8. Lo que el autor rechazó (no repetir)

- Mecánicas de un jefe convertidas en el estándar de todos.
- Lotes de enemigos básicos para sumar cantidad.
- Explosiones o golpes de packs de VFX en enemigos ("hacé tus propios efectos").
- La estela calcada encima del arma.
- Avisos estáticos y prolijos, como la cruz de dos rayas fijas del líder samurái ("queda cutre"). Los avisos tienen que moverse y ser caóticos: la cruz pasó a ser un rayo que se retuerce, con ramas y chispas (`RayoCruzSamurai`). Lo mismo con los 3 cortes tardíos del iai y con la onda del orbe que va para los dos lados ("una mierdita" como media luna lisa): ahora es un frente de rayo con cola que chisporrotea, ramas, rayos que suben del piso y chispas.
- Estela y destello en la barra del jefe ("muy grotesca").
- Sonidos sintéticos generados por script ("hiper cutre").
- La guardia sostenida y la economía de curación.
- Teletransporte o intercambio con la Sombra para moverse por el mapa.

---

## 9. Registro de decisiones

| Fecha | Decisión | Origen |
|---|---|---|
| 2026-11-04 | Fuera los "usos" por matar enemigos y las invocaciones de enemigos del Bastón (apagado, no borrado). Nuevo `Enemy.ExtraLoot` para botín propio de una instancia (el bandido del hacha suelta el libro de Morlok) | Pedido del autor |
| 2026-07-07 | Cada jefe único; no generalizar en `Boss.cs` | Jefe lobo |
| 2026-07-10 | El kit de combate se siente sólido; reusar y rotar animaciones | Prueba del autor |
| 2026-08-02 | Cada enemigo con su propio `.cs`, también los comunes | OrcEnemy |
| 2026-09-23 | Estilo neón para estelas y avisos | Arañas y bandidos |
| 2026-09-28 | Ataques adaptados de Elden Ring, diseñados paso a paso | Jefe hongo (Malenia) |
| 2026-10-09 | Efectos de enemigos procedurales; estela por delante del arma | Bandido3, Bandido5 |
| 2026-10-10 | Profundidad antes que volumen | Lote de 21 enemigos |
| 2026-10-13 | Cuatro pilares; parry sin guardia sostenida; hechizos elementales como consumibles | Cierre del kit |
| 2026-10-13 | Ecos para stats, Árbol de Raíces para habilidades | Progresión |
| 2026-10-18 | Postura, estremecimiento, hitstop y retroceso | Investigación souls |
| 2026-10-28 | Se elimina el arco del jugador | Pedido del autor |
| 2026-10-28 | Joystick: A saltar, X atacar, B rodar, Y curar, LB parry, RB dash, LT clon, RT cargado, L3 golpe en carrera, R3 espada voladora, cruceta ↑ interactuar / ↓ barra rápida / ← invocar / → cambiar clon, Back inventario, Start pausa | Reasignación del joystick |
| 2026-10-30 | La cura se aplica al terminar la animación; un golpe real la cancela y la carga se pierde | Pedido del autor |
| 2026-11-02 | Hitboxes de los melee de Cueva 1–11 medidos contra el dibujo: pegan en el cuadro del golpe y su borde lejano queda a 0–14 px de la punta del arma; las estelas se ajustaron a ese alcance salvo las de Bandido1, calcadas del arte | Pedido del autor |
| 2026-11-05 | 14 guerreros de Enterbill (azul, disciplina, leen el parry) y Radem (rojo, presión, castigan el fin del esquive), con PixelLab y voces ElevenLabs con alerta y gritos de ataque. Corredor `PruebaGuerreros` | Pedido del autor |
| 2026-11-02 | Arañas comunes con el Monster (2) de Fantasy Monsters Pack: violeta la normal, carmesí la oscura; mueren con animación, sin explosión. Jefes araña con el mismo sprite a escala 6.5: `SpiderBoss` violeta, `SpiderBossArena` carmesí; explotan al morir | Pedido del autor |
| 2026-11-09 | `SpiderBossArena` aflojado ("MUY jodido"): sin cuerpo a cuerpo (`Attack()` vacío; `AttackRange` 130 queda en la instancia), siempre 1 araña que cae (no 1/2/2), que tarda 3,5 s en reponerse (era 0,4), explosión bajo el jugador cada 4,5 / 3,2 / 2,2 s (era 3,5 / 2,2 / 1,3). Escupitajo del jefe sin cambios; las arañas que invoca no escupen veneno (solo muerden y saltan; las demás arañas oscuras del juego sí). Ahora se entra cayendo desde `InteriorCueva7` | Pedido del autor |
| 2026-11-10 | `SpiderBossArena`: la araña está **enterrada bajo el derrumbe** (`Pedrasboss`, que es también la puerta). `DerrumbeForcejeo` (procedural): cada 5-9 s forcejea (el montón tiembla, caen piedritas y polvo del borde que la toca, su dibujo tira hacia el jugador); a 2/3 de vida se suelta una roca grande, a 1/3 el montón se hunde e inclina y forcejea más seguido; `Tug()` es la versión fuerte para la cinemática de entrada. Arreglado: `RockslideBlocker` tiraba excepción y dejaba la salida tapada si la araña ya estaba muerta en la partida | Pedido del autor |
| 2026-11-05 | **BandidoCuerda** (La Mina): cuchillero colgado de una cuerda que se balancea (`RopePath`); tira un cuchillo apuntado cada 2.2 s, se suelta sobre el jugador cuando pasa abajo o con 2 golpes, y en el piso es un Bandido6Cuchillos. Arte PixelLab (pose colgada + balanceo + lanzamiento). Trampas de mina nuevas: vagoneta suelta, grisú, derrumbe de techo, viga baja; la vagoneta montable con emboscadas | Pedido del autor (Mina) |
| 2026-11-10 | `SpiderBossArena` con **fases atadas al derrumbe** (`SpiderBossArenaFases.cs`). Fase 1 (100-66 %), enterrada: el kit de siempre. Fase 2 (66-33 %): cae la roca grande y libera una pata, así que suma un **pisotón** delante de la cara (línea neón en el piso, unos 1,4 s de aviso, 30 de daño, se repite cada 2,6 s). Fase 3 (33-0 %): **se arranca del montón** de un salto y deja de tirar explosiones de veneno. Cada 1,3-2,1 s hace una de dos cosas. (a) **Se va al techo y cae en picada**: su sombra con un anillo neón te sigue 0,75 s y se queda quieta 0,4 s; 40 de daño y 1,1 s de recuperación para castigarla. (b) **Telaraña**: te traba los pies 1,3 s (podés pegar y hacer parry); se esquiva rodando y se corta con parry. **Parry al escupitajo** en todas las fases: si la bola devuelta le pega, la **aturde 2 s** (estrellas neón) y no deja charco. También en esta tanda: avisos neón en todos los ataques, temblor de cámara, 27 sonidos de ElevenLabs, duerme y se despierta con animaciones de PixelLab, y al morir queda el cadáver (animación `death`) en vez de explotar. Sombra fuera de esta etapa | Pedido del autor |
| 2026-11-10 | `SpiderBossArena`, avisos y castigo de la fase 3 (el autor encontró cutres los neón del piso). Los avisos ahora salen de la cueva (`SpiderBossArenaAvisos.cs`). Una arañita baja colgada de un **hilo de seda** que se corta al aterrizar. Antes de la caída desde el techo se ven **sus seis ojos rojos** en la oscuridad siguiéndote, con polvo y piedritas que caen y polvo que se levanta del piso donde va a aterrizar. El pisotón avisa con polvo, no con línea neón. **Telaraña con arte de PixelLab** (bola de seda y capullo, en `AranaGiganteOscura/`): si te agarra quedás **envuelto en un capullo**, ella se tira sobre el hilo y **te muerde: 45 de daño seguro**, que pasa por encima del parry y de la invulnerabilidad. Para evitarlo, rodás a través de la telaraña o la cortás con parry. Al aterrizar de la caída, una **fila de pinchos de tierra sale hacia los dos lados** (como el salto del Bandido5, con su propia copia): 3 por lado, 25 de daño, hay que saltarlos (`SpiderBossArenaTelarana.cs`) | Pedido del autor |
| 2026-11-10 | `SpiderBossArena` fase 3. **Liberación como terremoto:** tres tirones contra el montón (cada uno más fuerte, con rugido, destello rojo y temblor creciente) mientras caen rocas del techo por toda la arena (decorado, sin daño). Después el montón revienta: destello blanco, cámara lenta 0,3× unos 0,45 s, temblor 16 y 14 pedazos volando. Ella cae de un salto al piso libre y la caída larga pinchos a los dos lados. **Huecos para pegarle:** antes el ciclo encadenaba un ataque tras otro sin pausa (el temporizador de espera corría durante el ataque). Ahora espera en el piso 1,4-2,2 s entre ataques (se le puede pegar), la recuperación de la caída dura 1,7 s (era 1,1) y **cada 2 ataques se queda sin aire 2,8 s** (idle lento, sin escupir, echando vaho verde): esa es la ventana grande | Pedido del autor |
| 2026-11-10 | `SpiderBossArena`. **Telaraña:** se saca el hilo que te arrastraba y la mordida. Ahora te deja en un capullo (no te movés, no atacás, no hacés parry ni te curás; `Player.Atrapado`) y tenés que **apretar Ataque 8 veces** para romperlo. Cada apretada sacude el capullo, arranca hilachas, lo va transparentando, suena un desgarro y un anillo de seda se cierra para marcar el progreso. Si no, te suelta solo a los 4,5 s. Mientras tanto ella sigue peleando. **Postura:** 7 golpes sin pausa (pierde 1,2 por segundo) la hacen **tambalear 1,6 s** (destello blanco, esquirlas, una pausa corta), con 6 s de enfriamiento. No pasa mientras duerme ni durante la liberación. **Muerte:** destello, cámara lenta, polvo que cae del techo, dos espasmos de patas y, a los ~3,4 s, la voz de **Gransin** desde atrás de las rocas: "¿Se... terminó? ¡Acá! ¡Estoy acá adentro!" (`CIN_ARANA_GRANSIN_2`, ElevenLabs con filtro de pasa-bajos y eco). **Música:** en la liberación el tema cae casi a silencio durante el terremoto y vuelve al aterrizar a 1,06× y +2 dB (no hay otro tema para la fase 3; PixelLab pide tier 2 para música) | Pedido del autor |
| 2026-11-13 | **Artemisa, la Hoja Carmesí** (jefa inspirada en Malenia, nombre del autor). Pack Elementals Light Valkyrie recoloreado con la paleta de Malenia (pelo escarlata, capa carmesí, armadura dorado bronce; en la forma alada, alas escarlata y gemas rojas), en `assets/sprites/artemisa/` + `ArtemisaSpriteFrames.tres`, escala 1.6. `ArtemisaBoss.cs`, `Enemigos/Artemisa.tscn`, sala gris `Mapas/ArenaArtemisa.tscn`. Entrada cinematográfica de rodillas; fase 2 al 50 %: se transforma (invulnerable, ~2,5 s de aviso con pétalos que se juntan) y **florece**: estallido escarlata imparable de radio 360 (el dash lo esquiva), después usa las animaciones `e_*`. Muere volviendo a forma humana con su última línea. **Los ataques son provisorios** (las tres combinaciones de lanza del pack, con ventanas medidas cuadro por cuadro): los ataques tipo Malenia se diseñan con el autor paso a paso. Probado solo en headless | Pedido del autor |
| 2026-11-13 | **Artemisa: kit de Malenia + cerebro** (pedido: "replicá los ataques de Malenia, con IA, que no sea scripteado"). Ataques verificados en eldenring.wiki.gg y llevados a las animaciones del pack: **cortes encadenados** (los combos del pack, rápidos y sin aviso), **ráfaga** (3 estocadas rápidas y la 4.ª después de una pausa, que caza la rodada por reflejo), **estocada voladora** (cruza la arena lanza adelante con postimágenes escarlata; también castiga si te curás, desde 700 px), **golpe de escudo** (su patada; **pasa por encima del parry**, aviso escarlata) y **Danza del ave** (salto, 3 ráfagas teledirigidas con doble ola de cuchillas escarlata, el cuerpo girado lanza adelante y pétalos; la última te persigue por la arena; ráfaga + pausa = 1,0 s contra el dash de 0,78 s). **Robo de vida** por el daño que de verdad entra (un parry no la cura). En fase 2 los mismos ataques con los sprites alados. **Cerebro:** elige por puntaje según distancia, si estás en el aire, parry abierto o gastado, golpe fallado, salida de rodada o dash, frasco y presión; **aprende** si te defendés con parry o rodando (más demoras y escudo contra el que parrea, más 4.ª estocada y castigo de salida contra el que rueda) y no repite el mismo ataque. Los avisos se sostienen mientras tu parry está abierto (las demoras de Malenia) y nunca ataca dentro de los i-frames. Pendiente en fase 2: Aeonia escarlata, fantasmas, embestida voladora y caída escarlata. Probado en headless (las dos fases usan todo el repertorio y el robo de vida cura lo que pega); no jugado | Pedido del autor |
| 2026-11-13 | **Artemisa: escudo, parry y agarre** (pedido del autor). **Guardia:** cuando le tirás un golpe de frente y está libre, puede levantar el escudo (30 % + más cuanto más spameás ataques). Bloquea solo de frente (chispa, choque, retrocede un poco y te empuja); **por la espalda le entra**. En algunas guardias va por el **parry** (25-60 % según cuánto spamees): si tu golpe llega en los primeros 0,22 s, te lo desvía, quedás trabado 0,6 s y empujado, y te contesta con una **estocada pesada** (×1.6). Si bloqueó dos golpes, contraataca enseguida. **Agarre (el de Malenia, verificado en la wiki):** retrocede un paso con el brazo atrás (aviso escarlata largo, **no se puede parar, solo esquivar**) y se lanza. Si te agarra, te **empala y te levanta sobre la lanza**, te pincha 3 veces (cada pinchazo la cura) y te **estrella contra el piso** (×2.2, anillo, polvo, pétalos). Si falla, queda abierta 0,8 s. Lo elige más contra el que parrea. `DebugAI` en el inspector imprime cada decisión, bloqueo y parry. En `ArenaArtemisa`, stamina ×2 (`LevelBootstrap.PlayerStaminaMultiplier`, no se guarda) | Pedido del autor |
| 2026-11-13 | **Artemisa fase 2, "Diosa de la Podredumbre"** (ataques verificados en la wiki). Color propio de la podredumbre escarlata, más anaranjado que su neón de lanza (`RotColor`). **Aeonia escarlata** (abre siempre la fase 2): sube envuelta en tentáculos escarlata que se retuercen, flota siguiéndote 1 s con pétalos que se juntan, cae en picada (parreable) y donde aterriza nace una **flor gigante** procedural (abanico de 9 pétalos y un anillo en el piso que marca la zona y late cada vez más rápido). A los 1,1 s **florece**: explosión imparable de radio 210, destello, 120 pétalos, y deja una **nube de podredumbre** 4,5 s que envenena. Se esquiva corriendo fuera del anillo. **Fantasmas escarlata:** flota sobre un charco de podredumbre (también envenena) y manda 4 fantasmas suyos (silueta neón escarlata): cada uno se forma al costado tuyo apuntándote 0,5 s y te atraviesa con una estela; después del último, ella cae en picada. **Embestida voladora:** salta hacia vos, barrido en arco ancho en el aire y estocada en diagonal hacia abajo. **Caída escarlata:** salto alto, se queda un instante encima tuyo con la lanza para abajo, la clava y la podredumbre revienta 3 veces hacia adelante por el piso (imparable) y deja una nube chica. Conserva también los ataques de la fase 1. Probado en headless (usa los cuatro y siempre vuelve al piso); no jugado | Pedido del autor |
| 2026-12-15 | **Líder samurái (MinaN13), fase 1 = Eigong de Nine Sols.** Análisis de dos videos sin daño y una guía (`Referencias/Eigong/`), adaptado en `Referencias/Eigong/Moveset_Eigong.md`. `LiderSamurai.cs` + `OndaCorteSamurai.cs`, escena `Enemigos/LiderSamurai.tscn`, sala `Mapas/PruebaSamurai.tscn`. **Blanco se para, rojo no** (cruz roja); **sellos**: cada parry le planta uno y el próximo golpe los detona (3+ = tambalea). Tres tramos de la barra: postura alta con demoras que castigan el parry por reflejo, postura baja, iai con cortes rojos tardíos, talismán rojo (picada), orbe rojo (ondas bajas + gran ventana); al 66 % cuatro ondas (las blancas se devuelven con parry) y talismán con tajo ascendente y columna de fuego; al 33 % desaparece y corta la pantalla (blanca, blanca, roja a los pies) y después siempre descansa. Animaciones PixelLab (pixminimax sobre el idle en lienzo de 132, 8 generaciones) armadas con `tools/jefes/armar_samurai.py`. Probado en headless y con capturas reales; no jugado. **Falta:** fase 2 bestial (Kenshin), nombre en strings, música, ponerlo en MinaN13 | Pedido del autor |
| 2026-11-11 | Diez lobos con kit propio sobre `LoboBase` (aullido, acecho, escarcha, golpe y fuga, embestida, excavar, arcada, humo, esporas, gruñido del alfa), manada que se acelera y se asusta si muere el alfa. Sala `PruebaLobos`. Jefe lobo de fuego pendiente, a diseñar paso a paso | Pedido del autor |
| 2026-12-16 | **Líder samurái, fase 2 de sombra** (reemplaza la idea bestial de Kenshin; `LiderSamuraiFase2.cs` + `SombraSamurai.cs`). Al llegar a 0 la primera vez: faseo con su sombra y risa, vuelve con 50 %. Suma a su kit **Clones** (dos sombras lo cruzan desde los dos lados), **Paso por la sombra** (se hunde, el charco te persigue, hierve blanco y sale con tajo ascendente) y **Apagón** (se apagan las luces y corta tres veces desde la oscuridad: blanco, blanco, rojo). Al 30 %: **trance** como el del capataz con **5 rombos** sobre la cabeza; es invencible, cada golpe rompe un rombo y sus sombras siguen cortando. Roto el trance: **coraza de sombra** (invulnerable 7 s, sigue atacando) y después queda **cansado** (de rodilla jadeando, PixelLab) = ventana para castigar. Al 10 %: **último esfuerzo**, inmortal, oleadas de **4 sombras en embestida** desde abajo y arriba de los dos lados con tres patrones; las blancas se paran y **cada parry a una sombra le saca vida**, las rojas se esquivan. Muere sin decir nada | Pedido del autor |

- 2026-12-16 (autor): el combo de 3 golpes del líder samurái (Ráfaga) no convencía ni en estelas ni en sprite. Rehecho: cuadros nuevos de PixelLab (tajo horizontal a la cintura, latigazo ascendente que termina con la katana sobre la cabeza, corte vertical pesado que lo deja agachado), sin los cuadros con estela pintada; cada golpe barre su propia media luna procedural (`MedialunaSamurai.cs`), el tercero más gruesa y con temblor de cámara. Cualquier parry (perfecto o no) a una sombra blanca del último esfuerzo le quita vida. Casilla Instakill en el menú F2.
- 2026-12-21 (autor): la barra de 4 casillas pasa a ser **una sola casilla** (abajo a la derecha) que rota entre la cura y hasta 5 items elegidos desde el inventario. Ruedita para ir adelante/atrás, Z para el siguiente, stick derecho ←/→ en el joystick; cruceta ↓ también cambia. **R/Y usa lo que esté marcado**, cura incluida (F ya no usa items). Los estus de arriba a la izquierda se sacaron del HUD: las cargas se ven en la casilla. Consumibles nuevos: hierba de resistencia (regeneración ×1.75 por 60 s) y piedra de vida (10% de la vida en 5 s).
- 2026-12-21 (autor): araña de la arena, fase 2 "demasiado pasiva" y "se queda tiesa". Si te alejás golpea el suelo y caen 3 rocas del techo (avisan con polvo y piedritas: `SpiderBossArenaDerrumbe.cs`), el escupitajo llega a toda la arena y los charcos salen cada 2.8 s. Aturdida se tambalea en vez de clavarse en el último cuadro. Flotaba porque el código devolvía el dibujo a cero en vez de a su posición de la sala (`_visualRest`). El aviso de la explosión es un charco de veneno irregular (`CharcoVeneno.cs`), no un óvalo de neón.
- 2026-12-21 (autor): los enemigos muertos en el aire quedaban flotando. Ahora todo cuerpo cae al piso (`CaidaCadaver.cs`, lo agrega `Enemy` al morir; `BodyFallsOnDeath` para apagarlo). Fantasma y archidemonio se desvanecen donde están.
- 2026-12-22 (autor): **patada sin stamina**, máximo 3 seguidas (la cuenta vuelve a cero cuando la stamina alcanza para un golpe). Sin botón propio. Costuras: `Enemy.OpenGuard(segundos)` (cada enemigo con guardia suelta la suya) y `Enemy.ShrugsOffKick` (pesados). Los bandidos con escudo (2 y 7) pierden el escudo y el golpe que estaban por tirar. También corta a ratas, esqueletos y zombis (`Enemy.OnKicked`, a pedido del autor). No corta a los pesados: Bandido7, esqueleto élite, zombi gordo y los de hiperarmadura.
