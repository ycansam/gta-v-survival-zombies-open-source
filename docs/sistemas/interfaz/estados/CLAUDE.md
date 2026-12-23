# Estados, acciones, avisos y escalas

## Gestor único (`src/actions/`, puro)
- `StateFlags` → `StateResolver` → `GameState` (el de mayor prioridad); `StateTable` dice qué se permite y qué cancela. `Survival.Flags()` rellena las marcas y `ui/UiModal` publica el estado.
- Libre: todo. Panel, desplegable, cinemática, carga, creador o muerto: solo apagar el mod y su propia tecla de cierre (H, I, M).
- Tareas (registrar, reparar, blindar, acostarse, despejar el arma): actuar cancela; abrir un panel las cancela (`LongActions.AbortAll`, una sola vez).
- Dormir: 3 s acostándose (cancelable, sin cobrar) y después el fundido, ya no cancelable.
- `Survival.CloseUi` cierra todos los paneles y tareas; la llaman parar, recargar, descartar, morir y las escenas.
- Un panel nuevo se añade a `Survival.Flags()` y a `CloseUi`; una tarea nueva implementa `ILongAction`.
- `ui/UiModal.Active` (abierto o cerrado hace 6 fotogramas) bloquea los controles de GTA, `WorldPrompt`, `InteractionArbiter`, las luces con mando y la tira de controles.

## Barra y avisos
- `ui/ActionBar`: título, segundos que quedan, progreso y cómo cancelar.
- `ui/Notices`: `Info`, `Good` [OK], `Warn` [!], `Fail` [X] (no se repiten en 4 s), `Status` (línea que sustituye a la anterior) y `Hint`. No llamar a `Notification`/`ShowSubtitle` directamente, salvo diálogo hablado.

## Rendimiento
- La mochila relee el personaje al abrir, tras una acción o cada 250 ms (`bag/BagContents`).
- Sprites, nombres partidos y anchos de texto se guardan; el aspecto de pantalla se lee una vez por segundo.

## Escalas (`ui/Canvas`)
- `scripts/UltimoRefugio/interfaz.ini`: `escala_interfaz` (0.8 a 1.0) y `escala_texto` (0.85 a 1.2). Insert recarga.
- En más ancho que 16:9 la interfaz se comprime al centro; fondos y barras de cine usan `UiKit.Cover`.
- El dibujo pasa por `UiKit`; las posiciones de mundo, por `UiKit.Project`.

## Comprobación
`dotnet run -c Release --project tools/ActionSim`: tabla de estados, teclas repetidas, cancelaciones, filtro y orden, trueque y lienzo.
