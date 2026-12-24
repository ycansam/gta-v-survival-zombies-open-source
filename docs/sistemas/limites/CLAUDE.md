# Límites del motor (GTA5.exe 1.0.3889.0, modo historia)

- [auditoria/CLAUDE.md](auditoria/CLAUDE.md) — tabla de límites, método, fuente y qué está comprobado.
- [instalacion/CLAUDE.md](instalacion/CLAUDE.md) — compilar, instalar, quitar, probar y compatibilidad.

## Piezas
| Pieza | Qué hace |
|---|---|
| `tools/nightpatch/PoolLimits.cs` | Amplía los pools en `gameconfig.xml`; es lo único que amplía capacidad |
| `native/limits/` | ASI que lee versión, pools y memoria. En solo lectura no toca el código |
| `src/enginelimits/` | Canal con el ASI, panel de diagnóstico y prueba de estrés (menú Ayuda) |
| `src/config/CapsSettings.cs` | Topes del mod en `scripts/UltimoRefugio/limites.ini` (Insert recarga) |

## Regla: no modificar el código del juego desde el ASI
Con perfil `medio`, `alto` o `Censo=1` el plugin reescribe llamadas, engancha la reserva de pools o cambia el heap. Con eso el juego se cerraba al cargar (ejecución en `0x7ff6a97c8200`, al cambiar de modelo). En solo lectura cargó la partida.
- Causa probable: comprobación de integridad del juego. Inferencia: no se ha aislado cuál de los parches la dispara.
- No escribir código para anularla. Ampliar por datos.
- Instalado: `Perfil=diagnostico`, `Censo=0`.
