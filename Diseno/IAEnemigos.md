# IA de enemigos — guía de referencia

Documento vivo con todo lo que hace falta para diseñar o tocar la IA de un enemigo. Última actualización: 2026-11-13.

---

## 1. Principios (decididos con el usuario)

- **Cada enemigo con su propio kit y su propia lógica.** Cada uno es una subclase de `Enemy` con su `.cs` propio. Nada de un "template" compartido con parámetros distintos, y no generalizar las mecánicas de un jefe dentro de `Boss.cs`.
- **Profundidad antes que cantidad:** pocos enemigos, pero con kits ricos (al nivel de Bandido7 o de los elfos).
- **IA "inteligente" = leer al jugador, no hacer trampa.** Se castiga reaccionar por reflejo (rodar o hacer parry a lo loco) y se premia leer el aviso del ataque.
- **Todo ataque avisa:** destello blanco o verde antes de pegar, y estelas neón (`EnemySlashTrail`). Los efectos del enemigo son procedurales (`GroundSlamFx`, chispas, luces), no sprites de packs de VFX.
- **El daño entra en el cuadro dibujado**, nunca en el cuadro 0 ni durante el amague. Se mide el dibujo (ver §5).

---

## 2. Piezas compartidas

| Pieza | Archivo | Para qué |
|---|---|---|
| `Enemy` | `scripts/world/Enemy.cs` | Base: detección, persecución, giro, contacto, poise/flinch, parry→stun, ejecuciones, muerte. |
| Sigilo / orientación | ídem | `SneakingBehindUnseen` (virtual): el jugador agachado (`Player.IsSneaking`) detrás de un enemigo que no lo vio no cuenta como detectado. `_engaged` recuerda que ya lo vio (golpe, alerta o detección normal). `OrientacionInicial` fija hacia dónde mira al empezar. Solo actúa en la detección de la base: un enemigo que decide atacar por su cuenta (distancia propia) lo ignora. |
| `Enemy.ComputeMoveX` | ídem | **Gancho de movimiento**: devolver la velocidad X deseada (espaciado, kiting, acercarse). |
| `CanTurnToFacePlayer`, `CanChase`, `ContactDamageEnabled`, `UpdateAnimation` | ídem | Overrides habituales (no girar mientras ataca, sin daño por contacto, etc.). |
| `PlayerReads` | `scripts/world/PlayerReads.cs` | Lecturas del jugador: `IsBlockingToward` (parry abierto hacia mí), `WhiffedParryToward` (falló el parry: abertura), `IsClosingIn`, `PredictAimDirection` (apuntar adonde va a estar). |
| `DashWatcher` | ídem | Cuánto pasó desde que terminó su dash (`SinceDashEnded`): soltar el ataque justo al salir. |
| `WhiffWatcher` | ídem | `PlayerStartedSwing` (arrancó un golpe: esquivar) y `JustWhiffed` (falló un golpe: castigar). Avisarle `NotifyHitTaken` en cada golpe recibido. |
| Lecturas del `Player` | `scripts/player/Player.cs` | `IsAttacking`, `IsBlocking`, `IsParryRecovering`, `IsDashing`, `IsRolling`, `IsHealing`, `IsFacingRight`, `Velocity`. |
| `EnemyCombatCoordinator` | `scripts/world/EnemyCombatCoordinator.cs` | Cupo de atacantes simultáneos: `TryAcquireAttackSlot` / `ReleaseAttackSlot` (si no hay cupo, esperar). |
| Parry → stun | `Enemy.RegisterParried` | Con `ParriesToStun` parries (un parry perfecto cuenta 2) se aturde `StunDuration`, y se lo puede ejecutar. |
| Poise | `Enemy.TakePoiseDamage` | Postura que se rompe con golpes; el flinch solo aplica a `MeleeEnemy`, el resto tiene hiperarmadura. |
| Patada del jugador | `Enemy.OpenGuard`, `Enemy.ShrugsOffKick` | Todo enemigo nuevo que bloquee debe sobrescribir `OpenGuard`: soltar la guardia los segundos pedidos, sin contraataque, y devolver `true`. Si ataca con su propia corrutina (no `MeleeEnemy`), sobrescribir `OnKicked` para cortar el ataque; si es pesado, `ShrugsOffKick => true`. |
| `GuerreroReino` | `scripts/world/GuerreroReino.cs` | Base abstracta de los guerreros de Enterbill y Radem (subclase de `MeleeEnemy`). No tiene movimientos propios: cada soldado define `Kit()`. Aporta el ciclo del ataque (cupo, cooldown + `ExtraCooldown`, corte limpio si lo aturden, ejecutan o estremecen) y `Wait()`, que devuelve `false` en esos casos. También `Strike(anim, desde, hasta, cuadroGolpe, alcance, tamaño, ...)` (el hitbox se prende solo en el cuadro dibujado, con forma propia por instancia), `Telegraph`, `Lunge`, la estela en el color del reino, `ShieldUp` + `FrontShieldDefense` (escudo frontal) y las voces "Alerta" (al verte) y "Ataque". |
| `LoboBase` | `scripts/world/Lobos/LoboBase.cs` | Base abstracta de los lobos (subclase de `MeleeEnemy`). Sin movimientos propios: cada lobo define `Kit()`. Aporta el ciclo del ataque (cupo, cooldown, `NextCooldown` para un lobo que solo se reposicionó, corte limpio si lo aturden), `Bite()` (estocada con mordida medida por cuadro: `BiteHitFrame`, `BiteReach`, `BiteY`) y `Pounce()` (salto apuntado), `RushIn`, `HopBack`, merodeo con amagos (`ProwlMoveX`), `Think()` por cuadro para reacciones, la manada (`PackMates`, `Hasten`, `Scare`), esconderse (`SetHidden`: invisible e invulnerable) con `TryTeleportTo` (piso a la misma altura, sin paredes en medio) y efectos procedurales (`SpawnPuffs`, `SpawnGlow`, `SpawnRing`). |
| `ProyectilArqueado` | `scripts/world/ProyectilArqueado.cs` | Proyectil con gravedad, sin sprite (asta `Line2D` y punta `Polygon2D`): se clava donde falla y, con `GroundFireScene`, deja fuego. Lo usan la jabalina y la flecha incendiaria. |
| `GroundSlamFx` | `scripts/world/GroundSlamFx.cs` | `Impact`, `Chip`, `EarthSpikes`, `WarningCrack`, `BeginFissure`, con paleta (`BandidoCorpulento.Palette` = roca). |
| Estela neón tipo dash | `Metroidvania.Player.NeonSilhouette` | Silueta aditiva de un cuadro (afterimages), igual que el dash del protagonista. |
| Velo berserk | `Metroidvania.Player.BerserkerVeil` | Pantalla roja que late; se agrega a la escena y `Release()` lo quita. |

