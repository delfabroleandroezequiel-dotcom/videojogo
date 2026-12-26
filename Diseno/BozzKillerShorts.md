# Bozz Killer — Receta de Shorts "¿Qué tanto sabes de X?"

Canal: **Bozz Killer** (@bozz_killer, ~11K subs, español). Es una receta distinta de la de Jekyria (`JefeMarketing.md`, en inglés). Los shorts de Bozz Killer **no** siguen esa receta.

Ejemplos de referencia, que el usuario dejó el 2026-11-18 en `Downloads/`:
- `Jefes de Mario #mario #shorts #boss [eg4wnIzxuaw].mp4`: 9.97 s
- `Jefes de Cuphead #cuphead #shorts #boss [ymJW0l--0eE].mp4`: 9.77 s

---

## 1. Reglas fijas (no se tocan)

| Regla | Detalle |
|---|---|
| **Intro** | "¿Qué tanto sabes de [JUEGO]?". Se copia **tal cual** de los ejemplos (ver §3). |
| **Cierre** | Gatitos con el objeto del juego + "**¡Increíble!**" (ver §5). |
| **Duración** | **Estricta: 9.30 s a 10.45 s.** Fuera de ese rango no se entrega. |
| **Voz** | ElevenLabs PVC **"bozz profesional"** `zPOECovllWo8fPEHcouP`, que es igual a la voz del usuario. **Nunca** el clon instantáneo "Bozz Killer" `seOn15qLHcKLOg5XXTjt`, la versión "toqueteada". |

## 2. Formato técnico

- 1080×1920 vertical, 60 fps (los ejemplos están a 59.9).
- Audio a 48 kHz, masterizado alto: **≈ -11 LUFS integrado**.
- Narración continua de principio a fin, sin silencios largos.

## 3. Intro (≈ 0.0 – 1.7 s)

- Fondo: imagen o clip cinemático del protagonista (render 3D de Mario, plano de la cinemática de Cuphead), a pantalla completa.
- Texto centrado en el tercio superior, en blanco con contorno negro grueso, en mayúsculas y sin signos.
- Las palabras aparecen de a una y se acumulan, sincronizadas con la voz:
  1. `QUE TANTO`
  2. `SABES` (en la línea de abajo)
  3. `DE` (en la línea de abajo)
  4. **Logo oficial del juego** en lugar del nombre escrito.
- Corte directo al cuerpo a los ~1.65–1.85 s.

## 4. Cuerpo (≈ 1.7 – 9.0 s): un solo dato

- Arranca con **"Sabías que…"** y cuenta **un** dato curioso o secreto: un pasaje oculto, una vida extra, un easter egg.
- Ejemplo Mario: "Sabías que en el mundo 8-2 existe un pasaje secreto donde puedes obtener un podersito… money money money money".
- Ejemplo Cuphead: "Sabías que puedes aumentar tus vidas cuando derrotes al genio… solo debes girar 3 veces en círculo… el mismísimo Kratos".
- **Clips:** gameplay que muestra exactamente lo que dice la voz, con un corte cada ~1–2 s.
- **Subtítulos:**
  - 1 a 3 palabras por vez, palabra por palabra o en bloques cortos.
  - Fuente condensada tipo **Anton** (`Marketing/Recursos/Fuentes/Anton-Regular.ttf`), en blanco con contorno negro.
  - **Palabras clave en amarillo**: el remate o lo llamativo ("MONEY MONEY", "EL MISMÍSIMO KRATOS", "AUMENTAR TUS VIDAS").
  - Posición: zona central, o debajo del gameplay cuando el clip está en franja.
- **Clips horizontales:** franja centrada con el fondo difuminado o negro arriba y abajo.
- Tono: el remate es gracioso o exagerado (meme, referencia absurda).

## 5. Cierre (últimos ≈ 0.9 s)

- Corte a fondo negro.
- Imagen de **gatitos (grises, ojos naranjas, boca abierta) con el objeto icónico del juego**: gorras de Mario, tazas de Cuphead.
- La imagen entra con un **pop/zoom de chica a pantalla completa** en ~0.6 s.
- Voz: "**¡Increíble!**". Es el pico de volumen del short.
- Termina ahí, sin outro ni "suscribite".

