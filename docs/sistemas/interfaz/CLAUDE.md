# Interfaz (inventario, registro, equipo)

GTA no ejecuta HTML/CSS: el aspecto se diseña como imágenes PNG (`tools/ui.py`, Pillow → `assets/ui/`) y se dibuja con `CustomSprite` teñido por código, más rectángulos y texto. Los PNG se copian a `scripts/UltimoRefugio/ui/`.

## Piezas (`src/ui/`)
- `UiTheme`: paleta (carbón + acento ámbar, texto claro/atenuado, verde/rojo de estado).
- `UiKit`: panel con cabecera, caja secundaria, casilla redondeada (borde teñido por rareza, resplandor al seleccionar), etiqueta de tecla, barra, texto.
- Recursos: `slot`, `ring`, `glow`, `mannequin`, `si_*` (iconos de hueco). Los iconos de objeto siguen en `assets/icons/` (`tools/icons.py`).

- `WorldPrompt.Show(texto, punto, progreso?)`: con progreso es un aviso de mantener («Mantener [tecla] …») con barra. `SaveIndicator`: «Guardando…/Guardado» en la esquina superior derecha, se apaga en 2 s.
- Menú de partida (`src/menu/`: `GameMenu` lógica, `GameMenuView` dibujo, `MenuRows` filas con icono `mi_*`/`save`, `HoldConfirm`, `ControlsHelp`). Cargar y Nueva partida piden mantener Aceptar con barra.

## Pantallas (`src/bag/`)
- Inventario (`BagMenu`): equipo con maniquí a la izquierda, rejilla de huecos y peso en el centro, ficha del objeto a la derecha. Cruceta izquierda desde la rejilla pasa al equipo.
- Desplegable (`ui/DropdownMenu`): Aceptar sobre un objeto de la rejilla o un hueco lleno del maniquí abre una lista junto a la casilla (derecha o izquierda según el espacio). Flechas/cruceta mueven (la rejilla no), Aceptar ejecuta, Atrás cierra solo el desplegable y otro Atrás cierra la mochila. Opciones no válidas salen atenuadas con el motivo. La lista la decide solo `bag/ItemOptions`; las acciones, `ItemActions`, `Unequip` y `BagMenu` (mover, inspeccionar). Atajos X tirar, Y dividir, LB mover siguen fuera del desplegable. Cada acción anota `Breadcrumb` «mochila: id».
- Equipo (`EquipmentReader`, `EquipmentPanel`, `EquipSlot`): lee del personaje la ropa puesta (gorro, gafas, oído, máscara, camiseta, chaleco, reloj, accesorio, pantalones, calzado), la mochila y la fila de armas (fuego, cuerpo a cuerpo, linterna, arrojadiza).
- Registro (`LootMenu`, `LootEntry`): vehículos y cajas abren su lista; Aceptar coge, Y coge todo, Atrás cierra. Lo no cogido queda en el suelo.
- Cadáver (`CorpseMenu`): rejilla pequeña de 4 columnas con casillas de 56 px (rareza, cantidad, ficha y peso de la mochila); cruceta elige, Aceptar coge, Y coge todo. Lo no cogido se queda en el cuerpo, que se puede volver a registrar.

- Maletero e interior (`vehicles/storage/StorageMenu`): dos rejillas (coche y mochila) con el mismo dibujo de casillas. Panel del motor en el mundo (`ui/WorldPanel`, `vehicles/workshop/RepairPanel`); ver [vehiculos](../vehiculos/CLAUDE.md).

## HUD de supervivencia (`src/hud/`, `ui/HudWidgets`)
- `HudWidgets`: `Card` (fondo translúcido con 4 esquinas `hud_c_*` y sombra `glow`), `Meter` (icono `ic_*` + barra `bar_bg`/`bar_fill` + valor; por debajo de 25 % se pone roja y respira), `Chip` (icono + número), `Pulse`, `Lerp`.
- `SurvivalHud`: a la derecha bajo `SaveIndicator` (x 1040-1264, y desde 84). Tarjeta 1: salud (rojo a verde), comida, agua y peso (rojo > 90 %). Tarjeta 2: chips comida, agua, medicinas, bidones, valor y moral (el icono pulsa sin existencias y con hambre o sed). Tarjeta 3: compañeros (persona teñida por habilidad, nombre y habilidad; máx. 6). Aviso de alarma sobre las tarjetas. Sin teclas: las muestra la tira de controles.
- `DrivingHud`: tarjeta abajo a la derecha (y 564-672) con velocidad, combustible, carrocería y motor; «MOTOR PARADO/POCA GASOLINA» parpadea.
- Iconos `ic_drop/food/heart/weight/medicine/fuel/shield/coin/engine` (40 px), `hud_c_tl/tr/bl/br`, `bar_bg`, `bar_fill`: `tools/ui.py` (con `UI_SHEET=ruta` guarda una hoja de comprobación).

## Teclas según el dispositivo
`InputGlyphs` da el nombre de cada acción según el último dispositivo usado (`Game.LastInputMethod`): mando (A, B, X, Y, LB, cruceta) o teclado (Intro, Retroceso, Espacio, Tab, Q, E). Lo usan las etiquetas de tecla, el aviso flotante, el pie del HUD, la ayuda y los menús de comercio y creador. Cambia al instante al tocar el otro dispositivo. Los PNG `dpad_*.png` (`assets/ui`) dibujan la cruceta y se tiñen por código (el alfa marca el brazo resaltado).

## Pendiente
- Rehacer con este kit el creador de personaje (aún usa `menu/Panel`).
- Compañeros sin barra de vida (`Member` no guarda salud).
- Verificar en juego posiciones, tamaños y textos.
- Tira de controles (`ui/ControlsStrip.cs`): siempre visible abajo, a la derecha del minimapa, con los controles de a pie o en vehículo del dispositivo en uso (teclado o mando con iconos de cruceta); se oculta con cualquier menú abierto.
- Entrada exclusiva (`ui/UiModal`): desplegable > panel (mochila, botín, cadáver, maletero, menú de pausa, conversación, comercio, contratar, mejoras, creador) > juego. `UiModal.Active` (abierto o cerrado hace 6 fotogramas) bloquea cada fotograma con DISABLE_ALL_CONTROL_ACTIONS, las teclas de `SurvivalScript.OnKeyDown` (solo H cierra el menú e I la mochila si están solos), `WorldPrompt`, `InteractionArbiter`, las luces con mando y la tira de controles. Un panel nuevo se añade a `Survival.OtherPanelOpen`.
