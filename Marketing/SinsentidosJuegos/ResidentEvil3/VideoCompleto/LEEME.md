# Resident Evil 3 (1999), video completo

Título, descripción y etiquetas para subirlo: `Publicacion.md`.

- **Video:** `ResidentEvil3_Completo.mp4` (1080p, unos 23:25). `ResidentEvil3_Completo_liviano.mp4` es solo para mirarlo en el teléfono, no para subir.
- **Miniatura:** `Miniatura_RE3.jpg` (1280x720).
- **Voz:** Bozz Killer (ElevenLabs v3). Tomas usadas: 1a, 2a, 3a, 4b, 5b, 6a, en `tomas/`.
- **Guion:** `guion_1.txt` a `guion_6.txt`.
- **Planos:** `planos.txt`, atados a las palabras del guion (el formato está explicado arriba del archivo).
- **Fuente:** `Descargas/ResidentEvil3/re3_video.webm` y `re3_audio.m4a`.
- **Placa:** "Inspector Bozz presenta" a los 11 segundos, igual a la de Don Bozz.
- **Música:** "Ruins" (Undertale), la del comienzo de Brian, en nueve bloques (líneas `MUS` de `planos.txt`). Se calla en las escenas del juego.

## Título (propuestas)
1. Resident Evil 3 no tiene ningún sentido
2. El peor rescate de la historia de los videojuegos
3. Todo lo que no cierra en Resident Evil 3

## Volver a armarlo
`py -3.12 -X utf8 build.py <carpeta temporal> <carpeta de transcripciones> 1a2a3a4b5b6a`

Con `plan` al final solo calcula la duración y avisa si algún plano no engancha.