---

## 3. Recetas probadas

### ElfArcher — el banco de pruebas de la IA "inteligente" (`ElfArcher.cs`)
- **Espaciado** con banda preferida e histéresis: se aleja cuando lo encimás, se acerca si estás lejos, nunca retrocede hacia un pozo o una pared. Si lo encimás salta hacia atrás, o por encima tuyo si está acorralado, y solo si el arco simulado del salto cae en suelo.
- **Apunta adonde vas a estar** (`PredictAimDirection`, con la anticipación vertical amortiguada).
- **Sostiene el ataque:** mantiene el arco tenso mientras dasheás o hacés parry hacia él, y suelta apenas termina.
- **Elige el ataque por puntaje** según la situación (si saltás: abanico; si está cerca o acorralado: ráfaga), y sube la variedad cuando fallan sus flechas.
- **Si le pegan, se desengancha:** recibir un golpe cancela el tiro y lo hace querer alejarse.

### Arthur / Guerrero Rojo (`RedWarrior.cs` + `ArthurEntrenamiento.cs`)
- **RedWarrior (base):**
  - Tajo bajo (cuadros 5-8) y, seguido de eso, un martillazo al piso (15-18, explosión de roca).
  - Torbellino.
  - Esquive deslizándose (hoja `dash`, invulnerable, estela neón) cuando arrancás un golpe cerca.
  - Castigo si fallás un golpe.
  - Frenesí por debajo de cierta vida.