## 6. Publicación

- Título: `Jefes de [JUEGO] #[juego] #shorts #boss`.

## 7. Flujo de producción (definido 2026-11-18)

- **Fuente de los datos:** un video largo de curiosidades de otro canal (por ejemplo "25 secretos de Cuphead DLC"). **1 video largo de N curiosidades = N shorts.**
- **Música:** la pone el usuario a mano después. Yo entrego solo la voz (y el audio que ya traen la intro y los gatitos).
- **Intro y gatitos:** se cortan de los shorts de ejemplo y quedan como plantillas en `Marketing/BozzKiller/Plantillas/`:
  - `Intro_Cuphead.mp4` 1.836 s, `Gatitos_Cuphead.mp4` 0.926 s (incluye "¡Increíble!")
  - `Intro_Mario.mp4` 1.636 s, `Gatitos_Mario.mp4` 0.859 s
  - `Intro_GTA.mp4` 1.486 s, `Gatitos_GTA.mp4` 0.699 s (sacados del short propio "Jefes de GTA" `TwDqW3jOa58`; gatitos con camisa hawaiana y cadena "Vice City")
- **Marcas del video fuente: que NO aparezcan.** El recorte vertical centrado del 1920×1080 (`crop=608:1080:656:0`, escalado a 1080×1920) deja afuera las esquinas.
  - Nintendúo tiene el número de curiosidad arriba a la izquierda y el logo abajo a la derecha.
  - Hay que evitar sus placas de título o logo a pantalla completa y el outro.
  - Revisar en cada clip que no quede texto o logo del canal dentro de la franja.
- **Pasos:**
  1. Transcribir el largo con faster-whisper (py 3.12, modelo medium; pasarle muestras de un WAV porque `av.open` falla).
  2. Separar las curiosidades con sus tiempos.
  3. Escribir el guion "Sabías que…": cuerpo de voz de ~6–7 s, español neutro como los ejemplos.
  4. Generar la voz con ElevenLabs, voz `zPOECovllWo8fPEHcouP`, modelo `eleven_multilingual_v2` (el más fiel para PVC).
  5. Sacar los tiempos por palabra con whisper small.
  6. Armar el cuerpo: clips de la curiosidad más subtítulos drawtext Anton 165 px, borde 10, y=1080/1270, amarillo en las claves. La voz entra a +0.1 s con loudnorm a -11 LUFS.
  7. Concatenar intro + cuerpo + gatitos.
- **Cálculo de duración:** intro 1.836 + cuerpo + gatitos 0.926 tiene que caer en 9.30–10.45 s, así que el cuerpo de Cuphead va de 6.54 a 7.69 s.
- **Salida:** `Marketing/BozzKiller/<Juego>/ShortNN_<Tema>.mp4`
- **Flow de ElevenLabs:** "Bozz Killer - Shorts Cuphead" `8xhoSTVTOkNEYS6vdUZH`

## 8. Pendiente de aprender

- ¿Cómo se eligen el juego y el video fuente? (Mario y Cuphead son los que más rinden, 15–55K).
- Descripción y otros detalles de publicación.

## 9. Lecciones de producción

- 2026-11-18: Short01_AranaGanster fue la prueba de voz.
  - La v1 salió **saturada**. La toma de ElevenLabs ya viene caliente (pico -0.4 dB, ~-12/-13 LUFS) y yo la subía con loudnorm a -11.
    → **No subir la voz.** Dejarla como viene con `volume=-1dB`. Si una toma suena saturada igual, regenerarla: a veces pasa.
  - La v1 tenía una **congelación al final**: la fuente tiene imágenes quietas (zoom estático 74.8–78.5 s en el video de Nintendúo).
    → **Pasar `freezedetect=n=0.003:d=0.3`** sobre la fuente antes de elegir clips y sobre el short final. Nunca usar tramos quietos.
  - La v2 dura 10.01 s, sin congelaciones.
  - **En pantalla siempre tiene que verse lo que se nombra.** En la v2, desde el segundo 5 se veía a Cuphead peleando pero la araña quedaba fuera del recorte centrado.
    → **Encuadrar sobre el sujeto**: mover el `x` del crop hacia donde está.
    → Cuando la acción es ancha, usar **layout "fit"**: la franja 16:9 recortada `crop=1460:1080:180:0` (deja afuera las dos marcas) escalada a 1080 de ancho, arriba del centro, con fondo del mismo clip ampliado + boxblur + oscurecido.
    → **Un still con zoom lento (zoompan 1.0→1.12) es válido** y no cuenta como congelación.
    → El usuario permite sacar capturas o clips de **otras fuentes**: no hace falta que todo sea del video largo.
