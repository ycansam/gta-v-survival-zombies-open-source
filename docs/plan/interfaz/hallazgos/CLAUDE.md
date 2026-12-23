# Hallazgos

Rutas relativas a `src/`. Columnas «Hallazgo» y «Dónde»: antes de los cambios. Estado: corregido o descartado (motivo); nada probado en juego.

| # | Grav. | Hallazgo | Dónde | Estado |
|---|---|---|---|---|
| H1 | alta | Tecla mantenida repite la acción (actuar, mochila, menú, guardar) por la autorrepetición de Windows | `SurvivalScript.cs:236` | corregido: `actions/KeyGate`; solo tiendas repite |
| H2 | alta | Desplegable abierto al recargar partida o F10: el foco estático no se libera y la entrada queda muerta | `ui/InputFocus.cs:15`, `ui/UiKit.cs:31`, `Survival.cs:1181` | corregido: `InputFocus.Reset` dentro de `CloseUi` |
| H3 | alta | Reparar motor con un panel abierto se congela pero el reloj sigue: al cerrar termina al instante | `Survival.cs:582`, `EngineRepair.cs:62` | corregido: abrir un panel cancela la tarea (`StateTable.CancelsWork`) |
| H4 | alta | Blindar sigue con la mochila u otro panel abierto | `Survival.cs:580`, `ArmorWork.cs:40` | corregido: igual que H3 |
| H5 | alta | Al parar o recargar no se cancelan reparar, blindar, dormir (queda en negro), comercio, contratar, mejoras ni taller | `Survival.cs:476`, `Survival.cs:1181` | corregido: `Stop`/`Discard` llaman a `CloseUi`; `Rest.Abort` devuelve el pago |
| H6 | media | Con una reparación o blindaje en curso se puede empezar otra acción (hablar, comerciar, registrar) | `Survival.cs:809` | corregido: con tarea en marcha, actuar la cancela |
| H7 | media | Escena de campaña no cierra comercio, diálogo, contratar, mejoras ni taller | `Survival.cs:476` | corregido: `CloseUi` cierra todos los paneles |
| H8 | media | Quemar nido y campaña leen `Control.Context` directo, sin mirar si hay panel | `events/Nest.cs:163`, `GtaStage.cs:95` | corregido: usan `ui/InteractInput` (tecla reasignable); el panel ya lo miraba el árbitro |
| H9 | media | Teclas no reasignables y rótulos fijos | `config/Controls.cs`, `ui/InputGlyphs.cs` | corregido: `teclas.ini` y rótulos según la tecla |
| H10 | media | Avisos sin tipo y repetidos al pulsar varias veces | 40 ficheros | corregido: `ui/Notices` (tipo y sin repetidos en 4 s) |
| H11 | media | Paneles casi negros, secundario gris poco legible | `ui/UiTheme.cs:9` | corregido: paleta grafito |
| H12 | media | Mochila: el nombre solo se ve del objeto elegido; sin categoría, estado, filtro ni orden | `bag/BagMenu.cs:265` | corregido: nombre en cada casilla, categoría, estado, filtro y orden. Búsqueda **descartada**: pedir texto en GTA detiene el script |
| H13 | media | Comercio, diálogo y creador con estilo distinto (rojo sobre negro) | `menu/Panel.cs:61` | corregido: `menu/Panel` usa `UiKit` |
| H14 | baja | Muchos objetos comparten el icono de su categoría | `bag/ItemIcons.cs` | corregido: 19 iconos propios (las notas comparten uno) |
| H15 | baja | Un sprite nuevo por icono y fotograma | `bag/ItemGlyphs.cs:26` | corregido: un sprite por imagen (`UiKit.Image`) |
| H16 | baja | En ultrapanorámico la interfaz se estira; no hay escala de texto ni de interfaz | `ui/UiKit.cs` | corregido: `interfaz.ini` y compresión en ultrapanorámico (`ui/Canvas`) |
| H17 | alta | Comprar entrega y luego cobra con lo más barato (puede llevarse lo comprado); lo que no cabe se pierde y se cobra | `camps/TradeMenu.cs`, `resources/Inventory.cs` | corregido: `items/Exchange`: se paga, se entrega y si algo falla se deshace |
| H18 | alta | Vender o cumplir un encargo sin sitio para lo que se recibe pierde el valor | `camps/TradeMenu.cs`, `people/Conversation.cs` | corregido: igual que H17 |
| H19 | baja | Dormir y despejar un encasquillado no usan la barra común ni se cancelan | `camps/Rest.cs`, `weapons/wear/JamControl.cs` | corregido: barra común; acostarse (3 s) y despejar se cancelan |