- **Ganchos para variantes:**
  - `MoveAllowed(Move)`: qué movimientos puede usar.
  - `TelegraphScale`, `CooldownScale`, `DamageScale`, `SpeedBonus`: ajustes de ritmo y daño.
  - `OverheadFinisher`: tercer golpe por arriba (cuadros 23-25).
  - `Decide(...)`: cerebro propio.
  - `HoldTelegraph()` + `MaxTelegraphHold`: sostener el amague.
- **Arthur (cerebro estilo ElfArcher):**
  - Nunca pega contra un parry abierto: sostiene el amague o espera, y castiga el parry fallado.
  - Castiga si te curás o al final de tu ruedo o dash (`PostEvadeWindow`).
  - No ataca dentro de tus i-frames.
  - Si parreás mucho (`ParryHappyBlocks`), amaga con retrasos (feints) y usa más el torbellino.
  - Dos golpes recibidos seguidos lo hacen alejarse con un esquive.
  - A distancia te salta encima (salto apuntado con anticipación) y, en berserk, usa el leap.
  - En rango elige por puntaje entre tajo y torbellino.
- **Fases de Arthur:** Intro → Calentamiento (pasivo) → En serio (rugido, IA completa) → Berserk (velo rojo, temblor enorme, salto con martillazo, leap con lanzamiento de maza y picada, tercer golpe por arriba).

### Guerreros de Enterbill y Radem (`Guerrero*.cs`, sobre `GuerreroReino`)
- **Lecturas usadas:**
  - `IsBlockingToward`: sostener el amague (Lancero, Ballestero, Capitán) o empujar con el escudo (Escudero).
  - `WhiffedParryToward`: castigo rápido (Escudero, Capitán, Campeón).
  - `IsRolling`/`IsDashing`: el Caballero espera a que termine tu esquive.
  - `Dash.SinceDashEnded`: las Cimitarras entran al salir de tu dash.
  - `Whiff.JustWhiffed`: el puñetazo del Maza.
  - Velocidad del jugador: Jabalinero y Arquero apuntan adonde vas a estar; el Arquero tira fuego si te quedás quieto.
- **Pipeline de arte:**
  - Diseño con `create_image_pro_flash` a 64x64, centrado en un lienzo de 96x80 (sobra lugar para las armas largas).
  - Animaciones con `animate_image_pixminimax` (1 generación cada una; da mejores tajos que `animate_image`).
  - `tools/guerreros_spriteframes.gd` arma los SpriteFrames y mide el alcance por cuadro.
  - **Ojo:** la descarga de un job **todavía en proceso** devuelve una imagen igual; esperá `wait_for_jobs` antes de bajarla.
- **Posición del sprite:** `y = 34 - 40 * escala` (los pies quedan al fondo del lienzo de 80).
- **Prueba:** un script headless por guerrero (jugador real con 100000 de vida) verifica que detecte, se mueva, ataque, pegue, hable, se estremezca (con un golpe de postura chico; uno grande aturde) y muera. También se probaron la orden del Capitán con aliados y la carga del corredor.

### Lobos (`scripts/world/Lobos/Lobo*.cs`, sobre `LoboBase`)
- **Lecturas usadas:**
  - `TargetBackTurned` (el jugador mira para el otro lado): el Negro entra a morder por detrás.
  - `Whiff.JustWhiffed`: castigo del Rojizo y del Negro.
  - Velocidad del jugador: el Desierto sale un poco adelante de adonde corrés; el Podrido apunta la arcada adonde vas.
  - Golpes recibidos seguidos: la Sombra se esfuma.
