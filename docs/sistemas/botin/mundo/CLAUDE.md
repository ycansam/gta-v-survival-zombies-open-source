# Mundo exterior y objetos especiales

## Zonas y reposición (`src/items/zones/`, `AreaLoot.cs`)
- Zonas: residencial, comercial, industrial, militar, médica (cerca de un hospital), lujo, carretera, rural. Con 8 o más infectados alrededor sube la calidad.
- Celdas de 50 m: se reponen a los 45 min (`cells=clave:segundos:ciclo`), solo si no queda nada de antes.
- Topes: 3 épicos o mejores por distrito y hora (`raros=`), 1 por mueble, 2 por interior.

## Cadáveres (`items/corpses/`, `DeathDrops.cs`)
- `CorpseRole`: según el modelo (policía, sanitario, obrero, granjero, oficinista, vagabundo, turista, civil). Los soldados, como antes. No cambia cómo actúan los infectados.

## Sucesos (`events/supply/`)
- Cada 20 min, en una carretera a 150-320 m: accidente, convoy, helicóptero, ambulancia, cargamento, campamento, caja de emergencia o refugio. Caja que caduca a los 15 min y atrae infectados.
- `suceso=` guarda lo que falta para el siguiente; el activo no se guarda.

## Objetos especiales (`src/stories/`)
- Joyas, reloj y figura (se truecan); foto, maletín y notas (se leen desde la mochila).
- `car_key`: arranca el coche más cercano. `map_stash`: marca un escondite. `key_site`: la carga guarda qué edificio; allí abre una taquilla, lejos lo señala.
- Tres piezas únicas, solo de sucesos y una vez por partida (`StoryLedger`, `unicos=`).
