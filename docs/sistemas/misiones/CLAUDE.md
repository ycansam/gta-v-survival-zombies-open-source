# Misiones del juego original

Solo modo historia (`NETWORK_IS_SESSION_STARTED` verdadero: no hace nada). Código: `src/outbreak/MissionLock.cs`, listas en `src/config/MissionScripts.cs`; se llama desde `SurvivalScript.Run`, antes de la retirada por misión.

## Qué hace
- Cada ~3 s termina (`TERMINATE_ALL_SCRIPTS_WITH_THIS_NAME`) los scripts de la lista que tengan hilos (`GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH`): lanzadores `launcher_*` de extraños y locos, `mission_triggerer_a..d`, `friends_controller`, y actividades (golf, tennis, darts, shooting_range, strip club, taxi, grúa, escuela de vuelo, triatlón, yoga, cine, atracos). Si mató alguno, baja `SET_MISSION_FLAG` para que el mod no se retire.
- Oculta (`SET_BLIP_DISPLAY` 0) los blips con sprites de misión/actividad (lista `BlipSprites`). No toca los del mod porque usan otros sprites (1, 40, 357, 270, 280, 361).
- Cada 250 ms devuelve el movimiento libre: `SET_PED_MAX_MOVE_BLEND_RATIO` 3.0, `SET_PLAYER_SPRINT` y `ENABLE_CONTROL_ACTION` de esprint. No actúa en coche, en sigilo, en ragdoll ni con menos del 25 % de vida.
- Rastro: `Breadcrumb` la primera vez que se termina cada script y `StuckLog.Trace` con los terminados.

## Nunca se terminan
`main*`, `flow_controller`, `standard_global_init`, `startup`, `player_controller*`, `respawn_controller`, `stats_controller`, `savegame*`, `selector`, `cellphone_controller`, `shop_controller`, `candidate_controller`, `ambient*` (cambio de personaje, guardado, tiempo/mundo y tiendas dependen de ellos).

## Reversible
`scripts/UltimoRefugio/misiones.txt` con `activas=1` devuelve el comportamiento original sin recompilar (se relee cada ~3 s; por defecto, desactivadas). Los scripts ya terminados no vuelven hasta recargar la partida.

## Restricción de «solo andar» en el Simeon's
Causa no confirmada: el mod no limita el movimiento (no hay llamadas de bloqueo en `src/`); se atribuye a un script del juego o de la tienda. Se contrarresta reponiendo el máximo de movimiento. Si persiste, buscar qué script lo pone.

## Riesgos y sin verificar
- Los nombres de script y sprites vienen de listas públicas, no de pruebas en juego; los inexistentes se ignoran.
- Una misión de historia ya en curso (script propio) sigue siendo detectada por `GET_MISSION_FLAG` y retira el mod.
- Apagar `friends_controller` y los `mission_triggerer` puede dejar la historia sin avanzar (es lo buscado).
- Un blip ajeno con sprite de la lista quedaría oculto.