- 2026-11-18, primer lote: Cuphead Short02-06 (fuente Nintendúo DLC) y Mario Short01-05 (fuente Nintendúo "25 Secretos SMB3", `L8TOybD7tZg`, bajado con yt-dlp).
  - **Herramientas en `Marketing/BozzKiller/Herramientas/`:**
    - `render_short.py`: arma el short a partir de un spec JSON con clips crop/fit/box/still y subtítulos. Verifica la duración y las congelaciones y deja una hoja de previa.
    - `words.py`: tiempos por palabra de las voces.
    - `transcribir.py`: transcripción del video largo.
    - `specs/`: los specs de este lote, como ejemplo.
  - **Rangos de duración del cuerpo:**
    - Cuphead (intro 1.836 + gatitos 0.926): de **6.54 a 7.69 s**.
    - Mario (intro 1.636 + gatitos 0.859): de **6.81 a 7.95 s**.
    - Guion de voz ≈ 6–7 s, unas 20–25 palabras. Un "Sabías que…" de 15 palabras queda corto (4.5 s) y hay que regenerarlo más largo, sumando un remate o un dato extra.
  - **Subtítulos:** con `enable='gte*lt'` (fin exclusivo) dos frases no se pisan en el corte.
  - **Planos fit:** por defecto `crop=1200:1080:360:0` (más grande que 1460 y sin las esquinas).
  - **Planos box:** recorte libre 9:16 sobre el sujeto. Si `y+h<1000`, se puede llegar hasta x 1900 sin que entre el logo.
  - **NES (Mario 3):** freezedetect marca pantallas casi quietas (mapas, Mario agachado). No son congelaciones reales. Para tramos realmente quietos (Mario agachado 5 s) usar still con zoom.
- 2026-11-20, lote GTA 6: Short01-07 en `Marketing/BozzKiller/GTA/` (fuente: "GTA 6: Curiosidades y secretos del mapa", `P_nTbkZPU3U`; transcripción en `Marketing/BozzKiller/Descargas/P_nTbkZPU3U/`). Specs en `Herramientas/specs/mkspecs_gta.py` (g01-g07). Flow de ElevenLabs: "Bozz Killer - Shorts GTA" `j8oRkE8pT1S529artmki`.
  - **Rango del cuerpo GTA** (intro 1.486 + gatitos 0.699): de **7.12 a 8.27 s**, unas 23-27 palabras. Es más largo que Mario/Cuphead porque la intro y los gatitos son más cortos.
  - El short original de GTA del usuario dura 9.61 s, va a -10 LUFS y tiene **todos los subtítulos en blanco**. En el lote mantuve el amarillo en las palabras clave, como en Mario/Cuphead.
  - **La fuente de YouTube baja en 720p AV1**: la paso a 1920×1080 H.264 (`scale=1920:1080`, crf 16, `-g 30`) para que `render_short.py` (que asume 1920 de ancho) recorte bien y el seek sea rápido.
  - **GTA no trae marcas de canal**, pero sí el minimapa (abajo a la izquierda) y los avisos de botones (abajo a la derecha). El recorte centrado y el fit 1200 los dejan afuera. Evitar las pantallas del mapa del menú de pausa.
  - Las hojas con `fps=1` y `-ss` antes del input pueden estar corridas ~1 s: en la cárcel, `t=1090` caía en el mapa. Revisar siempre el primer frame de cada clip en la hoja de previa.
  - **Descarga de las voces del flow:** pegar el `full_res_url` tal cual en curl. Si se re-codifica la firma (`--data-urlencode`), el CDN devuelve 403.
  - Las voces salieron entre -12.6 y -15.4 LUFS. Los shorts quedan en ~-13 LUFS con la voz a -1 dB; la música del usuario lo sube después.
