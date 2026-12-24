# Auditoría de límites (1.0.3889.0, 2026-12-24)

«Original»: leído de tu `update.rpf` con `NightPatch --informe`. «En juego»: capacidad leída con el juego abierto.

| Límite | Original | Ampliado | Método | Fuente | En juego |
|---|---|---|---|---|---|
| `Object` | 2300 | 3300 | gameconfig | informe, [C] | sí, 3300 |
| `Peds` | 256 | 340 | gameconfig | informe, [C] | sí, 340 |
| `phInstGta` | 10030 | 18000 | gameconfig | informe, [C] | sin leer |
| `CMoveObject` | 300 | 620 | gameconfig | informe, [C] | sin leer |
| `AttachmentExtension` | 430 | 860 | gameconfig | informe, [C] | sin leer |
| `CEvent` | 950 | 4200 | gameconfig | informe, [C] | sin leer |
| `CTask` (2.ª entrada) | 2100 | 8192 | gameconfig | informe, [C] | sin leer |
| `fwDynamicEntityComponent` | 8192 | 40000 | gameconfig | informe, [C] | sin leer |
| `Dummy Object` | 10010 | 15000 | gameconfig | informe, [C] | sin leer |
| `Vehicles` | 300 | — | gameconfig | informe | 300 |
| `fwScriptGuid`, `CScriptEntityExtension` | 700 (solo la 2.ª) | 3072 | ScriptHookV | [C] | 3072 |
| `Building` | — | — | no tocado | ASI | 60000 |
| Peds simultáneos reales | ~205-256 | — | no ampliable hoy | cierres del mod | — |
| Heap de juego | 478 MiB | no | hook/memoria | [H], patrón único | 1024 se escribió y se cerró |
| Reserva de streaming | 1024 MiB | no | hook/memoria | [F] | sin aplicar |
| Presupuesto de texturas | sin medir | no | hook/memoria | [F] | sin aplicar |
| Buffers de streaming, stores, `ArchiveCount` (4440) | varios | no | gameconfig | informe | sin tocar |
| Static bounds | 14700 | no | limit adjuster | [S], sin probar | — |
| Luces LOD | 512 / 6144 / 384 | no | ASI de terceros | [L], sin probar | — |
| Luces ambientales del mod | 48 | 48 + 48 lejanas | mod (no es del motor) | código | sin confirmar |
| Arquetipos | 65521 | no | no ampliable | [C] | — |

## No ampliado: porqué y alternativa
| Qué | Porqué | Alternativa |
|---|---|---|
| Heap, streaming, texturas | Exigen modificar código y el juego se cierra | [H] de terceros, sin probar en 3889 y también parchea; solo si falta memoria |
| Más zombis a la vez | Límite oculto bajo 256; a ~340 se congela | Censo del mod: los lejanos sin cuerpo |
| Más de 3072 entidades con handle | Lo fija ScriptHookV | Decorado fijo en ymap no gasta handles (sin probar) |
| Distancias de dibujo | No amplían capacidad y los LOD largos se asocian a cierres | No aplicado |
| Iluminación lejana del mapa | El parche nocturno la anula a propósito | Reparto 48 + 48 |

## Fuentes
- [C] https://github.com/pnwparksfan/gameconfig/blob/master/versions/3889/gameconfig.xml (modificado, no original)
- [H] https://github.com/Chiheb-Bacha/gtav-HeapAdjuster-ini
- [F] https://github.com/citizenfx/fivem (`PatchExtendedBudgeting.cpp`), solo como referencia
- [S] https://github.com/Nochala/StaticboundsLimitAdjuster
- [L] https://github.com/Hydraxonn/LodLightLimitPatch
