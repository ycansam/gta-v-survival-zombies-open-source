# Persistencia y zonas olvidadas

- Cada partida tiene una semilla (`seed=`): restos, zonas olvidadas y estado de los coches salen igual al cargar.
- Los coches que el jugador usa se guardan con posición, gasolina y vida (`cars=`).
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
