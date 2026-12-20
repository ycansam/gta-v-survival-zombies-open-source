# Transportes

Camiones con remolque que recorren carreteras con escolta militar (`src/convoys/`).

- 4 a la vez, cada uno con ruta y carga al azar: refugiados, armas, comida, mercancías, combustible o madera (`src/config/ConvoySettings.cs`).
- Lejos es un punto que avanza a la misma velocidad (15 m/s) por su ruta; a menos de 260 m toman cuerpo y conducen; a más de 300 m vuelven a ser un punto.
- Escolta (`Escort.cs`): `insurgent` con torreta, conductor, artillero y 3 pasajeros (`s_m_y_swat_01`, 600 de vida, ×0,4 de daño), munición infinita. Parado, bajan (`GuardDuty`): cada uno con rol (centinela, flanqueador, explorador) y ritmo propios; línea limpia, se cubren heridos.
- Si cae el camión o su conductor, a los 5 min sale otro. Nunca salta de sitio.
- GPS propio (`src/convoys/routing/`): red de 65 416 nodos de carretera (`data/carreteras.txt`, de DurtyFree/gta-v-data-dumps, generada con `tools/carreteras.py`; se copia a la carpeta del mod) y A* en un hilo aparte. El camión virtual avanza por carretera, no en línea recta.
- Peso de los tramos (`Blockades.cs`): cada coche de `coches.json` y cada pieza de `decorado.json` a menos de 7 m de un tramo lo encarece (+2,5 por unidad); la autopista ya no tiene descuento (×1,3).
- Ruinas: `Ruins.cs` pone colas de 4–7 coches cada 45 m de autopista. La ruta de cada transporte es carril libre (`outbreak/RouteLanes.cs`, `Layout.CarveAll`; copia `decorado.json.antes-ruinas`): se quitan las ruinas encima y no se generan más; las que quedan suman 300 m de rodeo en el GPS.
- Aparición: `RoadSense.Free` rechaza sitios con decorado, vehículos (6 m), coches de `coches.json` (10 m) o props en su carril; nada aparece a <28 m de un camión con cuerpo (`Layout.Avoid`, `ParkedCars.Avoid`).
- Carril: el rodeo se planifica sobre el carril que lleva el camión (o el derecho si va por el eje), no sobre el eje de la carretera.
- `partida\cortes.json`: todo lo que corta carreteras (sitios fijos, decorado.json y lo que los camiones aprenden); cerrado cuesta ×50 y con carril libre ×3, así que se rodea si hay alternativa.
- Cortes y colas dejan un carril de 8 m (`src/outbreak/Corridor.cs`), recortando también lo ya apuntado; ahí el camión va guiado (`Passage.cs`, 8 m/s).
- Remolque suelto: se vuelve a enganchar (`Hitch.cs`).
- Paradas y comercio: en cada extremo de su ruta 40 s «descargando» (desaparece la carga) y 40 s «cargando» (existencias de 6). A <9 m, E abre el comercio (`Convoy.Stock`, `TradeMenu`); los refugiados no venden.

## Conducción (`driving/`, `sensing/`, `planning/`)
Cada 100 ms el árbitro (`Arbiter.cs`) elige UN modo: recuperar > pasillo > bloqueado > rodeo > crucero. Solo `Orders.cs` da órdenes al juego: reemite la tarea si cambia el modo o el destino se mueve (60 m crucero, 8 m camino) y cambia la velocidad sin reiniciarla.
- Crucero: IA nativa (esquiva coches y objetos) hacia el punto del GPS 120 m delante, hasta 16 m/s; `Governor.cs` baja la velocidad por curvas (v=√(6R)), cierre total, algo que se mueve delante y remolque cruzado. Sin velocidad mínima. `SideClear.cs`: rayos laterales; sin 2,4 m libres, corre el destino.
- Vista (`PathSweep.cs`): barre el pasillo de la propia carretera hasta 100 m, 3 rayos bajos (0,3 m) y 1 alto por tramo de 10 m. `Fan.cs`: 360° a 100 m y costados del remolque, solo para el mapa de ocupación (`Occupancy.cs`).
- Rodeo (`Detour.cs`): con algo fijo a menos de 80 m planifica en rejilla de 1,5 m (±82 m, `LocalPlanner.cs`), comprueba el remolque (`TrailerModel.cs`) y sigue el camino a 7–10 m/s. Sin camino dos veces: bloqueado.
- Bloqueado: parado, avisa del corte al GPS una vez y espera otra ruta; si nadie lo ve, desaparece.
- Recuperar (`Recover.cs`): pedía avanzar y no avanza 1,5 s (o frenazo en seco con vía libre): mira detrás (la escolta cuenta), retrocede ~8 m en recto, apunta lo tocado y rodea. 3 intentos en 60 s: bloqueado.
- Paradas: contador sobre el camión a <70 m (`StopCounter.cs`). En el último tramo el plan acaba antes de un refugio o campamento (`SafeZones`, margen 25 m): descarga en la puerta (`Convoy.BeforeRefuge`). Refugios, bases, campamentos y murallas cuestan ×400 (`Blockades`) y no aparece a <40 m.
- Solo carga en muelles (sin muelle, `Convoy.Dockless`, pasa de largo). Sin medias vueltas: `Planner` rodea manzanas (×1000 atrás en 160 m).
- Entrega sin teleport ni maniobras: con muelle (`../muelles/CLAUDE.md`) entra recto, frena (`ApproachCap`) y para en su punto (`Traffic.Park`) y sale recto (`Onward`). Blindado por código mientras vive su conductor.
- Media vuelta y desatasco (`Turnaround`, `TurnPlanner`, `TurnGrid`, `Wheel`): casi parado con la ruta y el destino atrás >3 s, o tras un golpe, planea sobre suelo llano (64×64 m) avances y marchas atrás con remolque (~20 m libres) y conduce a mano; 15 s sin repetir. Sin espacio, sigue de frente.
- Aparece sobre su propia ruta (`Traffic.Place`, `RoadSense.OnPlan`): punto del plan, carril derecho, rumbo de la tangente; nunca otra carretera. Log `atascos.txt`.
- Sin nada delante a >25 m, a los 1,5 s parado se repite la orden y la escalera corre más rápido; `Orders` quita el freno de parada (el freno de parada) antes de cualquier orden nueva. Crucero: `RouteFollower`, puntos a 14–30 m de nuestra ruta.
- Por si acaso (`Unjam.cs`, `Ghost.cs`): parado sin motivo: 4 s potencia ×1,6 y empujones; nivel 2 (7 s) atraviesa lo que estorba sin colisiones: solo el camión va a mano por fotograma (`Traffic.Frame`) y el remolque lo sigue por su enganche, hasta quedar en suelo libre; nivel 3 nunca borra nada: el convoy se retira.
- Movible o fijo (`Mobility.cs`): mapa, anclados, props grandes y vehículos pesados son fijos; coches parados, fijos a rodear; props pequeños, se atropellan; lo que rueda, móvil.

Su icono en el mapa se ve siempre.

## Depuración (tecla U, de serie apagada)
`src/diagnostics/DebugMap.cs`: distancia y estado de cada camión (modo, v real/pedida, fijo parcial o total, curva, articulación, intentos), infectados con cuerpo (rojo), sin cuerpo por zona (morado con número, hasta 600 m), gente del mod (azul) y resumen en pantalla.
Iconos en tiempo real; zonas de colores solo en el mapa grande.
Rayos del barrido: verde libre, rojo fijo, amarillo móvil, naranja empujable; línea verde = rodeo.