- **Arte:** cuadros de PixelLab de 112x64 mirando a la derecha, en `assets/external/Chars/PixelLab/Lobos/<Lobo>/<anim>/`. Escala 1.2. El tamaño del cuerpo, la posición del sprite (pies en el borde de la colisión) y la boca se midieron con el bbox de alfa de idle y de bite (receta en §5); la hitbox de la mordida entra en `BiteHitFrame`, el cuadro donde la boca llega más lejos.
- **Ojo:** la animación `burrow` termina en cuadros vacíos y `smoke` tiene 3 cuadros vacíos en el medio: son el momento escondido.
- **Prueba:** un script headless por lobo (jugador real con `GodMode`, golpes contados con `HitDealt` de la hitbox del lobo porque con GodMode no salta `HitTaken`) verifica que se mueva, use su movimiento propio, pegue y muera; el Alfa se prueba con un Gris al lado. También un render real de los diez parados en el piso junto al protagonista.

### Artemisa (`ArtemisaBoss.cs`) — jefa con cerebro por puntaje y memoria
- **`Decide()` por cuadro libre:** puntúa cada ataque disponible (estocada, danza, escudo, ráfaga, cortes) con la situación: distancia, jugador en el aire, `IsParryRecovering` (parry gastado = abertura), `Whiff.JustWhiffed`, `Dash.SinceDashEnded` (salida del esquive), frasco (`IsHealing` → estocada inmediata), golpes recibidos hace poco. Penaliza repetir el último (−1.2) y el anteúltimo (−0.5) y suma ruido (0-0.8).
- **Memoria del jugador:** `_parryHabit` sube cuando ve un parry abierto durante su aviso; `_evadeHabit` cuando él rueda o dashea contra sus golpes. Ambos se olvidan despacio (−0.03/s). El que parrea come más golpes de escudo (imparable) y cortes largos; el que rueda, más ráfagas con la 4.ª demorada.
- **`Tell()`:** destello del cuerpo + estrella en la lanza; después **sostiene** mientras el parry está abierto o él está esquivando (hasta `maxDelay`) y suelta apenas se gasta. Así nunca tira dentro de los i-frames.
- **Espaciado:** con el próximo ataque cargando espera a ~160 px, fuera del alcance de su espada; si él se queda lejos (`_farTimer`), sube el puntaje de la estocada.
- **Guardia como reacción:** mientras el jugador está en un golpe (`IsAttacking`) y ella está libre, tira una vez por golpe para levantar el escudo (más probable con `_attackHabit`, que sube con cada golpe que le tira cerca). El bloqueo es `Stats.IncomingHitInterceptor` (solo de frente). Cada guardia decide al subir si va por el parry (`_guardGoesForParry`); si no, solo bloquea. **Ojo:** `WhiffWatcher.PlayerStartedSwing` dura un cuadro; si el enemigo está ocupado ese cuadro se lo pierde, así que para reaccionar hay que leer `IsAttacking` con una marca por golpe.
- **Agarre:** `Player.Atrapado` + `Snare` lo inmovilizan; ella mueve `GlobalPosition` del jugador cada cuadro (y `Velocity = 0`). El daño sostenido saltea parry e i-frames con `TakeDamage(..., ignoreInvulnerability: true, armInvulnerability: false)` y el interceptor en null; siempre liberar en un `finally`.
- **`DebugAI`** (inspector) imprime cada decisión con sus hábitos, y cada BLOCK/PARRY.
- **Trampas de los tests:** teletransportar al jugador a la Y del jefe lo deja flotando y `MaxAirborneTime` lo mata a los ~17 s; mover solo la X. Seguir al jefe a distancia fija puede dejarlo del otro lado de una pared.
- **Prueba:** `test_artemisa_ia.gd` (jugador con GodMode teletransportado cerca/lejos/encima cada 6 s, cuenta las animaciones que arranca y los `HitDealt`); la fase 2 se fuerza con `TakeDamage(480, false, 0, true, false)` a los 2 s y avanzando diálogos con `interact`; el robo de vida, con un jugador sin GodMode y 100000 de vida.