- 2026-11-22, lote Mario Wonder: Short01-03 en `Marketing/BozzKiller/MarioWonder/` (fuente **en inglés**: Nintenduo World "25 SECRETS in SUPER MARIO BROS WONDER", `IuiFRG3nY_w`, 1,2 M vistas; bajada en `Descargas/IuiFRG3nY_w/fuente.mp4`). Specs en `Herramientas/specs/mkspecs_wonder.py` (w01-w07; Short04-07: flores víctimas, Mario realista, Goomba muerde, Yoshi sandía). Flow ElevenLabs: "Bozz Killer - Shorts Mario Wonder" `btkSPi9fOXqiKIO6tU8M`.
  - Con fuente en inglés no hace falta whisper para el largo: `yt-dlp --write-auto-subs --sub-langs en` da el VTT y alcanza para separar las curiosidades (`transcripcion_tiempos.txt`). El guion se escribe directo en español.
  - El formato 299 (1080p60 H.264) a veces no está disponible por id: usar `-f "bv*[height<=1080][vcodec^=avc1]+ba[ext=m4a]"`. Ya baja en 1920 de ancho, sin reconvertir.
  - El canal inglés de Nintenduo mete planos del presentador con webcam y placas con su logo a pantalla completa entre curiosidades: revisar la hoja y saltarlos.
  - Confirmado otra vez: las hojas `fps=1` con `-ss` antes del input salen corridas ~1 s. Antes de fijar un corte delicado (bordes de placa/logo, cambio de escena), sacar frames exactos con `-ss T -frames:v 1` y revisar esos.
  - Los menús de opciones son casi estáticos: van como `still` con zoom, no como clip (si no, freezedetect los marca).
- 2026-11-23, lotes Mario clásico + World + **Dark Souls** (fuentes en inglés):
  - `MarioClasico/Short01-04` (NES; Nintenduo World "25 SECRETS of SUPER MARIO BROS", `5I9gkzpffh8`). Specs `mkspecs_clasico.py`.
  - `MarioWorld/Short01-03` (Jump Of Time "30 AMAZING Secrets... Super Mario World", `WhPwDlickWM`; marca "JUMP TIME" abajo a la derecha, la saca el fit 1200; evitar sus placas con número). Specs `mkspecs_ds_world.py`.
  - `DarkSouls/Short01-03` (STAR RUN "odd and obscure things in dark souls", `916iheNY3rE`, 1080p30, sin marca de canal; ojo con sus textos propios arriba a la derecha y los títulos "BANSHEE"/"CRYSTAL KNIGHT"). Specs `mkspecs_ds_world.py`.
  - **Plantillas Dark Souls** sacadas del short propio "Jefes de Dark Souls" (`RaasVJ76_es`, 360×640 30 fps, reescalado a 1080×1920 60 fps): `Intro_DarkSouls.mp4` 1.768 s, `Gatitos_DarkSouls.mp4` 0.722 s (los gatitos dicen "DARK SOULS II"). Cuerpo DS: **6.81 a 7.96 s**. Freezedetect marca t=0 por la intro (es del short original, no es problema).
  - Si YouTube da 429 en los subtítulos, transcribir con faster-whisper `small` y `language="en"` (copia de `transcribir.py` con el idioma cambiado).
  - `hoja2.py` (scratchpad, un seek exacto por cuadro) reemplaza a las hojas `fps=1` corridas: sus tiempos coinciden con los del render.
  - Voz larga que se pasa del rango por ~0.4 s: `atempo=1.07` en vez de regenerar.
- **2026-11-23, Cuphead lote 2 (Short07-11, fuente JustoAllDay "18 Random Cuphead Facts" `r72F3rf-UDA`, en inglés):**
  - **La fuente trae subtítulos quemados abajo (y>~900) y el número de dato arriba a la derecha.** `render_short.py` ahora acepta `y`/`h` en modo `fit` (por defecto 0/1080, no cambia lotes viejos): recorte `x=60 w=1500 y=0 h=880`.
  - **Verificar el dato contra el video:** "Ms. Chalice se vuelve estatua de oro con Cala Maria" solo pasa con el filtro Gold Chalice del DLC (lo aclara un cartel). Se descartó.
  - **Un recuadro dentro del video (picture-in-picture)** puede ser el mejor plano: el pájaro muriendo se recortó solo de ese recuadro (`x=1195 w=660 y=560 h=340`).
  - Specs en `Herramientas/specs/mkspecs_cuphead2.py`, voces en `Cuphead/voces2/`.
