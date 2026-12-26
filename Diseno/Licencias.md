# Licencias de assets — auditoría para Steam

Revisión del 2026-12-21. "Usado" quiere decir que se llega a él desde el menú principal, siguiendo las referencias entre escenas, recursos y scripts. Es un análisis estático: puede faltar algo que se cargue de una forma rara. No es asesoramiento legal.

## 1. Rojo: hay que sacarlo antes de publicar nada

| Archivo | Qué es | Dónde suena | Certeza |
|---|---|---|---|
| `assets/audio/nix_theme.mp3` | Banda sonora de **Argentum Online** ("Nix") | Menú principal y pueblo de Nix | Audio idéntico al de Descargas |
| `assets/audio/Sonidos/Combat/Placeholder/Backstab.wav` | Efecto de **Elden Ring** | Puñalada por la espalda (`Player.cs`) | Audio casi idéntico (0,994) |
| `assets/audio/Sonidos/Combat/Placeholder/Stun.mp3` | Efecto de **Elden Ring** ("Poise Broken") | Aturdimiento de enemigos (`Enemy.cs`) | Audio idéntico |
| `assets/audio/Musica/Prueba/LogoPrueba.wav` | Probable fragmento de la banda sonora de **The Odyssey** (Göransson) | Logo de la apertura | Coincidencia parcial (0,44): **confirmar con el autor** |

**Hecho el 2026-12-21:** todo lo de Hollow Knight/Silksong (`external/HollowKight`, `HornetExtracted`, el enemigo Hornet) fue a la Papelera.

## 2. Amarillo: depende de un dato del autor

### Música de Suno (12 archivos)
`LaTejedora`, `ArtemisaFase1` y `2`, `EntrenamientoBerserk`, `EntrenamientoCalentamiento`, `EntrenamientoEnSerio`, `PozoDelAmo`, `RitoAltarNegro` y `RitoAltarNegroFase2`, `HuidaLlamas`.

