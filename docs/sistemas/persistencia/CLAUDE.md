# Persistencia y zonas olvidadas

- Cada partida tiene una semilla (`seed=`): restos, zonas olvidadas y estado de los coches salen igual al cargar.
- Los coches que el jugador usa se guardan con posición, gasolina y vida (`cars=`).
- Lo que el jugador mueve se queda donde lo deja (`src/memory/MovedThings.cs`):
  - Vehículos de cualquier origen, conducidos o empujados >1,5 m, entran en `cars=` con id `m<t>-<n>` (`ParkedCars.Adopt`); persistentes, nunca expulsados por `Evict` ni borrados por barridos (`MovedThings.Is`); si no hay hueco en la reserva se reintenta cada pasada. Tope 400 registros: se olvida el más antiguo (ni el personal ni el que se conduce) y queda en `traza.txt`.
  - Objetos colocados por el mod (`Layout`) que alguien mueva, a `props=` (`MovedProps`, tope 800, `PropBudget`). No se recuerdan los de `DecorStreamer`, `MobileProps` ni mapas externos: se regeneran en su sitio.
  - «Nueva partida» borra `cars=` y `props=`.
- Botín: `cont:`, `cells=`, `raros=`, `unicos=`, `suceso=`, `ropa_estado=`, `ropa_sangre=`, `linterna=`; ver [botin](../botin/CLAUDE.md).
- Maleteros e interiores cambiados (`stash:`) y el coche personal (`mycar=`): [vehiculos](../vehiculos/CLAUDE.md).
- Zonas olvidadas (~18 % del mapa): sin restos, coches enteros con gasolina y cajas sin marcar en el mapa (`src/memory/ForgottenZones.cs`).
- También se guardan: personajes con nombre (sitio, salud, muerte), bajas de cada puesto, gasolineras y servicios en espera.
- Los eventos (convoyes, emboscadas, llamadas) no se guardan: son dinámicos.
- Al ir deprisa en coche, restos, coches e infectados se preparan por delante (`src/memory/Outlook.cs`).
- Mundo de la partida en `scripts/UltimoRefugio/partida/`, borrado y rehecho con «Nueva partida»:
  - `coches.json`: todos los coches del mapa (posición, modelo, estado, gasolina), generado al empezar desde `data/plazas.txt` (root-cause/v-cargens, `tools/plazas.py`).
  - `decorado.json`: restos, colas, barricadas y muros; se escribe al pasar a menos de 100 m (objetos visibles a 600 m, vehículos a 300).
  - `poblacion.txt`: censo de infectados de las zonas visitadas ([poblacion](../poblacion/CLAUDE.md)).
  - `ciudades.txt`: sitio de cada edificio de las fortalezas.
  - `suelo.txt`: postura de los coches ya apoyados; hasta entonces no se ven.
- Lo que haces (coches usados o movidos, bajas, encargos) va en `UltimoRefugio.save`.
- `partida/objetos.json` (`ObjectCatalog.cs`): por modelo del decorado, medidas (`largo`, `ancho`, `alto`) y `movil` (`si`/`no`/`?`), medidos al verlos. `empujes` (algo lo movió) y `golpes` (un camión se atascó contra él) corrigen `movil`. Lo usan los sensores del camión (`Classifier`) y el coste de las rutas (`Blockades`): fijo = más rodeo y más alcance; empujable = casi nada.

## Partidas guardadas y muerte
- Guardar desde el menú, con la tecla o al dormir escribe la partida en curso y deja además una copia fija (`slotN.fija`, «Guardado N») con su mundo. El autoguardado solo escribe la partida en curso.
- Cargar un «Guardado N» sigue jugando en una copia: el fijo no se vuelve a escribir. Se borran a mano desde el menú (`src/save/SaveSlots.cs`).
- «Cargar partida» del menú de juego abre el menú principal; la tecla de cargar recarga la partida en curso.
- Muerte por hambre o sed: vuelve con las barras guardadas hasta 3 veces en 30 min reales; la siguiente las llena. Cuenta en `muertes_hambre.txt` (`src/resources/starvation/`, ajustes en `NeedsSettings`). Otras muertes: mínimo 60.
- El coche personal conserva su desgaste aunque sea de la campaña: esta no lo cura, y antes de un viaje solo le asegura motor y gasolina mínimos.
