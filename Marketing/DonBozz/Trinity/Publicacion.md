# Don Bozz #6 — Trinity (publicación)

Es el primer video del giro de Don Bozz a series. Antes de subirlo hay que cambiar el banner, la descripción del canal y el lema: "Ya de grande lo entendí" se puede mantener como frase de cierre.

## Título (elegir uno)
- **A (recomendado):** Trinity: el ÚNICO asesino que Dexter quería SER
  - El personaje va adelante y se entiende sin contexto, lo que arregla el problema que tuvo Homero en la página de inicio. Tiene una palabra en mayúsculas como en Alanseries ("El Capitán América y su ÚNICO acto EGOÍSTA").
- **B:** La CENA que explica por qué Dexter no mató a Trinity
  - Es la fórmula de la biblia: un objeto concreto y un personaje famoso. Además responde la duda que tiene todo el que vio la temporada.
- **C, para "Probar y comparar":** Por qué Dexter NO mató a Trinity antes

## Miniatura (fórmula del canal: gris → flecha → color, sin texto)
- **Izquierda, en blanco y negro:** Arthur sonriendo en la mesa de Acción de Gracias, el padre de familia ejemplar (4x09).
- **Flecha:** roja, como la del Lalo de Alanseries. Acá el giro es oscuro, no de redención como en Homero.
- **Derecha, en color:** Arthur con la máscara caída, en la cocina con Dexter encima (4x09), o en el refugio del 4x12.
- **Alternativa:** a la izquierda Dexter y Arthur construyendo casas como amigos (4x06), y a la derecha Dexter con el martillo.
- Recortar con contorno blanco sobre el fondo de la casa de los Mitchell (receta de `../Shorts/build/thumb.py`).
- Lithgow tiene que reconocerse a 160 px: cara grande y de frente.

## Descripción
Arthur Mitchell, el Asesino Trinity, es para muchos el mejor villano de Dexter. Pero durante toda la temporada 4 Dexter lo tiene enfrente y no lo mata: se hace su amigo, le pide consejos y hasta le salva la vida. ¿Error de los guionistas? Hay una cena de Acción de Gracias que lo explica todo.

¿Qué villano de Dexter crees que lo entendió mejor? Te leo en los comentarios.

00:00 El mejor villano de Dexter
00:57 El Dexter que no sabe lo que hace
04:30 La cena de Acción de Gracias
07:31 Por qué Dexter no lo mató
08:16 Cada villano es una versión de Dexter
10:04 "Ya terminó"
11:43 Quince años después

(Capítulos tomados del montaje final, 13:38.)

#Dexter #Trinity #DexterResurrection

## Etiquetas (para el campo de YouTube, ~470 caracteres)
dexter, trinity, asesino trinity, arthur mitchell, dexter temporada 4, dexter trinity, dexter resurrection, dexter resurrección, dexter new blood, john lithgow, dexter morgan, trinity killer, dexter analisis, dexter explicacion, dexter final temporada 4, rita dexter, muerte de rita, dexter accion de gracias, kyle butler, dexter series, mejor villano de dexter, dexter español latino, analisis de series, michael c hall, dexter original sin

## Al subir
- Categoría Cine y animación (o Entretenimiento), idioma español, **"No, no es para niños"**. Tiene violencia narrada, así que revisar si corresponde marcar restricción de edad.
- Subir el `.srt` en español.
- Pantalla final: Homero, el de mejor retención del canal.
- Regla 9: no tocar título ni miniatura hasta ~1.000 impresiones.
- **Momento:** *Resurrection* T2 se está emitiendo ahora. Cuanto antes salga, más videos frescos de otros canales tiene para colgarse.

## Archivos finales (2026-12-08)
- **Video:** `Trinity_DonBozz.mp4`. Mide 1920×1080, dura 13:38 y pesa 1,2 GB. Tiene −13,7 LUFS. No va al repo.
- **Subtítulos:** `Trinity_DonBozz.es.srt` (289 cues: narración por palabra + diálogos de los clips).
- **Montaje:** `build/`.
  - `edl.txt` es la lista de planos y `build.py` el script de montaje.
  - Rearmar: `py build.py` (con `--preview` sale en 540p).
  - Revisar: `revisar.py` genera hojas de un cuadro por párrafo.
  - Subtítulos: `srt.py`.
- **Decisiones del montaje, pedidas por el autor:**
  - **Planos:** sin microcortes ni congelados. Se encadenan solo los planos de la fuente de 2 s o más.
  - **Cena:** solo dos momentos con audio, la queja de Arthur y la urna.
  - **Discurso final de Arthur:** recortado.
  - **Rita:** su escena va solo con audio sobre negro, sin sangre ni el bebé en pantalla.
  - **Música:** "Ruins" de Undertale en lugar de Snowdin.
  - **Golpe seco:** antes de "Y lo encuentra" hay un PUM.
- **Subtítulo corregido:** Dexter en la bañera dice "Born in blood. Both of us. Harry was right" (verificado con Whisper medium), no "Arthur".

## Content ID (2026-12-09)
- **Primera subida:** bloqueada en todo el mundo por "Dexter - Hungry Man - S4 E9" (derechos audiovisuales), detectado solo en el gancho, donde iba la cena muda del 4x09. "Dexter: Resurrection #101" también reclamó, pero sin efecto. No es falta para el canal.
- **v2 del archivo:** el gancho (0:00–0:42) se rearmó con planos de otros episodios (iglesia, Dexter, azotea de Tampa, casa de los Mitchell, obra). Hay que borrar el video bloqueado y subir este como nuevo.
- **Siguen siendo del 4x09:** los clips con audio de la cena (5:35, 6:01) y Harry en el auto (7:04). Si el escaneo nuevo los marca, usar "Recortar segmento" en Studio.
- **Lección para los próximos:** Showtime bloquea, no monetiza. No poner material largo de un episodio debajo de la narración en el primer minuto.

## Notas
- Guion: `Guion_Trinity.md`. Narración para ElevenLabs: `Narracion.md` (5 tomas, 69 párrafos).
- **El gancho dura ~45 s** a 150 palabras por minuto (la biblia pide 30 s). Si en la toma queda largo, la frase que se puede cortar es la del Globo de Oro y el Emmy.
- Clips en latino: bajarlos a `Downloads/Dexter/` (no van al repo), como se hizo con Los Simpson.