- Con el **plan gratis**, las canciones son solo para uso no comercial, y suscribirse después [no las habilita por defecto](https://help.suno.com/en/articles/2425729).
- Descargadas **con suscripción activa**, [se pueden usar en videojuegos](https://help.suno.com/en/articles/9601665).
- **Confirmado por el autor el 2026-12-21: se hicieron con plan pago.** Falta guardar el comprobante de la suscripción.
- **Duda abierta, Artemisa (2026-11-13):** una nota de ese día dice que se acabaron los "créditos gratis" de Suno. Hay que comprobar que la suscripción ya estaba activa en esa fecha. `ArtemisaFase2` es la misma pista acelerada, así que depende de lo mismo.

- **2026-12-22:** `Ambiente/CuevaEsmeralda.ogg` (Emerdeep) y `Ambiente/MinaPulso.ogg` (Deep Shaft Pulse), `Ambiente/UllatorpMercado.ogg` (Bustling Market Square) y `Ambiente/NixPesquero.ogg` (Sunny Fishing Village), generadas y descargadas ese día. Falta confirmar que la suscripción estaba activa.
- **2026-12-25:** `Carrera/Persecucion.ogg` (War Cry Chase), descargada ese día. Falta confirmar que la suscripción estaba activa.

### ElevenLabs (voces, sonidos y músicos de pueblo)
- Voces y sonidos: uso comercial [solo con plan pago](https://elevenlabs.io/terms-of-use) al generarlos.
- Música (`FlautaMuelle`, `MesonDuo`, `DuoViolinTambor`, `LaudBardo`): permitida en [juegos indie](https://elevenlabs.io/music-terms), es decir, menos de USD 500.000 por juego y menos de USD 1.000.000 por año en total. Por encima hace falta otro plan.

### Packs para revisar
| Pack usado | Qué falta |
|---|---|
| `weisinx7/earth_element_magics` (hechizos de tierra) | El autor pide [**comprarlo** para uso comercial](https://weisinx7.itch.io/earth-element). Si se bajó gratis, hay que pagarlo |
| `Chars/Arthur`, `Chars/ArthurViejo`, `spr_Archer*` | Sin licencia ni autor identificado |
| `Chars/Zombies` | Parece ser [Zombie Enemy Pack](https://kbpixelart.itch.io/zombie-enemy-pack) (KBPixelArt, pago). Falta comprobante y licencia |
| `Chars/Granthin`, `sprites/npc_warrior`, `sprites/dalmatian`, `CharacterPacks/Cat`, `Fire Warrior` (Dreamir) | Sin licencia guardada |
| `VixMix/VfxMix` (pago) | La licencia vista es la del pack gratis; guardar la del pago |
| `sprites/deco`, `sprites/tiles`, `sprites/misprite`, `backgrounds` | Mezcla de ChatGPT, PixelLab y piezas propias. No se rastreó archivo por archivo |

### Cláusulas sobre IA
- **KBPixelArt** (protagonista y otros) prohíbe usar sus assets en "automated content generation systems".
- **GandalfHardcore** prohíbe usarlos para entrenar IA.
- Usar un cuadro del protagonista como referencia en PixelLab **podría** chocar con la primera. Conviene preguntarle al autor y, mientras tanto, usar como referencia solo personajes propios.

## 3. Verde: licencia que permite uso comercial

Ninguno se puede revender ni compartir suelto, salvo los CC0.

| Autor o pack | Crédito |
|---|---|
| LuizMelo (Evil Wizard 3, Wizard Pack, Medieval Warrior 2, Ghost Warrior 2) y Pet Dogs Pack: CC0 | Opcional |
| KBPixelArt (protagonista, Bandits3, SkeletonEnemyPack) | Opcional; lo pide si promociona el juego |
| Dreamir (Elves Pack, Bandits2, Viking) | Opcional |
| Szadzi (Fondos, tileset, SSW, `_PNG`) | Opcional. **No usar en logos ni marcas** |
| Sven Thole (Bandits) | **Obligatorio** |
| unTied Games (Super Pixel Fantasy FX 2 y Projectiles 3) | **Obligatorio** |
| Pozac (Giant Boss Pack), stickyrice1911 (Mushroom Monster) | Opcional |
| Papoy Core (Fantasy #29, Effect Packs), pixel-boy FreeMix | Opcional |
| GandalfHardcore, SpellSoft Pixel (SoulslikeKnight) | No lo exigen |
| Bird Animation Template, Training Dummy, General Weather | Opcional |
| TomMusic Free Fantasy 200 SFX | Opcional |
| PixelLab: [los términos](https://www.pixellab.ai/termsofservice) dan la propiedad y permiten uso comercial | — |

## 4. No llega al juego, pero está en el proyecto

- `Mapas/MidirArena*`, `Enemigos/Lugia` y las imágenes `midir_*.png` de la raíz: material de videos. El sprite es un pack pago de shinobuGaen, pero **el nombre y la recreación son de Dark Souls 3**.
- `backgrounds/MV5B…jpg`, `88e8…jpg`, `image.webp`: imágenes bajadas de internet, sin uso encontrado.
- Mapas de prueba (`Roster`, `EnemyLookAll`, `NixTest`, `Prueba*`, `MapaVideo*`).

Godot exporta por defecto **todos los recursos del proyecto**, se usen o no. Al armar la versión de Steam hay que excluir estas carpetas o exportar solo las escenas necesarias.

## 5. IA: qué declarar en Steam

El cuestionario pide declarar el contenido hecho con IA que llega al jugador. En Jekyria:
- **Arte:** PixelLab (personajes, enemigos, escenarios) y ChatGPT (fondos y piezas)
- **Voces y sonidos:** ElevenLabs
- **Música:** Suno y ElevenLabs

## 6. Créditos obligatorios

```
Bandits — Sven Thole
Super Pixel Fantasy FX Pack 2, Super Pixel Projectiles Pack 3 — Will Tice / unTied Games
```

Por cortesía conviene sumar a todos los autores de la sección 3.
