# Auditoría del botín (2026-12-24)

Revisión de código y sorteos fuera del juego. Nada probado jugando. Sin revisar: ropa encontrada (`FoundClothing`) y reparto por habitaciones.

Probabilidad de cada objeto: `probabilidades.html` (CSV: `por_registro.csv`, `por_tirada.csv`). Se regenera con `dotnet run -c Release --project tools/LootSim -- --tabla <carpeta absoluta>`; fuera quedan ropa, soldados, objetos especiales y el factor de zona.

## Fuentes
| Fuente | Se repone | Se guarda | Tope de épicos | `dificultad` |
|---|---|---|---|---|
| Suelo exterior (`AreaLoot`) | 45 min | `cells=`, `items=` | 3 por distrito y hora | no |
| Cajas de saqueo (`Scavenging`, 49 zonas × 9) | 25 min | `looted=` | no | no |
| Interior: suelo y muebles | 25 min | `interiores=`, `cont:` | 2 y 1 | sí |
| Vehículos | nunca | `stash:` | no | sí |
| Cadáveres | por cuerpo | `corpses=` | no | no |
| Sucesos, búnkeres, nidos, llaves | evento | según | sucesos: 2 | sucesos |

## Hallazgos (pendientes salvo indicación)
| # | Gravedad | Hallazgo |
|---|---|---|
| 1 | alta | Solo `water_bottle` y `food_can` se consumen solos (`Needs.Update`, `Inventory.TakeWater/TakeFood`). La mitad de las bebidas salen como `soda` y unos 2/3 de la comida como aperitivo, barrita o ración: hay que usarlos a mano |
| 2 | alta | Cajas de armería, comisaría y militar: arma segura con 24 balas en cada una (216 cajas cada 25 min) y blindaje; las militares dan 100 y a veces granadas (`resources/LootTable.cs`) |
| 3 | alta | Lo que se deja en un mueble se pierde al cambiar el ciclo del interior (25 min): `ContainerStore.Get` regenera si el ciclo no coincide |
| 4 | media | `MaxModified` (250 muebles, 300 compartimentos): cada uno abierto cuenta; al pasarlo se olvida el más antiguo, con lo que se hubiera dejado, y vuelve a salir botín. Solo se protege el coche propio |
| 5 | media | `botin.ini` no alcanza a las cajas salvo `peso_` y `grupo_`: ni cantidad ni `vacios` |
| 6 | corregido | Lo que no se cogía de una caja quedaba en el suelo sin caducar; ahora dura 10 min. Lo de un cadáver se queda en el cuerpo y desaparece con él |
| 7 | baja | Recompensas de nido y rescate caen como temporales: armas o ropa que no caben desaparecen a los 10 min |
| 8 | corregido | Comisarías no dan comida ni bebida; lo militar no da bebida |
| 9 | corregido | El reinicio de botín borraba `interiores=` y habría regenerado muebles con cosas de ciclo mayor que 0 |

## Revisión de la tabla (aplicada 2026-12-24)
Trece ajustes: caja fuerte propia, recuerdos y joyas en casas, guanteras sin ropa, asientos sin bultos, congelador casi vacío, cadáveres sin bultos, exteriores con pocas armas, un arma y munición en cajas armadas, cajas civiles sin armas de fuego, porra antes que cuchillo, escopetas en casas y campamentos, pesos por objeto y lugar, agua en policía y militar. Cambia el 2 de arriba: las cajas armadas siguen dando un arma segura y blindaje.

## Pendiente
1. Consumo automático de cualquier bebida y comida (1).
2. Multiplicador `cajas` en `botin.ini` (5).
3. No regenerar un mueble con contenido; al recortar, olvidar primero los vacíos (3, 4).