- **2026-11-25, lote vacaciones (15 shorts, fuentes en inglés):**
  - `Mario64/Short01-05` (Nintenduo World "25 SECRETS in SUPER MARIO 64", `xAhXaaxYhdg`), `Cuphead/Short12-16` (The Leaderboard "Cuphead - Easter Eggs, Secrets and References", `1slEGU4AX0E`), `GTA5/Short01-05` (IGN "GTA 5: 29 Secrets and Easter Eggs", `yVbPvycZ_Xg`, 720p → `fuente1080.mp4`). Specs en `Herramientas/specs/mkspecs_vacaciones.py`. Flow ElevenLabs: "Bozz Killer - Shorts Vacaciones" `gBOzAttUIwumDbEBLDJd`.
  - `render_short.py` ahora acepta `"src"` por clip (para meter un plano de otra fuente; c2 usa SMW de `WhPwDlickWM`).
  - **IGN:** número de secreto arriba a la izquierda y logo IGN abajo a la derecha; crop centrado o fit `x=360 w=1200 y=80 h=860`. Mucha toma casi quieta (paseos de noche, mira, paredes con texto): freezedetect las marca → pasarlas a `still` con zoom.
  - **Voces largas:** de 20 guiones, 4 se regeneraron más cortos (~20 palabras para Mario/Cuphead) y 4 llevan `atempo` 1.03-1.08. Las pausas de la PVC no bajan de -35 dB, así que `silenceremove` no acorta nada.
  - **Chequear que la imagen coincide con el guion antes de grabar la voz:** la fuente decía "mariposas del desierto" pero mostraba otro nivel → se regrabó sin "del desierto".
  - **Plantilla GTA:** la intro y los gatitos muestran el logo de **GTA VI**; "GTA" en este canal es **GTA 6**: el lote de GTA 5 fue un error y quedó aparte en `GTA5/`. Los de GTA 6 de este lote son `GTA/Short08-12` (fuente T5G "30 Secrets & Easter Eggs In GTA 6!" `V9JgeA64VYE`, specs `mkspecs_gta6b.py`; los subtítulos de YouTube dieron 429 y se transcribió con faster-whisper small).
- **2026-12-09, Cuphead lote 4 (Short17-21):** fuente The Battle Bee "39 Things You Missed About Cuphead DLC" (`XL11rbIg0b8`, en inglés). Specs `Herramientas/specs/mkspecs_cuphead4.py`, voces `Cuphead/voces4/`, flow ElevenLabs Cuphead `8xhoSTVTOkNEYS6vdUZH`.
  - **REGLA DEL USUARIO: nunca usar canales en español como fuente de datos** (lo acusaron de plagiar a un canal hispano). Nintendúo (español) queda prohibido para lotes nuevos. Ojo con canales que *parecen* ingleses pero son hispanos doblados: Powerbazinga TV ("15 CUPHEAD SECRETS") tiene carteles "SECRETOS DEL MUNDO 2" → descartado. Revisar la hoja de fotogramas antes de usar una fuente.
  - Battle Bee no tiene marca en las esquinas, así que el `fit` puede ir casi a lo ancho (`x=60 w=1800`) para que entre el jefe completo (la vaca y su carreta están en el borde derecho). Pero mete placas negras con número, memes pegados (The Rock, un hombre de traje a la derecha en 43.3-44.5 s), textos amarillos propios y zooms con barra negra: todos se esquivan con la hoja fina.
  - Revisar que no se repita un dato de lotes anteriores (grep de los subtítulos en `specs/`).
