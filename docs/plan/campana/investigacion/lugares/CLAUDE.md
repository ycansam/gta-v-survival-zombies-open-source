# Lugares para la campaña: coordenadas e interiores

Investigación de solo lectura. Coordenadas: `src/...` salvo indicación. [NV] = no verificada (conocimiento general, no está en el proyecto).

## Localizaciones pedidas
- **Casa de Franklin (Strawberry)**: `src/enterables/InteriorCatalog.cs:18` `hist_franklin` (-10, -1437, 31.1), sin IPL, comentario "sin verificar". Puerta: `src/enterables/EnterableTable.cs:50` `casa_franklin1` (-14, -1440, 31.1).
- **Casa aislada / refugio**: no hay casa aislada en el código. Candidatas del proyecto: `EnterableTable.cs:52` casa de Vinewood Hills (7.4, 537.6, 176); `EnterableTable.cs:51` mansión de Rockford Hills (-815, 178.5, 72.2). Afueras: ninguna [NV].
- **Supermercado**: 24/7 Strawberry `EnterableTable.cs:22` (25.7, -1347.3, 29.5), listado en `data/interiores/directos.txt:3` (entra andando, sin teletransporte). Más: Davis (-47.3, -1757.5), Sandy Shores (1961, 3741), Paleto (1729, 6414) en `EnterableTable.cs:23-31`.
- **Edificio con antena de radio**: no existe en el código. [NV] sin verificar. Solo hay hotspot de Vinewood (290, 180, 104) en `src/config/WorldSettings.cs:26`.
- **Hospital**: Pillbox (298.6, -584.5, 43.3) en `EnterableTable.cs:33`; hotspot `WorldSettings.cs:23`. Otros: Central (340, -1396), Mount Zonah (-450, -340), clínicas Sandy (1839, 3673) y Paleto (-247, 6331). Interior propio: `docs/sistemas/hospital/CLAUDE.md` (paquete `phmc`, de terceros, solo uso propio; sin armas dentro).
- **Punto de evacuación / campamento de supervivientes**: `src/config/OutpostSettings.cs:46` Campamento del centro (-75, -820, 36); `:47` Campamento del desierto (1390, 3610, 35). Refugiados de bases militares a +45 X (`CampZones.cs:13-15`). Aeródromo de los Libres (1600, 3215, 41) en `src/config/StrongholdSettings.cs:37`.
- **Carretera para convoy**: `src/config/ConvoySettings.cs:55-65`, 4 rutas (ida y vuelta). Ej.: ciudad a desierto `V(-75,-820,36) → V(1390,3610,35)`. Puertos y carreteras en `data/carreteras.txt`.
- **Laboratorio científico**: en el código solo existe el búnker "de los laboratorios" (3600, 3720, 30, nivel 3) en `src/config/BunkerSites.cs:31`, no un interior. Zona HUMLAB (tipo Town) en `src/config/DensitySettings.cs:98`. Sin IPL ni interior propio. Los 3600/3700/30 de la propuesta coinciden con ese búnker.
- **Aeropuerto LSIA**: `WorldSettings.cs:28` hotspot (-1040, -2740, 14); `src/config/JamSettings.cs:17` salida (-860, -2110, 9); `EnterableTable.cs:57` taller del aeropuerto (-1155, -2006, 13.2). Helipuerto: no existe en el código [NV].

## Cómo se cargan los interiores
- `src/enterables/InteriorCatalog.cs` lee `data/interiores/interiores.csv`. Columnas: `id|nombre|tipo|ipl|entity_sets|puerta x;y;z|interior x;y;z|rumbo|accionable|origen|directo`.
- `EnterableCatalog.cs:23` carga `directos.txt` (entrada sin aviso ni teletransporte).
- `src/enterables/IplLoader.cs`: `REQUEST_IPL` a menos de `EnterableSettings.IplNear` (80 m, `src/config/EnterableSettings.cs:9`) y `REMOVE_IPL` a más de `IplFar` (160 m). Solo uno por llamada.
- `EnterableTransit.cs:89` `Require(def)` pide los IPL al entrar, con pantalla en negro. `EnterableRooms.cs` busca la instancia por ymap.
- `EnterableSystem.cs:100`: la altura de la puerta se mide con `Spawn.Ground`.

## Creación de vehículos y objetos
- `src/spawning/Spawn.cs` NO crea vehículos. Solo utilidades: `Ground` (:51), `FarGround` (:63, mapa de alturas nativo), `Road` (:39, nodo de carretera), `Prop` (:105), `Standing` (:77).
- Vehículos con `World.CreateVehicle`: `src/convoys/Crew.cs:22` (convoy), `src/outbreak/Wrecks.cs:22`, `ScenicCars.cs:277`, `Jams.cs:186`, `MilitaryVehicles.cs:51`, `src/events/bandits/BanditSpawner.cs:150`.

## Zonas sin infectados y seguras
- `src/config/DensitySettings.cs:63-68` (`EmptySpots`, las únicas sin infectados): cima Chiliad (450, 5600, r140), Gordo (2870, 5920, r110), Josiah (-1170, 4430, r120).
- `src/config/SafeZones.cs`: refugio propio (`SurvivalSettings.RefugeRadius`), fortaleza de los Libres (r60 x1.3), bases militares (civil 52 m, aeródromo 65, fortaleza 45, base 35) y zona de refugiados de 42 m a +45 X de cada base.
- `src/config/CampZones.cs`: `Clear` 22 m y `Interior` 17 m; `Homes` = bases y campamentos civiles.
- Fortaleza hostil (la Guardia): candidatos en `StrongholdSettings.cs:20-23`, no es zona segura.

## Pendiente
- Confirmar en juego las coordenadas marcadas "sin verificar" (`InteriorCatalog.cs:15`).
- Decidir sitio de antena, helipuerto y casa aislada (no existen en el código).
