# Vehículos: reparar, maleteros y coche personal

Todo a pie junto a un vehículo sin conductor (el más cercano, a menos de 6 m). Código en `src/vehicles/` (`CarWork.cs` es la fachada).

## Zonas (`workshop/VehicleZones.cs`)
- Se miden con las dimensiones del modelo y los huesos `engine`, `boot`, `door_dside_f`, `door_pside_f`, `door_dside_r`, `door_pside_r` (leídos una vez por vehículo, en coordenadas locales).
- Motor: el extremo del hueso `engine` (a 1,8 m del punto delante del capó; motos a 1,5 m). Maletero: el extremo contrario (en motos, alforjas). Puerta delantera del conductor: asientos; la del acompañante: guantera; puertas traseras: asientos de atrás. Cada puerta vale en todo su largo, desde la bisagra hacia atrás y hasta 1,5 m del costado (`workshop/DoorReach.cs`). Si motor y maletero coinciden, manda el motor si está por debajo de 900.
- Avisos con `WorldPrompt` sobre `boot` y la puerta; en la zona del motor lo da el panel.

## Reparar el motor (`workshop/`)
- `RepairNeeds` (lógica pura): Leve 650–899 (6 s), Media 300–649 (10 s), Grave <300 o sin arranque (15 s). Solo piezas genéricas: caja de herramientas (no se gasta) siempre; Leve chatarra x2; Media chatarra x3 + piezas de coche x1; Grave chatarra x4 + piezas de coche x2 + pieza de motor x1. Aceite, filtros, bujías, correa, batería y neumáticos ya no son requisito (siguen en el botín como hallazgos). Motos 0,5 de piezas y 0,7 de tiempo; furgonetas, SUV y todoterrenos 1,25; carga y militares 1,5; se redondea hacia arriba.
- Hueco para extras futuros (puertas, ruedas): se añadirán como piezas opcionales en `RepairNeeds`, nunca como requisito básico.
- Botín: `tools`, `scrap` y `car_parts` son comunes y `engine_part` poco común, para que investigar coches dé material.
- `EngineRepair`: abre el capó, anima `mini@repair` y, al terminar, gasta las piezas, deja el motor al 100 %, arregla las ruedas y anota el coche. Se cancela (sin gastar) con Atrás o actuar, daño, caída, subirse, mover el coche o alejarse.
- `RepairPanel`: panel compacto (190 px, filas de 22 px, «tienes/necesitas») sobre el motor; si no se proyecta usa el centro del coche + 1 m, y si tampoco un lado de la pantalla. Siempre acotado a la pantalla con 12 px de margen. `ui/WorldPanel.cs`: desvanece de 2,5 a 7 m, escala mínima 0,85.
- No se usa `Vehicle.Repair()`: la carrocería no se arregla.

## Maleteros e interiores (`storage/`)
- Huecos y kilos por clase en `VehicleClassSpace` (asientos 4/10 kg, guantera 3/3 kg, motor 3/25 kg; motos solo alforjas).
- Combustible: el surtidor reposta mientras no esté lleno y, con el coche lleno o sin coche, llena un bidón (`vehicles/RefuelChoice.cs`); el bidón solo se ofrece por debajo del 10 % (`NeedsSettings.CanBelow`), y el maletero y las puertas mandan sobre él.
- `VehicleLoot`: 30 % vacío, 25 % rebuscado. Piezas del motor: coche averiado ajeno, con caja de herramientas y sin piezas para repararlo.
- `StashBook` (sin motor de juego) lleva los contenedores; un coche que se mueve conserva su contenido.
- Contenido determinista: semilla de la partida + clave del coche (`StorageKey`: id de `ParkedCars`, o `m{modelo}_{x}_{y}`). Solo se guardan los contenedores cambiados (tope 300; el del coche personal nunca se descarta).
- `StorageMenu`: coche a la izquierda y mochila a la derecha; Aceptar pasa el montón, X una unidad, Y todo, LB ordena, B cierra.

## Coche personal (`personal/PersonalCar.cs`)
- Una fila del menú de ayuda («Hacer mío este vehículo») lo asigna estando subido; solo uno. Icono azul fijo en el mapa; el coche vuelve a aparecer a menos de 260 m (`ParkedCars`).

## Guardado
- `stash:{coche}:{T|C|G|R|M}={huecos};{kg};{montones}` por contenedor cambiado y `mycar={id}`. Las partidas antiguas no los tienen y cargan igual; cambiar de mundo los borra.

## Coches de escenario (`outbreak/ScenicCars.cs`)
- Sustituyen a las carcasas estáticas (`prop_rub_carwreck_*`, `buswreck`, `trukwreck`), que salían negras. Son coches reales: sin conductor, motor apagado, sucios y rotos (`Wreck.Break`), pintura apagada, dinámicos y lootables como cualquiera.
- Los sistemas solo apuntan sitios: colas de autopista (`Jams`), ruinas, filas del decorado, barricadas y murallas (`Spawn.Prop`, `WallBuilder`), piezas de ciudad, piezas antiguas de `decorado.json` y mapas externos.
- Se crean a menos de 110 m, se descargan a más de 150 m; tope de 40 vivos y 700 sitios apuntados. Sin hueco en `Pools.VehicleRoom` no se crea nada; `ParkedCars` los descarta antes que cualquier coche de plaza o movido.
- Modelos: turismos y furgonetas comunes, `Bus` y camiones (`mule`, `benson`, `pounder`). No se crean con rayo contra el mapa en su huella ni a menos de 8 m del jugador.
- Si el jugador los empuja o conduce, `MovedThings` los recuerda y dejan de ser de escenario; el sitio de un grupo guardado se olvida.

## Piezas sueltas dinámicas
- Los objetos del suelo (`items/WorldItems.cs`: chatarra, piezas de coche y de motor, etc.) nacen congelados solo hasta cargar el suelo; luego `SET_ENTITY_DYNAMIC`, colisión y física activas: se empujan, caen o los golpea un coche. El dato (`Position`) sigue al objeto; se borran a más de 85 m y se recrean donde quedaron.