- **2026-12-09, Mario Odyssey lote 1 (Short01-05 en `MarioOdyssey/`):**
  - **Fuente:** Glitchtastick "45 Secrets You Missed in Super Mario Odyssey" (`b8wvnxTjZlA`, en inglés, 1080p60, en `Descargas/b8wvnxTjZlA/`). Specs en `Herramientas/specs/mkspecs_odyssey.py`. Flow ElevenLabs: "Bozz Killer - Shorts Mario Odyssey" `DeYdqcWvrJEIMSSJAhCT`. Se usan las plantillas de Mario (el logo "Super Mario" sirve para cualquier juego de la saga).
  - **Marcas de la fuente:**
    - Número de dato grande arriba a la izquierda (x<330 y algo más: en el fit asomaba el borde, así que va `x=380 w=1180`).
    - "Assist Mode" abajo a la derecha y el contador de lunas arriba a la derecha.
    - **Montajes propios del autor**, que se esquivan con la hoja fina: placas de texto, gente en T sobre la luna, el perro gigante superpuesto, el retrato de Napoleón en fantasma y el subtítulo "How are my kids".
  - **Descartados por falta de imagen limpia:** las cartas Hanafuda (solo hay una tabla del autor) y la civilización lunar (solo montaje).
  - **Canales a evitar como fuente:** "Jump Of Time" y "La Venganza de los Electroalces" tienen títulos en inglés pero parecen hispanos. Glitchtastick e IGN son ingleses.
  - **La fuente corta cada ~0.5–1 s** (un plano por reino): hay que planear los clips sobre la hoja de 0.5 s, si no se cuelan planos ajenos.
  - **Voces:**
    - Guiones de ~25 palabras dieron 8.5–9.6 s: demasiado. Para el cuerpo de Mario hay que escribir **~20–22 palabras**, lo que da 6.4–7.5 s.
    - Nombres extranjeros escritos a lo fonético ("Molusc Lansér") salen bien en la PVC; whisper los transcribe como "Molusk Lancer".
    - Bajadas con el `preview_url` de `creative_get_generations` + curl, sin tocar la firma.
  - **Freezedetect:**
    - Mario dormido y Mario flotando en el aire son quietos de verdad → still con zoom.
    - El 1-1 de NES en pantalla chica da falsos positivos (Mario se mueve).
  - **Subtítulos:** desfasar el corte del plano ~0.15 s después del comienzo de la palabra que lo nombra. Si el corte cae justo en la palabra, la imagen llega tarde: "DIXIE" se veía sobre el cartel de Cranky.
  - **Nuevo en el scratchpad:** `hoja.py` (hoja de seek exacto con etiqueta de tiempo). Si la sesión se borra, se rehace en un minuto: ffmpeg `-ss T -frames:v 1` por cuadro, después `tile`.
- 2026-12-10, lote 5 (Cuphead Short22-26): rehecho tras "curiosidades medias pelotudas". Datos elegidos por solidez (secreto real, referencia clara, detrás de escena con número), sin remates raros.
  - Fuentes en inglés: Wildfire `ZLFwhGHA-tI` (gameplay limpio de fases secretas), The Leaderboard `1xwGjvpAP4Y` (escudo amarillo con número arriba-izq, x<230 → nunca recortar con x<240) y DYKG `8PFg7zrFz34` (720p → reescalar a 1080; bordes de sprites a los lados).
  - Las pantallas fijas (retrato de la tortuga, selección de M. Bison) disparan freezedetect: usarlas como `still` con zoom.
  - Specs en `Herramientas/specs/mkspecs_cuphead5.py`; ahora cada clip puede llevar su propio `src`, así que un short mezcla varias fuentes.
- **2026-12-11, lote Mario 2D (Short01-05 en `Mario2D/`):** el usuario pidió Marios viejos en 2D porque Odyssey no es popular en su público. Specs en `Herramientas/specs/mkspecs_mario2d.py`, voces en `Mario2D/voces/`, flow ElevenLabs "Bozz Killer - Shorts Mario 2D" `3ZmEL1OcBKaEW5G48ebA`.
  - **Datos sacados de varias fuentes en inglés, una por dato** (no un solo largo de N curiosidades): DidYouKnowGaming SMB3 `_55s6H_49Rk` (traje centauro, Mario 3 para PC de id Software, Chomp por el perro del vecino de Miyamoto), IGN News `yzeKIoMKI2E` (Mario le pega a Yoshi, lo confirma Hino) y Gaming Historian `2EUYSN5aFcE` (SMB2 es un sueño).
  - **"Nintenduo World" es el canal inglés de Nintendúo:** probablemente el mismo guion traducido, así que se evita igual que el español.
  - **Imagen de gameplay limpio aparte** (longplays y clips sin marcas). El `src` por clip permite mezclar 2-3 fuentes por short. Los planos `box` sobre un NES de 4:3 a 560x480 o 320x240 dejan a Mario grande en el vertical. Hay que medir la posición con un fotograma con `drawgrid` antes de fijar el recorte.
  - **Las entrevistas de DYKG (Miyamoto, gente sentada) disparan freezedetect** → van como `still` con zoom. Ojo: un `box` que cruza un corte de plano deja un fondo gris vacío.
  - **Verificar lo que muestra el final antes de grabar la voz:** en SMB2, Mario aparece durmiendo; no se ve que despierte. Se regrabó "aparece durmiendo" en vez de "se despierta".
