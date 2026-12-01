# Deep in the Rabbit Hole

Juego 3D de supervivencia, exploración y minería hecho en **Godot 4.7 (C#)** para el curso Introducción al Desarrollo de Videojuegos de la Universidad de los Andes (2026).

Caíste por un agujero hecho por unas alimañas y apareciste en un extraño sistema de minas. Excava túneles, junta minerales, mejora tu pico y tu espada, y busca la grieta que baja al siguiente nivel. De día la mina es tuya; **de noche las criaturas salen a buscarte** y van directo a tu campamento, rompiendo paredes si hace falta. Atraviesa los tres niveles (Túneles superficiales, Cavernas medias y Las profundidades) y vuelve a ver el cielo.

**Equipo:** Joaquín Cárdenas Peña · Jorge Beltrán Arancibia

## Jugar

- **Descarga (Windows):** [itch.io](https://joaquincardenasp.itch.io/deep-in-the-rabbit-hole)
- **Trailer:** [YouTube](https://youtu.be/n7e6iXDaBhw)
- **Desde el código:** abrir la carpeta con Godot 4.7.1 **.NET** y ejecutar (F5). La escena principal es el menú de inicio.

### Cómo se gana y se pierde

- **Ganas** si sales de la mina por la grieta del nivel 3.
- **Pierdes** si mueres o si destruyen tu campamento.

### Controles

| Tecla | Acción |
|---|---|
| W A S D | Moverse |
| Shift | Correr |
| Espacio | Saltar |
| Mouse | Mirar (rueda: zoom en 3ª persona) |
| Clic izquierdo | Usar lo de la mano: minar (pico), atacar (pico o espada), comer o beber |
| 1 – 6 | Elegir casilla de la hotbar |
| E | Interactuar: cofre, cama (guardar), estación de mejoras, barril, grieta |
| Tab | Mochila (mouse encima + 1–6 para ponerlo en la hotbar) |
| M / J | Mapa / diario de objetivos |
| L | Lámpara del casco |
| V / R | 1ª o 3ª persona / cambiar de hombro |
| Piedra, carbón o trampa en la mano + clic | Construir barricada, antorcha o trampa |
| F5 | Guardar |
| P | Pausa |
| H | Ayuda en pantalla |
| Backspace | Guardar y volver a la pantalla de inicio |
| Esc | Cerrar la pantalla abierta; si no hay ninguna, guardar y salir del juego |

### Cheats (funcionan también en el ejecutable)

| Tecla | Cheat |
|---|---|
| F1 | Volar atravesando bloques (sin salir del mapa por arriba ni por abajo) |
| F2 | Cambiar entre día y noche |
| F3 | Recursos: piedra, carbón, hierro, comida, agua y trampas |
| F4 | Datos en pantalla: FPS, cheats activos y qué decide la IA del enemigo más cercano |
| F6 | Vida infinita (sin daño, sin hambre ni sed) |
| F7 | Ver la salida a través de las paredes (también en la brújula y el mapa) |
| F8 | Pasar al siguiente nivel |
| F9 | Pico, espada, antorchas y campamento al máximo |

## Qué tiene

- **Mundo de bloques destructibles** generado por salas a partir de una semilla, cargado y descargado alrededor del jugador. Tres niveles con salas diseñadas a mano (la salida, nidos de hormigas) y salas al azar (minerales, gas explosivo, cofres con notas que orientan hacia la salida).
- **Ciclo de día y noche:** de noche aparecen enemigos que atacan al jugador y al campamento.
- **IA de enemigos** (zombie, araña, topo, hormiga, conejo), con el modelo del curso:
  - *Decision Making:* cada enemigo decide con un **árbol de decisión** (`Enemies/AI/DecisionTree.cs`);
  - *Path Finding:* **A\*** sobre la grilla de bloques (`Enemies/AI/AStar.cs`, `GridGraph.cs`); quien rompe bloques los trata como un camino caro;
  - *Velocity Computation:* Seek, Flee, Wander, Arrival y Separation (`Enemies/Behaviors/Steering.cs`).
- **Supervivencia:** vida, hambre y sed; daño por caída; campamento con vida propia.
- **Progreso:** estación de mejoras (pico, espada, antorchas, campamento), hotbar, mochila, diario de objetivos, mapa y brújula. Se guarda en `user://savegame.json`.

## Desarrollo

- **Requisitos:** Godot 4.7.1 .NET y el SDK de .NET 8.
- **Tests de lógica** (sin Godot): `dotnet run --project Tests/GameLogic.Tests`
- **Tests de integración** (GdUnit4): definir `GODOT_BIN` con la ruta al ejecutable de Godot y correr `dotnet test "Afterlife Thingy.csproj" --settings .runsettings`. Usan una partida propia (`DITRH_TESTS=1`), nunca la del jugador.
- **Exportar:** `godot --headless --export-release "Windows Desktop" build/windows/DeepInTheRabbitHole.exe` (necesita las plantillas de exportación de 4.7.1 mono).
- **Modelos 3D:** se generan con scripts de Python para Blender en `Assets/Models/_tools/` (ver `LEEME.txt`).

### Carpetas

| Carpeta | Contenido |
|---|---|
| `Player/` | Jugador y sus componentes (minar, combatir, construir, hotbar, cámara) |
| `Enemies/` | Enemigos, sus comportamientos y la IA (`AI/`) |
| `World/` | Bloques, salas, generación y props (cofres, grieta, gas, antorchas) |
| `Camp/` | Campamento y mejoras |
| `Systems/` | Autoloads: estado del mundo y guardado, eventos, audio, flujo entre pantallas, cheats |
| `UI/` | Menús, HUD, mapa, diario, mochila |
| `Data/` | Datos de diseño como `Resource` (niveles, armas, luces, campamento) |
| `Assets/` | Modelos, audio, fuentes y temas |
| `Tests/` | Tests de lógica e integración |

## Créditos

| Asset | Autor | Licencia |
|---|---|---|
| Modelos del jugador, los enemigos, las herramientas y los props | Equipo (Blender) | Propios |
| Efectos de sonido (Impact, Interface, RPG Audio, Sci-fi Sounds) | [Kenney](https://kenney.nl) | CC0 |
| Ambiente de día: *Loopable Dungeon Ambience* | JaggedStone ([OpenGameArt](https://opengameart.org/content/loopable-dungeon-ambience)) | CC0 |
| Ambiente de noche: *Dark Cavern Ambient* | Paul Wortmann ([OpenGameArt](https://opengameart.org/content/dark-cavern-ambient)) | CC0 |
| Música: *A Place I Call Home*, *Tha'el Mines*, *Sneaking Around* | Juhani Junkala / SubspaceAudio ([Pack 1](https://opengameart.org/content/jrpg-pack-1-exploration), [Pack 4](https://opengameart.org/content/jrpg-pack-4-calm)) | CC0 |
| Fuente *Pixelify Sans* | The Pixelify Sans Project Authors | SIL OFL 1.1 |
