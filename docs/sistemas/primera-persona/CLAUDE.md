# Primera persona

La cámara es la nativa de GTA (vista 4): cuerpo, ropa, apuntado, recargas y colisiones son del juego. El mod le suma capas; fuera de primera persona lo deja todo como estaba. Una cámara propia anclada a la cabeza se descartó: hay informes de que rompe el movimiento y el apuntado.

- [auditoria/CLAUDE.md](auditoria/CLAUDE.md) — alcance real del goal, conflictos y lo no cumplido.
- [viabilidad/CLAUDE.md](viabilidad/CLAUDE.md) — qué está completo, con alternativa o imposible.
- [pruebas/CLAUDE.md](pruebas/CLAUDE.md) — pruebas en juego pendientes.

## Piezas (`src/firstperson/`)
| Archivo | Qué hace |
|---|---|
| `FirstPersonDirector.cs` | Único controlador: decide, reparte y restaura |
| `state/` | `BodyState` (paso, vida, carga, cansancio) y su lector |
| `camera/PitchChannel.cs` | Único que escribe la inclinación (cabeceo y vehículo) |
| `camera/CameraShaker.cs` | Único que sacude la cámara (impactos, pulso, asfalto) |
| `camera/` resto | Cabeceo, pulso por arma, vehículo, golpes |
| `movement/` | Forma de andar y ritmo por herida, carga y cansancio |
| `interaction/` | Gestos al comer, beber, curarse, usar y recoger |
| `audio/` | Respiración, latido y roce (`tools/body_sounds.py`) |
| `settings/`, `menu/` | Preferencias y su página del menú |

La linterna sigue en `src/bag/` (`Torch`, `TorchBeam`, `BeamStyle`).

## Reglas
- Nadie más llama a `SHAKE_GAMEPLAY_CAM` ni a la inclinación por fotograma: se pasa por esas dos clases.
- Con las miras no se añade sacudida ni inclinación: la puntería queda como en el juego.
- No crear sistemas médicos aquí: se lee `Vitals` (peso, comida, agua) y la vida del personaje.

## Configuración
Menú (H o cruceta arriba) > Primera persona, o `scripts/UltimoRefugio/primera-persona.txt` (se relee cada segundo). Perfiles: «inmersivo» (todo normal) y «estable» (sin cabeceo, respiración ni inclinación). «Primera persona mejorada: No» lo apaga todo.

## Compatibilidad
- La tercera persona no cambia; la linterna solo cambia en primera.
- Instalar: `UltimoRefugio.dll` en `scripts/` y `assets/sounds/body/*.wav` en `scripts/UltimoRefugio/body/`.
- Copia anterior a este cambio: `scripts/UltimoRefugio.dll.antes-primera-persona`.