### Arquero pata de palo (`ArqueroPataPalo.cs`) — élite de MinaN05
Bandido pelado, traje gris, pata de palo (PixelLab, 2026-12-10). Élite: 90 de vida, defensa 2, postura 90, 3-5 monedas (`arqueropatapalo.tres`).
- **Ráfaga:** apunta 0,35 s (frame 6 del arco tenso) y suelta 3 flechas rojas a 620 con 0,16 s entre cada una; cada flecha se parryea sola.
- **Tiro cargado:** cada 3 ráfagas, apunta 0,9 s brillando en rojo y suelta una flecha a 950 con daño ×2,2 y empuje fuerte.
- **Trompadas:** con el jugador a menos de 62 px, combo de dos piñas (nodo `Trompada`, anim `puno`, golpes en los frames 2 y 5); la segunda atraviesa los i-frames del primer golpe.
- **Pata de palo:** nunca retrocede caminando y cojea al acercarse (0,6 de velocidad). Con el ataque en enfriamiento y el jugador a menos de 170 px salta hacia atrás (anim `salto`, golpe seco de madera al caer).
- **Furia:** con la mitad de la vida o menos, las ráfagas son de 4 flechas y un 20% más rápidas.
- **Voz:** `Voice/ArqueroPataPalo/Burla N` (inglés) al detectar al jugador y a veces antes de una ráfaga, con un enfriamiento de 4 s; `Golpeado` y `Muerte` siguen la regla de pocos quejidos.
- **Prueba:** `test_arquero.gd` (Player real sobre un piso; de lejos cuenta los impactos y las flechas vivas, después lo deja pegado para ver `puno` y `salto`).

### Arañas chicas (`SpiderEnemy.cs` + `SpiderEnemySeda.cs`, 2026-12-22)
- **Espera fuera de la espada:** mientras no puede atacar se queda a 125-155 px (la espada llega a ~115). Solo entra para morder o saltar.
- **Esquive:** lee el espadazo una vez por golpe (`IsAttacking` con marca) y sale despedida hacia atrás; acorralada, salta por encima del jugador. `EvadeChance` 0.75, `EvadeCooldown` 1.5 s: ese enfriamiento es la abertura. Nunca esquiva mientras ataca. Medido: libre, 1 de 24 golpes; atacando, 29 de 29. Antes entraban 94 de 96.
- **Contraataque:** si el jugador falla, sale de un dash o está envuelto, le salta encima.
- **Seda:** animación `spit`, sale en el cuadro 5 (0,42 s de aviso). Atrapa 2,2 s como máximo o 4 toques de ataque. Se evita con roll, dash, parry, una pared o pegándole durante el aviso. Reloj compartido (`_sedaGrupoHasta`): tras un capullo, 5 s sin sedas de ninguna araña chica. Las crías de la pelea del jefe no la tiran (`TiraSeda = false`).
- **Sonidos:** `Voice/AranaChica`, hechos con los de la gigante más agudos y bajos. `Enemy.SonidoPaso()` es virtual para cuerpos que no suenan a botas.

### Otros con IA propia, para consultar
- **Bandido5:** salto y explosiones con `GroundSlamFx`.
- **BandidoCorpulento:** fisuras, rocas y erupciones.
- **Bandido6 y Bandido7:** afterimages.
- **DeathKnight.**
- **Hongo jefe** (estilo Malenia, robo de vida).
- **Midir:** caótico, con láser.

---

## 4. Patrón de código de un ataque

```csharp
private async Task Ataque()
{
    if (!Begin()) return;              // cupo de ataque + _busy + mirar al jugador
    try
    {
        Sprite.Play("anim"); Sprite.Pause();
        // amague: cuadros de preparación + FlashBody(t)
        // cuadros activos: chequear daño SOLO en los cuadros dibujados (StrikeFrames / Strike)
        // recuperación
    }
    finally { Finish(); }              // libera el cupo, quita el destello, _busy = false
    AttackCooldownTimer = ...;
}
```
- `Wait()` devuelve `false` si el enemigo quedó **aturdido o en ejecución**: hay que cortar el ataque. Los timers del árbol siguen corriendo durante el congelamiento; si no se corta, el golpe parreado sigue y te pega igual.
- **Root motion** (cuando la hoja dibuja al personaje avanzando dentro de la celda): `BeginRootMotion(drift, animOffset, escala)` esconde el avance dibujado con `Sprite.Offset` y mueve el cuerpo lo mismo. `EndRootMotion()` vuelve a idle **antes** de sacar el offset, porque si no el cuerpo aparece en otro lado por un cuadro.

---