- **2026-12-14, Silksong lote 1 (Short01-03 en `Silksong/`), primer "tridente diario":** DLC Sea of Sorrow, salido el 11 dic.
  - **Plantillas nuevas** sacadas del short propio "Jefes de Hollow Knight" (`1jiEq2rl0CM`, 1080x1920 59.94 fps, AV1): `Intro_Silksong.mp4` 1.735 s y `Gatitos_Silksong.mp4` 0.734 s (Hornet con los gatitos de casco verde). Cuerpo Silksong: **6.83 a 7.98 s**.
  - **Fuentes en inglés:** Kilroy Was Here "Secret Parasite Interactions" (`GS-7FANuSa0`, 1080p30, con zooms y textos propios a esquivar) y HarryNinetyFour "Secret Boss (Plasmidia)" (`t_k95EOymRM`; los datos salen de la descripción del video, que trae los pasos). El DLC es tan nuevo que no hay largos de curiosidades: los datos salen de videos cortos de un solo secreto. El "Secrets you may have missed" de zipper no tiene narración y son consejos de guía, no sirve.
  - Specs en `Herramientas/specs/mkspecs_silksong.py`. Flow ElevenLabs "Bozz Killer - Shorts Silksong" `M8IxRxl2lFGK2YxZKDtS`.
  - **Hornet es chica en el gameplay:** los `box` de 540x960 la dejan detrás de los subtítulos (y 1080-1460). Con `box` de 405x720 y el recorte bajado (y=360) queda arriba de los subtítulos y grande.
  - **Menús de inventario** (grilla de peces): solo se mueven cuando cambia el cursor; medir con freezedetect sobre el recorte antes de elegir el tramo.
  - Pendientes de este DLC para otro día: el Capitán Bluebood que queda gritando si le llevás el parásito (solo con editor de partidas), y el diálogo nuevo de Zylotol.
- **2026-12-15, Cuphead lote 6 (Short27-31):** sin bajar nada nuevo. Salió todo de dos fuentes ya descargadas: The Leaderboard `1xwGjvpAP4Y` (de 107 datos solo se habían usado unos 6) y DYKG `8PFg7zrFz34`. Specs en `Herramientas/specs/mkspecs_cuphead6.py`, voces en `Cuphead/voces6/`.
  - Antes de buscar una fuente nueva, revisar los largos que ya están en `Descargas/`: el de 107 datos todavía tiene material.
  - **Las imágenes que la fuente pega encima del gameplay** (el slime de Dragon Quest, las láminas de yokai) son quietas aunque el fondo se mueva: freezedetect las marca. Van como `still` con zoom.
  - En The Leaderboard, el tramo del ejército de Mugmans (1016-1024) tiene el crédito "@STEVE BLOCKHEAD" arriba a la derecha: `fit` con `y=260`.
  - Ojo con las transiciones con barrido de la fuente (L 327.5-328.2): en la hoja de previa del short se ven como un plano borroso o negro.
