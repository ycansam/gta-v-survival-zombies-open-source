# Mapas externos (Menyoo)

Mapas XML de Object Spooner (Menyoo) que el mod coloca solos al cargar, sin abrir ningún menú. Código: `src/externalmaps/`.

- Lee todos los `*.xml` de `scripts/UltimoRefugio/mapas/` (uno por cuarto de segundo).
- Lee objetos (`Type 3`) y vehículos (`Type 2`, solo como sitio de coche). Ignora personajes (no toca a los infectados) y piezas enganchadas.
- Crea únicamente lo que está a menos de 150 m del jugador, borra a más de 210 m, y nunca más de 450 props a la vez (y con hueco en `PropBudget`).
- Un modelo que no existe en el juego (de un addon no instalado) se salta sin error.
- Instalados: los 8 mapas de «The Dead Among Us» (Airport, City, Creepy tunnel, Freeway, Motel, Road, Sandy, Forgotten city); autor denedwin, sin licencia indicada: no se versionan, se copian a mano a la carpeta de arriba.
- Custom Props Add-On: sus modelos extra necesitan además `update/x64/dlcpacks/addonprops/dlc.rpf` y la línea `dlcpacks:\addonprops\` en el `dlclist.xml` del juego (OpenIV).

## Qué se mueve y qué queda fijo (`MapClassifier.cs`)
- Fijo por nombre: vegetación, terreno y rocas, edificios y colinas (`build_`, `lf_house`, `db_apart`, `land_`, `csx_`), grúas, andamios, vallas publicitarias, depósitos, pórticos, tráileres, escombros grandes (`prop_rub_wreckage`) y manchas de sangre.
- Fijo por tamaño: cualquier lado de más de 6 m o altura de más de 5 m (`GET_MODEL_DIMENSIONS`): túneles, rampas, muros, contenedores largos.
- Todo lo demás (basura, barriles, señales, conos, cajas, maletas, vallas sueltas, mobiliario) es movible: nace congelado y, con la colisión del suelo cargada (`HAS_COLLISION_LOADED_AROUND_ENTITY`), se apoya (solo si está a menos de 1 m del suelo), pasa a dinámico con colisión y física activas.
- Si alguien lo aparta más de 1,5 m, `MovedThings.AdoptMapProp` lo guarda en `MovedProps` con id `mapa:{archivo}#{índice}`: queda donde está y el original no vuelve (sin duplicados, también tras guardar).

## Coches
- Los props con forma de coche (`prop_rub_carwreck_*`, `buswreck`, `trukwreck`, `prop_distantcar_night`) y los `Type 2` del XML son sitios de coches reales de escenario (`../vehiculos/CLAUDE.md`). Un `Type 2` usa su modelo si es un coche.
- Un coche llevado por el jugador se apunta en `mapas-llevados.txt` (junto a la carpeta `mapas`) y no reaparece en su sitio.
