# Interfaz (inventario, registro, equipo)

GTA no ejecuta HTML/CSS: el aspecto se diseña como imágenes PNG (`tools/ui.py`, Pillow → `assets/ui/`) y se dibuja con `CustomSprite` teñido por código, más rectángulos y texto. Los PNG se copian a `scripts/UltimoRefugio/ui/`.

## Piezas (`src/ui/`)
- `UiTheme`: paleta (grafito + acento ámbar, texto claro/atenuado, verde/rojo de estado).
- `UiKit`: panel con cabecera, caja secundaria, casilla redondeada (borde teñido por rareza, resplandor al seleccionar), etiqueta de tecla, barra, texto.
- Recursos: `slot`, `ring`, `glow`, `mannequin`, `si_*` (iconos de hueco). Los iconos de objeto siguen en `assets/icons/` (`tools/icons.py`).

- `WorldPrompt.Show(texto, punto, progreso?)`: con progreso es un aviso de mantener («Mantener [tecla] …») con barra. `SaveIndicator`: «Guardando…/Guardado» en la esquina superior derecha, se apaga en 2 s.
- Menú de partida (`src/menu/`: `GameMenu` lógica, `GameMenuView` dibujo, `MenuRows` filas con icono `mi_*`/`save`, `HoldConfirm`, `ControlsHelp`). Cargar y Nueva partida piden mantener Aceptar con barra.

Pantallas, rejillas y paneles: [pantallas](pantallas/CLAUDE.md). Estados, avisos, barra de tareas y escalas: [estados](estados/CLAUDE.md).

## HUD de supervivencia (`src/hud/`, `ui/HudWidgets`)
- `HudWidgets`: `Card` (fondo translúcido con 4 esquinas `hud_c_*` y sombra `glow`), `Meter` (icono `ic_*` + barra `bar_bg`/`bar_fill` + valor; por debajo de 25 % se pone roja y respira), `Chip` (icono + número), `Pulse`, `Lerp`.
- `SurvivalHud`: a la derecha bajo `SaveIndicator` (x 1040-1264, y desde 84). Tarjeta 1: salud (rojo a verde), comida, agua y peso (rojo > 90 %). Tarjeta 2: chips comida, agua, medicinas, bidones, valor y moral (el icono pulsa sin existencias y con hambre o sed). Tarjeta 3: compañeros (persona teñida por habilidad, nombre y habilidad; máx. 6). Aviso de alarma sobre las tarjetas. Sin teclas: las muestra la tira de controles.
- `DrivingHud`: tarjeta abajo a la derecha (y 564-672) con velocidad, combustible, carrocería y motor; «MOTOR PARADO/POCA GASOLINA» parpadea.
- Iconos `ic_drop/food/heart/weight/medicine/fuel/shield/coin/engine` (40 px), `hud_c_tl/tr/bl/br`, `bar_bg`, `bar_fill`: `tools/ui.py` (con `UI_SHEET=ruta` guarda una hoja de comprobación).

## Teclas según el dispositivo
`InputGlyphs` da el nombre de cada acción según el último dispositivo usado (`Game.LastInputMethod`): mando (A, B, X, Y, LB, cruceta) o teclado (Intro, Retroceso, Espacio, Tab, Q, E). Lo usan las etiquetas de tecla, el aviso flotante, el pie del HUD, la ayuda y los menús de comercio y creador. Cambia al instante al tocar el otro dispositivo. Los PNG `dpad_*.png` (`assets/ui`) dibujan la cruceta y se tiñen por código (el alfa marca el brazo resaltado).

## Pendiente
- Compañeros sin barra de vida (`Member` no guarda salud).
- Verificar en juego posiciones, tamaños y textos.
- Tira de controles (`ui/ControlsStrip.cs`): siempre visible abajo, a la derecha del minimapa, con los controles de a pie o en vehículo del dispositivo en uso (teclado o mando con iconos de cruceta); se oculta con cualquier menú abierto.
