# Perro compañero
Rottweiler (`a_c_rottweiler`; si no carga, pastor alemán `a_c_shepherd`) que sigue al jugador y muerde infectados. Código en `src/companion/dog/`.

## Piezas
- `DogCompanion`: orquestador (cada 250 ms). Cableado en `Survival`: `Update` tras los compañeros y `Clear` en `Discard`.
- `DogBrain` (único sitio donde se decide el estado) con `DogContext` (lo que hace el jugador) y `DogState`.
- `DogAttack` (ataque animado), `DogTargets` (elige objetivo), `DogOrders` (tareas sin repetir), `DogBite` (daño), `DogTether` (perdido o atascado).
- `DogRide` (subir, viajar, bajar), `DogRideMotion` (gestos), `DogSeat` (asiento, puerta, diccionario), `DogClips` (animaciones).
- `DogLook` (aspecto), `DogSpawner` (crear, ocultar, reaparecer, teletransportar, borrar), `DogSafety` (invulnerable y relaciones), `DogIdentity` (su handle).

## Estados y prioridad (de mayor a menor)
| Estado | Cuándo | Qué hace |
|---|---|---|
| Riding | jugador en vehículo apto y el perro sube con animaciones | acoplado al asiento, ver Viajar |
| Waiting | jugador en vehículo no apto o la subida falla | oculto (invisible, congelado) y llevado a su posición cada 1 s |
| Close | herido (<35 % de vida) o sigilo | pegado al jugador, no ataca |
| FleeWith | sprint sin disparar, apuntar ni pelear | corre con el jugador, no ataca |
| Attack | hay objetivo | va al infectado y lo muerde |
| Follow | resto | sigue detrás del jugador a su ritmo |

Objetivo: infectado a <18 m del perro y <25 m del jugador, en ataque o a <10 m del jugador; el más cercano al jugador. Sin objetivo en zonas seguras.
Ataque: ver sección Ataque.

## Invisible e intocable
- `SET_ENTITY_INVINCIBLE`, `SET_ENTITY_PROOFS` todo, sin ragdoll; se reaplica cada 2 s.
- No apuntable (`SET_PED_CAN_BE_TARGETTED`, `..._BY_PLAYER`, `SET_ENTITY_IS_TARGET_PRIORITY`). `OpenSeason` lo salta (si no, lo volvería apuntable).
- Grupo `UR_PERRO`: Companion (0) con el jugador, Respect (1) con los grupos del mod y los del juego, en ambos sentidos.
- Infectados: nunca está en la lista de supervivientes de `Horde.Update`; además `Senses.Candidates` lo filtra con `DogIdentity`. No genera ruido.
- No se une al grupo del jugador (usa sus propias tareas).

## Tope de personajes
Solo se crea si `Pools.PedRoom`; reintenta cada 1,5 s. Al crearlo llama a `Pools.AddPed()`. Oculto conserva su plaza. No hay reserva propia en `Pools`: si la reserva está llena no aparece hasta que haya sitio.

## Teletransporte y persistencia
Ver sección Teletransporte.
Rastro: `Breadcrumb.Step("perro: ...")` al crear, borrar, ocultar, reaparecer, teletransportar y cambiar de estado.

## Aspecto
Modelo `a_c_rottweiler`; si no es válido o no carga en ~12 s, `a_c_shepherd`. La tecla `.` (`Controls.DogLook`) cicla por todas las combinaciones modelo/textura del componente 0, muestra «Perro: aspecto N/M» y guarda la elegida en `scripts/UltimoRefugio/perro.txt`; se aplica al crear y al reaparecer. Por defecto, combinación 0/0. En `ultimo-paso.bin` quedan los recuentos de variaciones.

## Viajar en coche
Solo con `a_c_rottweiler`. Cualquier vehículo con al menos 2 asientos (`PassengerCapacity` >= 1, no cuenta al conductor) salvo moto, bici, barco, avión, helicóptero y tren; esos quedan ocultos (Waiting). Asiento libre por orden: trasero derecho, trasero izquierdo, copiloto. Sin hueso de asiento usa una posición calculada con las dimensiones del modelo (ATTACH sin hueso). Sin puerta trasera usa la del copiloto.

Diccionario `creatures@rottweiler@in_vehicle@` + `4x4` (SUVs, OffRoad, Industrial, Utility, Military), `low_car` (Sports, Super, Coupes, Muscle, SportsClassics, Compacts), `van` (Vans, Commercial, Service, Emergency) o `std_car`.

Flujo: va a la puerta (7 s), abre, `get_in` (2,5 s), se acopla (colisión off, visible, sin alfa) y repite `sit`. Si no llega a tiempo, el coche arranca (>4 m/s) o está a >25 m y fuera de vista, salta directo al asiento. Solo se oculta si el diccionario no carga en 3 s o el vehículo no es apto. Offset del acoplado (0, 0,1, 0,35) y rotación 0: estimados. Cada elección deja `Breadcrumb` «perro: viaje visible|oculto motivo ...». Gestos: `lean_*`, `shunt_from_*`, `bark`. Al bajar: `get_out`, desacopla y lo deja a ~2 m de la puerta; a >4 m/s o si el vehículo desaparece, sin animación.

## Ataque
`TASK_GO_TO_ENTITY` (una sola vez por objetivo, no se reemite) hasta 1,8 m; para, `TASK_TURN_PED_TO_FACE_ENTITY`, y reproduce `attack` (`ground_attack_0` si el objetivo está en ragdoll) de `creatures@rottweiler@melee@streamed_core@`. El daño (35) se aplica una vez por clip al 50 % (`GET_ENTITY_ANIM_CURRENT_TIME`, o al 60 % del tiempo si falla); pausa de 350 ms tras el clip. Al acercarse a <12 m gruñe una vez por objetivo (`taunt_01/02` de `...streamed_taunts@`, cuerpo superior). Sin rottweiler o sin cargar los diccionarios en 3 s: acercamiento + mordisco sin animación cada 600 ms. El estado se retiene 600 ms salvo Riding, Waiting y FleeWith.

## Teletransporte
Solo fuera de su vista (`IS_ENTITY_ON_SCREEN` y línea de visión): a >45 m, o a >25 m sin avanzar 8 s; reaparece a 10-16 m en suelo válido, de cara al jugador. Si lo ve, corre hasta él. Nunca atacando a menos de 10 m del jugador ni subiendo o bajando del coche. Cada teletransporte deja `Breadcrumb` con causa y distancia.
