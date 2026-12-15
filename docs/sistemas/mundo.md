# Mundo

- Sin civiles, dependientes (por modelo), conductores, trenes, policía ni emergencias.
- Música ambiental con silencios entre pistas: ver [musica](musica.md).
- Apagón y ambiente sonoro de ciudad silenciado; clima normal y sin filtros de color.
- Barricadas en puntos calientes, accesos y avenidas. Flota militar según la categoría del puesto (control, base, fortaleza, aeródromo): `src/config/FleetSettings.cs`.
- Controles militares en las salidas de la ciudad con barrera que se abre si no te persiguen.
- Atascos en autopistas (nodos marcados como autopista), con algún coche en marcha.
- Ruinas fijas: cada celda del mapa genera siempre los mismos restos; las hordas se juntan junto a ellos.
- Pantalla de carga decorada (`src/menu/LoadingScreen.cs`) hasta que el mapa en 500 m, los restos, los vehículos y media horda están listos, con un máximo.
- Vehículos, soldados y objetos nunca se crean encima del jugador, y tras cargar se espera al suelo.
- Nada se crea a la vista: encuentros lejos, y zombis cercanos solo fuera de cámara.
- Encuentros cada poco: supervivientes en coche o acorralados, y bandidos armados a pie o en vehículo (`src/events/Encounters.cs`).
- Nidos, llamadas de socorro y asaltos al refugio: `src/events/`.
- Durante una misión o si el jugador muere, el mod se retira y restaura el mundo.
- Hipótesis: coordenadas, modelos de objetos, escena de audio y orientación de barricadas.
- Autopistas colapsadas: 12 puntos (`src/config/JamSettings.cs`) con barricada y ~220 m de cola de coches rotos y carcasas (`src/outbreak/Jams.cs`, `RoadPath.cs`).
- Sin topes propios: solo el margen bajo los límites del juego (`src/spawning/Pools.cs`).
- Interiores (`src/interiors/`): aviso para entrar en 10 sitios, puertas cercanas desbloqueadas, a oscuras sin linterna, con infectados quietos y botín.