- **2026-12-15, Mario clásico lote 2 (Short05-09 en `MarioClasico/`):** fuentes en inglés: Llennox "50 Useless Facts About Super Mario Bros." `G98T8f-IWpc` (los datos) y el longplay sin comentarios de RetroGame.Stream `K5yqXTh1IUw` (512x480, limpio, ideal para gameplay de NES). Specs en `Herramientas/specs/mkspecs_clasico2.py`, voces en `MarioClasico/voces2/`. Lecciones: (1) los guiones de ~20 palabras salieron cortos (5.3-5.9 s) para el cuerpo de Mario: hay que apuntar a 24-26 palabras o sumar un remate ("Fíjate bien…", "Pobre Mario"); (2) Llennox mete imágenes fijas (caja, Bowser de NES) que dan freeze: van como `still` o se reemplazan por el longplay; (3) en el longplay, cuando Mario está quieto también da freeze (ej. 535.5, 1120.5): elegir tramos donde corre; (4) nuevo en `render_short.py`: `still` con `pad=True` (+`padoff`) para pantallas de texto o la caja completa sin estirar a 9:16.
- **2026-12-18, Cuphead lote 7 (Short32-36):** otra vez sin bajar nada: todo de The Leaderboard `1xwGjvpAP4Y` (King Dice/Cab Calloway 629-643, Porkrind/Wonder Boy 644-653, Hilda/Contra Hard Corps 653-663, medusa de la demo 838-845, jefes cortados de King Dice 851-859). Specs `Herramientas/specs/mkspecs_cuphead7.py`, voces `Cuphead/voces7/` (tomas c32a, c33b, c34b, c35a, c36a).
  - Créditos de otros canales que la fuente pega arriba a la derecha ("@SHADOWSERG" en Contra, "@META EXPLORES TWITCH" en los jefes cortados): `fit` con `y=240-260`.
  - En la tienda de Porkrind el menú de armas entra a ~644.7: el primer plano del cerdo dura como mucho 0.55 s desde 644.1.
  - Las láminas que la fuente pega encima (el cerdo de Wonder Boy, la pantalla de la tienda) dan freeze aunque vayan como `fit` sobre fondo difuminado → `still` con `pad`.
  - El jefe de cartas cortado está quieto en 850.9-851.5: arrancar en 851.6.
- **2026-12-21, lote de 15 (Mario Short10-14, Cuphead Short37-41, Silksong Short04-08):** guiones y fuentes en `Herramientas/specs/lote15_datos.py`, specs en `Herramientas/specs/mkspecs_lote15.py`. Voces en `MarioClasico/voces3/`, `Cuphead/voces8/` y `Silksong/voces/` (k4-k8).
  - **Cortes y subtítulos escritos en tiempo de la voz original:** el script aplica solo el `atempo`, el LEAD y el retraso del corte. Cambiar la velocidad de una toma ya no obliga a rehacer los tiempos. ElevenLabs devuelve los tiempos por palabra con cada generación, así que no hace falta whisper.
  - **Hornet y Trobbio siguen quedando detrás de los subtítulos con `box`** cuando están pegados al piso. Lo que funciona: `fit` casi cuadrado (620-740 px de lado, con el borde de abajo cerca de y=1080). El personaje queda grande y arriba del texto, y el desenfoque solo ocupa la franja de los subtítulos.
  - Los planos quietos de escenas oscuras (salida de la carrera, Kin's Hunger) van como `still` con `pad`: el negro se funde con la escena.
  - `-ss` no lee un JPG: pasarlo antes a un mp4 de 1 s.
  - "BAÑARTE" lleva la Ñ (Anton la tiene); sin ella cambia la palabra.
  - Fuentes de Silksong: Thienna `FHOds2x3q4o` y `Ewk0cTwAD34`. Título propio arriba (y<360) al empezar cada dato y comentarios de YouTube pegados a la derecha.
- **2026-12-25, Mario clásico Short15-19:** Hermano Martillo que persigue, Koopa del 8-2 en Europa, Koopa que camina en el aire, plataforma asesina del 6-3, caparazón de 8.000 puntos. Guiones y respaldo en `MarioClasico/voces4/guiones.md`, specs en `Herramientas/specs/mkspecs_clasico4.py`.
  - 25-28 palabras dieron 6,5 a 8,2 s de voz; las dos de 8,17 s van con `atempo` 1.07.
  - Los clips de @MarioBrothBlog dentro del video de Llennox traen cartel arriba (y<232) y crédito abajo (y>990): recortar entre esas dos líneas.
  - `freezedetect` marca los planos del NES con fondo fijo y un enemigo chico moviéndose: mirar la tira antes de tratarlos como congelados.
  - No frenar para que el autor apruebe la voz ni los guiones: pidió hacerlos "como siempre".
