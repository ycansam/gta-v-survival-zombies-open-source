# Pantallas, avisos y barras

Foto de la auditoría; el estado vigente está en [interfaz](../../../sistemas/interfaz/CLAUDE.md).

Rutas relativas a `src/`. Todo se dibuja sobre un lienzo de 1280×720 (`ui/UiKit`). Entrada de menús: controles `Frontend*` de GTA y ratón (`ui/Pointer`).

| Pantalla | Fichero | Abre | Depende de |
|---|---|---|---|
| Mochila y equipo | `bag/BagMenu` | I, cruceta abajo | `ItemActions`, `ItemOptions`, `Unequip`, `DropdownMenu` |
| Registro (vehículos, cajas) | `bag/LootMenu` | actuar | `WorldItems` |
| Cadáver | `bag/CorpseMenu` | actuar | `resources/Searching` |
| Maletero / interior / mueble | `vehicles/storage/StorageMenu` | actuar | `SlotInventory`, `StackTransfer` |
| Comercio | `camps/TradeMenu` (usa `menu/Panel`) | actuar | `Inventory` |
| Diálogo | `people/Conversation` (usa `menu/Panel`) | actuar | `Community` |
| Contratar / despedir | `survivors/hire/HireDialog` | actuar | `DropdownMenu`, `InputFocus` |
| Mejoras del coche | `vehicles/upgrades/CarModsMenu` | actuar | `DropdownMenu`, `ArmorWork` |
| Taller Mad Max | `vehicles/madmax/MadMaxMenu` | actuar | `MadMaxShop` |
| Menú de partida y ayuda | `menu/GameMenu` | H, cruceta arriba | `HoldConfirm`, `ControlsHelp` |
| Registro de misiones | `journal/JournalPanel` | M, menú | `JournalBuilder` |
| Creador | `character/Creator` (usa `menu/Panel`) | menú, arranque | `Wardrobe` |
| Menú principal y carga | `startup/`, `menu/LoadingScreen` | arranque | `SaveSlots` |

## HUD y ayudas
`hud/SurvivalHud`, `hud/DrivingHud`, `ui/ControlsStrip`, `ui/WorldPrompt`, `ui/WorldPanel` (motor), `events/nest/NestLabel`, `ui/SaveIndicator`.

## Avisos
Unas 145 llamadas directas a `Notification.Show` y `ShowSubtitle` repartidas por 40 ficheros, sin tipo ni control de repetidos. Las que más: `Survival.cs`, `bag/ItemActions.cs`.

## Acciones con duración
| Acción | Fichero | Barra | Cancela |
|---|---|---|---|
| Registrar | `search/SearchSession` | propia, abajo | Atrás, moverse, daño, panel abierto |
| Reparar motor | `vehicles/workshop/EngineRepair` | panel del motor | Atrás, daño, alejarse |
| Blindar | `vehicles/upgrades/ArmorWork` | aviso flotante | Atrás, daño, alejarse |
| Dormir | `camps/Rest` | fundido a negro | no |
| Despejar encasquillado | `weapons/wear/JamControl` | no | no |
| Mantener (refugio, coche, perro, salida, nido) | varios | aviso flotante | soltar |

No hay fabricación, construcción libre ni acciones de administración (solo depuración).

## Rendimiento
`bag/ItemGlyphs.cs:26` crea un `CustomSprite` por icono y fotograma.
