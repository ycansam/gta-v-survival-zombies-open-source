# Mundo

- Sin civiles, dependientes (por modelo), conductores, trenes, policía ni emergencias.
- Música ambiental con silencios entre pistas: ver [musica](../musica/CLAUDE.md).
- Apagón y ambiente sonoro de ciudad silenciado; clima normal y sin filtros de color.
- Barricadas en puntos calientes, accesos y avenidas. Flota militar según la categoría del puesto (control, base, fortaleza, aeródromo): `src/config/FleetSettings.cs`.
- Controles militares en las salidas de la ciudad con barrera que se abre si no te persiguen.
- Atascos en autopistas (nodos marcados como autopista), con algún coche en marcha.
- Ruinas fijas: cada celda del mapa genera siempre los mismos restos; las hordas se juntan junto a ellos.
- Pantalla de carga con la ilustración `assets/imagenes/pantalla-de-carga.png` (se copia a `scripts/UltimoRefugio/`; sin ella, la dibujada) (`src/menu/LoadingScreen.cs`) hasta que el mapa en 500 m, los restos, los vehículos y media horda están listos, con un máximo.
- Vehículos, soldados y objetos nunca se crean encima del jugador, y tras cargar se espera al suelo.
- Carga por niveles de los asentamientos (`SettlementStreamer`): suelo pedido desde 450 m; gente y objetos creados desde 300 m, congelados a >160 m y vivos a <140 m; objetos con LOD a 450 m.
- Nada se crea a la vista: encuentros lejos, y zombis cercanos solo fuera de cámara.
- Encuentros cada poco: supervivientes en coche o acorralados, y bandidos armados a pie o en vehículo (`src/events/Encounters.cs`). Cada bandido lleva su punto rojo propio en el radar (`BanditBlips`).
- Nidos, llamadas de socorro y asaltos al refugio: `src/events/`.
- Durante una misión o si el jugador muere, el mod se retira y restaura el mundo.
- Hipótesis: coordenadas, modelos de objetos, escena de audio y orientación de barricadas.
- Autopistas colapsadas: 12 puntos (`src/config/JamSettings.cs`) con barricada y ~220 m de cola de coches rotos y carcasas (`src/outbreak/Jams.cs`, `RoadPath.cs`).
- Sin topes propios: solo el margen bajo los límites del juego (`src/spawning/Pools.cs`).
- Interiores (`src/interiors/`): aviso para entrar en 10 sitios, puertas cercanas desbloqueadas, a oscuras sin linterna, con infectados quietos y botín.

## Sin apariciones en la cara ni parpadeos
- Restos, decorado, coches aparcados y cajas no se crean a menos de 90 m si se están mirando (`Spawn.InFace`).
- El HUD, avisos, luces y tráfico a cero se aplican desde `menu/FrameOverlay.cs`: cargar modelos detiene el script principal.
- Decorado lejano (`src/decor/`, `DecorSettings.cs`): vegetación por bioma ([vegetacion](../vegetacion/CLAUDE.md)); árboles hasta 800 m (LOD 800), escombros y enredaderas 300 m, arbustos 300, hierba 210 (LOD 130). Los árboles se aclaran con la lejanía (uno de cada n pasada la franja de 250 m, `DecorSource.Thin`). Sin colisión cargada a más de 220 m, el árbol se apoya en el mapa de alturas del juego (`Spawn.FarGround`, mínimo de 5 muestras, hundido 0,5 m) y se corrige al acercarse. Las sombras en cascada se alargan con `ShadowReach`. Topes: decorado 1000 (`MaxProps`), praderas 1250. Tope de objetos del mundo 1900 (`PropBudget`): el juego cae con 2300.
