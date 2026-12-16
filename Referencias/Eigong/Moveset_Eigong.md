# Eigong (Nine Sols) — catálogo de ataques

Fuentes (solo referencia, no se republican):
- `TrueEigong_nohit.mp4` — True Eigong sin golpes, solo parry perfecto (4:10).
- `Eigong_nodamage_final.mp4` — combate completo sin daño + final (12:02).
- `guia_transcripcion.txt` — guía de ataques fase por fase (Mordrukk666, nQZkOJGhoys).
- `cuadros/true_XX.png` — hojas 4x3, un cuadro cada 2 s del video True Eigong.

Idea central del combate: **reactivo, no agresivo**. Casi todo se desvía (parry); el daño real entra
en ventanas concretas (cuando te atraviesa, después del orbe, después de la caída en rojo).
Cada ataque tiene una **lectura de postura** de menos de 1 s. Los ataques **rojos** no se pueden
desviar normalmente: se saltan, se esquivan o se contraatacan con una contra cargada.

## Fase 1
1. **Postura alta (espada arriba)** — tajos largos con retrasos. Ventana si el tajo te atraviesa.
2. **Postura baja (espada al piso)** — ráfaga de tajos cortos y rápidos. Solo parry, sin ventana.
3. **Tajo deslizante** — te atraviesa mientras envaina, y detrás de ella caen 3 cortes rápidos. Siempre deja ventana.
4. **Talismán rojo** — levanta un talismán rojo, salta y cae: hay que saltar y desviar. Suele repetirlo varias veces.
5. **Orbe rojo** — el mismo aviso rápido, pero levanta un orbe: contra cargada justo al aterrizar. Siempre deja ventana.
6. **Caída en fuego rojo** — salta y baja con un tajo rojo. En fase 1 siempre va pegada al tajo deslizante.

## Fase 2 (suma)
7. **Cuatro ondas** rojo-blanco-blanco-rojo: saltar la roja, desviar las blancas en el aire, saltar la última.
   Variante de 3 ondas (rojo-blanco-blanco) + tajo deslizante si la espada no se pone roja.
8. **Talismán rojo + tajo hacia arriba** — después del talismán, 1 tajo ascendente y otro rojo; al aterrizar sube una columna de fuego rojo, y encadena al orbe.
9. **Talismán rojo + 2 tajos hacia arriba** — te devuelve al piso y remata con un tajo rojo hacia abajo: contra al aterrizar.
10. Las combinaciones de la fase 1 ya se mezclan libremente.

## Fase 3 (suma)
11. **Desaparece + cortes de pantalla completa** — 3 (a veces 6) cortes horizontales de lado a lado:
    desviar, desviar y esquivar o saltar el tercero (rojo). Único aviso: que desaparezca.
    Sigue con un ataque de la fase 2, casi siempre el talismán rojo.
12. Después de talismán rojo → 2 cortes anchos → tajo rojo abajo, **siempre se queda quieta**: ventana para curarse.

Ritmo que repite el jugador: "pop pop boom" (desvío, desvío, contra).

---

## Adaptación a nuestro juego (2026-12-15) — implementada en `LiderSamurai.cs`

Reglas que cambian respecto de Nine Sols:
- **Blanco = se puede parar. Rojo = no** (cruz roja en el aviso): se salta o se esquiva. En Nine Sols lo rojo se contraataca con la contra cargada; nosotros no la tenemos.
- **Sellos** en lugar de talismanes y daño interno: cada parry le planta un sello (máximo 5). El próximo golpe que le entra los detona: 9 de daño extra por sello, y con 3 o más **tambalea** 1,1 s.
- Las tres fases de Eigong son **tres tramos de una misma barra** (100-66 %, 66-33 %, 33-0 %). La fase 2 bestial (Kenshin) va después y está **sin diseñar**.
- Contra el ciclo de dash (0,78 s) y el salto simple (~89 px): las ondas rojas miden 30 px de alto y las líneas rojas de pantalla van a 12 px del piso.

| # | Ataque | Tramo | Lectura | Respuesta | Ventana |
|---|---|---|---|---|---|
| 1 | Postura alta | 1 | Espada arriba, destello blanco, espera al azar (0,3-0,85 s) que **se estira mientras tengas el parry abierto** | Parry a destiempo = castigo | Si te atraviesa queda de espaldas 0,55 s; a veces encadena un segundo tajo |
| 2 | Postura baja | 1 | Hoja al piso, destello bajo | 3 cortes rápidos, parry a cada uno | Ninguna (pero carga sellos) |
| 3 | Iai deslizante | 1 | Agachada con la mano en la empuñadura | Parry al cruce; después salir de la franja que recorrió, donde se abren 3 **cortes rojos tardíos** | Envainada y de espaldas |
| 4 | Talismán rojo | 1 | Talismán en alto + cruz roja | Salta, se queda colgada sobre vos (te sigue y se traba) y cae: esquivar de costado | Corta. En el tramo 1 siempre sigue con el iai |
| 5 | Orbe rojo | 1 | Mismo aviso pero un **orbe** | Cae en el lugar y suelta dos ondas rojas bajas por el piso: saltarlas | **La grande**: 1,1 s quieta |
| 6 | Cuatro ondas | 2 (la abre) | Destello por onda | Roja baja = saltar; blanca a la altura del pecho = parry, que la **devuelve contra ella**. Variante R-B-B + iai | Al final |
| 7 | Talismán ascendente | 2 | Talismán | Caída roja → tajo ascendente blanco (parry) → caída roja con **columna de fuego** → orbe | La del orbe |
| 8 | Cortes de pantalla | 3 (la abre) | **Desaparece** | Tres líneas de lado a lado: blanca al pecho (parry, o agacharse), blanca, roja a los pies (saltar). Vuelve cayendo en rojo sobre vos | **Siempre se queda 1,6 s quieta** (para curarse) |

Elección por puntaje (distancia, si estás en el aire, si te curás → iai de castigo, sin repetir).
