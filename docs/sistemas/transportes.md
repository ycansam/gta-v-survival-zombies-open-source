# Transportes

Camiones con remolque que recorren carreteras con escolta militar (`src/convoys/`).

- 4 a la vez, cada uno con ruta y carga al azar: refugiados, armas, comida, mercancías, combustible o madera (`src/config/ConvoySettings.cs`).
- Lejos son un punto que avanza despacio por su ruta; a menos de 260 m toman cuerpo y conducen; a más de 300 m vuelven a ser un punto.
- Escolta: `insurgent` con ametralladora que sigue al camión y dispara a infectados a menos de 70 m (no con el jugador dentro de un refugio). Es un vehículo de Online: el juego puede borrarlo si el jugador intenta subirse (sin probar).
- Si cae el camión o su conductor, a los 5 min sale otro. Nunca salta de sitio.
- GPS propio (`src/convoys/routing/`): red de 65 416 nodos de carretera (`data/carreteras.txt`, de DurtyFree/gta-v-data-dumps, generada con `tools/carreteras.py`; se copia a la carpeta del mod) y A* en un hilo aparte. El camión virtual avanza por carretera, no en línea recta.
- `partida\cortes.json`: todo lo que corta carreteras (sitios fijos, decorado.json y lo que los camiones aprenden); cerrado cuesta ×50 y con carril libre ×3, así que se rodea si hay alternativa.
- Cortes y colas dejan un carril de 8 m (`src/outbreak/Corridor.cs`), recortando también lo ya apuntado; ahí el camión va guiado a 6 m/s (`Passage.cs`).
- Conducción cada 100 ms (`Traffic.Drive`): vista en abanico de ~270° con casas y muros (`sensing/Fan.cs`, `Probe.cs`); mira de 40 a 100 m según la velocidad y frena a tiempo (`driving/Governor.cs`).
- Obstáculos sueltos: rodeo sin salir de la calzada (`Pilot.cs`); parado, marcha atrás recta; sin paso, se cierra el tramo y busca otra ruta.
- Remolque suelto: se vuelve a enganchar (`Hitch.cs`).

Su icono en el mapa se ve siempre.

## Depuración (tecla U, de serie apagada)
`src/diagnostics/DebugMap.cs`: distancia y estado de cada camión, infectados con cuerpo (rojo), sin cuerpo por zona (morado con número, hasta 600 m), gente del mod (azul) y resumen en pantalla.
- Rodeo planificado (`planning/`, `driving/Detour.cs`): con algo quieto en su carril a menos de 95 m, rejilla de 1,5 m (±112 m) (`Occupancy`: lo que ven los rayos y las piezas del decorado) y A* local; `TrailerModel` comprueba que el remolque lo hace (articulación ≤45°, curva ≥8 m). Si no hay camino viable manda `Pilot`, el buscador de huecos de siempre. En depuración, línea verde = rodeo y `[motivo]` en el estado.
- Movible o fijo (`sensing/Mobility.cs`): mapa, objetos congelados o de misión, props grandes (>2,6 m de alto o >4,5 de lado) y vehículos pesados son fijos; coches parados y props pequeños, empujables; lo que rueda a más de 2 m/s, móvil. Lo empujable no cuenta como obstáculo: `driving/Pusher.cs` lo embiste recto a 4 m/s y, si no cede en 3 s, lo da por fijo 40 s. `sensing/Depth.cs` mira por encima del obstáculo: con más de 10 m de fondo y sin rodeo se avisa del corte al instante. No arrastra: solo embiste.
- Paradas y comercio: al llegar a un extremo de su ruta el camión se detiene 40 s «descargando» (la carga visible desaparece) y 40 s «cargando» (carga nueva y existencias de 6). Con él parado y a menos de 9 m, E abre el comercio (`Convoy.Stock`; reutiliza `TradeMenu`: armas, comida, trueque, chatarra); comprar gasta existencias, vender es libre. Los refugiados no venden. Fases en `Convoy.cs`, freno en `ConvoyBody.Hold`.
- Antelación de 100 m: el abanico mira siempre a 100 m (20 rayos lejanos, 360°, y 5 bajos a la altura del parachoques que llegan a 60 m); lo lejano fuera de la carretera (laderas en curva) no cuenta como corte. Choque (`driving/Bump.cs`): sin avance con vía libre => marcha atrás 2,5 s, punto ocupado y rodeo forzado. Sin rodeo posible y con fondo >10 m delante, se avisa del corte al GPS sin esperar a llegar.
