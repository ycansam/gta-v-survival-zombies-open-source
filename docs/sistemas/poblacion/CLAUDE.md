# Población: ciudad viva de infectados

Código: `src/infected/population/`.

- El mapa visitado se divide en zonas de 60 m. Lejos, un infectado es solo un apunte (posición y tipo); toma cuerpo a menos de 220 m, o por delante al conducir (`Population.cs`, `Bodies.cs`).
- Pierde el cuerpo a más de 260 m (o si falta sitio, desde 130 m, tranquilo y sin verse) y queda apuntado donde estaba.
- Zona nueva (hasta 300 m): se puebla según el cupo del sitio (≈ cupo/11 por zona).
- Los muertos no vuelven enseguida: la zona repone uno cada 20 s a partir de 1 min, con el jugador a más de 80 m (`Census.cs`).
- El censo se guarda en `partida\poblacion.txt` (al guardar, al salir y cada 2 min) con la semilla de la partida (`CensusFile.cs`).
- Nadie aparece a la vista a menos de 130 m (más cerca, solo tapado por edificios).
- Refugios en calma (`src/config/SafeZones.cs`): sin infectados dentro (fuera del muro sí los hay); con el jugador dentro no suenan, los defensores no disparan y no hay asaltos; quien se asusta corre hacia dentro.
- Minimapa: los apuntes sin cuerpo se pintan como puntos por coordenada hasta 450 m (`ZombieBlips.cs`, solo lee `Census.Blocks`; máx. 350 puntos en total); ver `docs/sistemas/deteccion/CLAUDE.md`.
- Los peatones del juego se convierten aparte (`HordeSpawner.cs`).
- Tope de cuerpos (`Pools.cs`): total de personajes vivos ≤ 205 (tope duro; `HordeCap` ≈ 128 de día, 90 de noche). Los cierres del juego de 20-dic (volcados con la pila corrupta) ocurrían siempre con 239-256 personajes y nunca se vio más de 256: hay una reserva interna del juego que se llena antes que la que informa `World.PedCapacity`. `ultimo-estado.txt` anota capacidad y pico. Al entrar salen hasta 140 y suben 15/s (`Ramp.cs`); reparto por distancia y por delante (`Rings.cs`) en `gameconfig.xml` (`tools/nightpatch`).

## Densidad por zona

Todos los cupos llevan un +20 % (`DensitySettings.Multiplier`); la tabla es el cupo base.

Según la zona con nombre del juego (`src/config/DensitySettings.cs`; la que no está en la tabla es campo). En campo y montaña mandan las carreteras (`src/outbreak/RoadCover.cs`); la sierra sin caminos conserva pocos infectados sueltos, solo las cumbres de la tabla quedan vacías. De noche, +35 %; en puntos calientes, +40.

| Nivel | Cupo | Color en depuración |
|---|---|---|
| Centro de Los Santos | 160 | rojo |
| Barrios, puerto, aeropuerto | 135 | naranja |
| Pueblos y urbanizaciones | 75 | amarillo |
| Autopista en campo o montaña | 30 | naranja claro |
| Carretera principal en campo o montaña | 22 | amarillo |
| Campo y caminos (tierra o secundarios) | 17 | verde claro |
| Montaña y bosque | 11 | verde oscuro |
| Tres cimas (Chiliad, Gordo, Josiah), círculos de 110-140 m; todo lo demás caminable tiene algo | 0 | azul |

Por debajo de 40 de cupo no todas las zonas de 60 m tienen alguien, y algunas tienen un grupo de 4 a 8 (1 de cada 33 en campo, 40 en montaña, 66 en carretera), a veces en la carretera. El mapa pintado sale con la tecla U (`src/diagnostics/DebugDensity.cs`): rejilla de 100 m calculada poco a poco, suavizada (esquinas redondeadas) y fundida en rectángulos; si hay demasiados iconos baja a 200 m. Los nidos y sucesos no dependen de esto.