## 5. Medir antes de programar (y trampas conocidas)

- **Medir el dibujo**, no adivinar: un script en PowerShell que saque el bbox de alfa por cuadro dice en qué cuadro llega la hoja y hasta dónde llega. Con eso se arma la hitbox por cuadro.
- **Márgenes ocultos en los SpriteFrames:** algunos packs traen `margin = Rect2(...)` en sus AtlasTexture, y eso corre el dibujo respecto del cuerpo. Al Guerrero Rojo y a Arthur ya se les sacó. Paladin, Necromancer y ShieldKnight todavía los tienen y no están revisados.
  - **El `get_image()` en headless ignora el margen.** La posición del sprite se verifica con un **render real** (Godot con ventana y `root.get_texture().get_image().save_png(...)`), no solo en headless.
- **Celdas de distinto tamaño** dentro del mismo pack (170x96, 220x96, 260x128): calcular un `animOffset` por animación para que la figura del cuadro 0 quede donde está la de idle.
- **Rampas (arreglado 2026-12-16):** los cuerpos rectangulares quedaban apoyados en la esquina de arriba de una rampa 2:1 y `HasGroundAhead` (14 px hacia abajo) veía un precipicio; subiendo, `CanStepTo` tomaba la rampa como pared. Ahora `HasGroundAhead` suma medio cuerpo × `RampaPendiente` (0.6) y `ChocaDeFrente` prueba el paso levantado. Desniveles de hasta ~25 px (bandido) se bajan caminando.
- **Salto de persecución (2026-12-17, `MeleeEnemy`):** si persigue y queda trabado 0,25 s, salta. Con piso adelante pero algo que lo frena (escalón, pared a ≤40 px) y el jugador no más abajo, mide el alto del escalón levantando el cuerpo de a 8 px y salta a esa altura. Sin piso adelante y el jugador más de 24 px abajo, se tira con un saltito. Antes simula el arco con `TestMove`, deslizando por paredes como `MoveAndSlide`, y solo salta si aterriza más arriba (al subir) o hasta `CaidaMax` más abajo (al bajar). Nunca a un pozo ni contra el techo. Durante el salto le repone la X cada cuadro (rozando la pared `MoveAndSlide` la borra) y `Enemy` no llama a `ComputeMoveX` (`MantieneVelocidadEnElAire`), porque varios bandidos frenan con `CanStepTo` en el aire. Exports: `PuedeSaltarPersiguiendo` (por defecto sí, los jefes nunca), `AlturaSaltoMax` 110, `CaidaMax` 220, `SaltoPersecucionEspera`, `SaltoPersecucionCooldown`. Usa `jump`/`fall` si la hoja las tiene. Probado headless con Bandido1: sube 80 px, baja 80 px, no salta 200 px de alto ni 300 px de caída.
- **Sprite propio para variantes:** copiar el `.tres` y las hojas a una carpeta propia (por ejemplo `assets/external/Chars/Arthur/`) antes de recolorear, así el original no cambia.

---

## 6. Cómo probar

- **Compilar sin pisar el build del editor:** `dotnet build Metroidvania.csproj -o <scratch>/build -p:BaseIntermediateOutputPath=<scratch>/obj/ --no-incremental`.
  - Para correr Godot headless con el código nuevo hace falta `dotnet build` normal (actualiza `.godot/mono/temp/bin`).
- **Simulación headless:** un script `extends SceneTree` que instancia la escena, pone `current_scene` (si no, los SFX fallan), avanza los diálogos con `InputEventAction` mientras `paused` esté activo, y cuenta animaciones, cuadros donde entra el daño y excepciones.
  - Los métodos de C# llamados desde GDScript necesitan **todos** los argumentos, también los opcionales.
- **Ojo:** un `SetCurrentHealth` dentro de un `HealthChanged` sin guarda hace recursión infinita. Si el jugador muere, la pantalla de muerte recarga la escena y el test se cuelga (usar `GodMode`).
- **Captura real:** Godot con ventana fuera de pantalla (`--position 4000,4000`). La imagen sale en lineal por el HDR 2D, así que se ve más oscura que en el juego.
