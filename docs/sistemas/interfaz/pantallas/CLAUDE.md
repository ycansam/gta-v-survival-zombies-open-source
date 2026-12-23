# Pantallas (`src/bag/`, `vehicles/storage/`)

Casilla común de objeto: `ui/ItemCell` (108×94: icono, nombre en dos líneas, cantidad, rareza y estado escritos además de coloreados).

- Mochila (`BagMenu`): equipo con maniquí a la izquierda, rejilla de 4 columnas (4 filas a la vista) y peso en el centro, ficha (categoría, estado, detalle) a la derecha. Cruceta izquierda desde la rejilla pasa al equipo.
- Filtro y orden (`bag/BagList`, puro): Todo, Armas, Consumibles, Equipo, Materiales, Especiales; Huecos, Nombre, Peso, Categoría. Solo cambian la vista; mover huecos solo en «Todo» + «Huecos». Sin búsqueda por texto (detendría el script).
- Desplegable (`ui/DropdownMenu`): Aceptar sobre un objeto abre la lista junto a la casilla. Aceptar ejecuta, Atrás cierra solo el desplegable. Opciones no válidas, atenuadas con el motivo (`bag/ItemOptions`); las acciones, `ItemActions`, `Unequip` y `BagMenu`. Atajos X tirar, Y dividir, LB mover.
- Equipo (`EquipmentReader`, `EquipmentPanel`, `EquipSlot`): ropa puesta, mochila y fila de armas.
- Registro (`LootMenu`): Aceptar coge, Y coge todo, Atrás cierra. Lo no cogido queda en el suelo.
- Cadáver (`CorpseMenu`): 4 columnas, dos filas por página. Lo no cogido se queda en el cuerpo.
- Maletero e interior (`vehicles/storage/StorageMenu`): coche y mochila, 4×3 casillas cada uno. Panel del motor en el mundo (`ui/WorldPanel`, `vehicles/workshop/RepairPanel`); ver [vehiculos](../../vehiculos/CLAUDE.md).
- Comercio, diálogo y creador: `menu/Panel`, con el mismo estilo de `UiKit`.
- Iconos: `tools/icons.py` → `assets/icons/`; la elección, `bag/ItemIcons`.
- Comercio y encargos son todo o nada (`items/Exchange`).
