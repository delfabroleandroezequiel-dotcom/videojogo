# Publicación: My First Malenia Was a Mushroom (Jekyria)

## Archivos

| Qué | Archivo |
|---|---|
| Video en inglés (5:44, 1080p, −14.8 LUFS) | `MaleniaHongo_EN.mp4` |
| Original de Bozz Killer (`A0k3mHr7DVA`) | `fuente/original.mp4` (+ subs automáticos en español) |
| Guion traducido, párrafo por párrafo con tiempos | `Guion_EN.md` |
| Voz (Tess "Direct and Grounded", eleven_v4, 2 tomas) | `Voz/toma1.mp3`, `Voz/toma2.mp3` |
| Fondo sin voz (Demucs htdemucs) | `sep/htdemucs/original/no_vocals.wav` |
| Armado | `build/mix.py` (mezcla) → `build/build.sh` (render) |
| Miniatura | `Miniatura_MaleniaHongo.jpg`: misma fórmula que la de Artemisa (casco de Malenia → flecha verde → el hongo en pixel art con contorno blanco, sobre la cueva del video con halo rojo, sin texto). Se arma con `mini/mini.py`. |

**Cómo está hecho:** la imagen es la del original, sin tocar. La voz en español se sacó con Demucs y cada párrafo en inglés arranca donde arrancaba el párrafo en español. P10 va al 1.043× para no pisar el chiste del "manco"; el resto está a velocidad normal. En los huecos sin narración (los clips de Bob Esponja, el grito) vuelve el audio original completo.

## Arreglos (25 nov)

- **Bob Esponja en inglés:** 0:21–0:32 usa el audio original de "I don't need it… I NEED IT!" (`fuente/en/m5uayeTCYJQ.mp4`, alineado por correlación de música y efectos, `build/align.py`). En 1:23, "Acércate, viejo" pasa a ser "Bring it on, old man! Bring it on!" (Band Geeks, `fuente/en/pRDY6lmvAF4.mp4`).
- **"0.78" y "0.58":** la coma se borra con delogo y en su lugar se dibuja el punto (en `build/build.sh`).

## Quedan como están

- El grito de 1:40 ("¡Golía!") es de un meme con una persona real. Es solo un grito, no un clip doblado.
- El grito de Bob Esponja de 3:36 viene del doblaje latino, pero no tiene palabras.
- "BOSQUE DE LOS LOBOS" (4:18) es el cartel de zona del propio juego.

## Título (elegir uno)

1. **My First Malenia Was a Mushroom** ← recomendado (parte 1, antes de Artemisa)
2. I Tried to Put Malenia in My 2D Game… and Made It Impossible
3. Malenia, but She's a Mushroom

## Descripción

> Before Artemisa, my first attempt at bringing Malenia into my 2D metroidvania, Jekyria, was… a mushroom.
>
> Lifesteal on every hit, a Waterfowl Dance rebuilt with code-generated neon slashes, a Scarlet Bloom — and one version that was literally impossible to dodge. This is what it taught me about designing hard but fair bosses.
>
> 0:00 A mushroom that wants to be Malenia
> 0:32 Why Malenia works
> 1:44 The mushroom
> 2:09 Rebuilding the Waterfowl Dance in 2D
> 3:05 Scarlet Bloom
> 3:20 The attack that couldn't be dodged
> 4:35 Hard, but fair
>
> #EldenRing #Malenia #Metroidvania #IndieGame #GameDev

## Etiquetas

malenia, elden ring, waterfowl dance, metroidvania, indie game, game dev, devlog, boss design, souls like, jekyria
