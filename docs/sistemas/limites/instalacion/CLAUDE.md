# Límites: compilar, instalar, quitar y probar

`<juego>` = carpeta de GTA V. Todo con el juego cerrado.

## Compilar
| Qué | Comando (desde la raíz del proyecto) |
|---|---|
| Mod | `dotnet build -c Release UltimoRefugio.csproj` |
| Plugin (WinLibs `mingw64\bin` en el PATH) | `cmake -S native/limits -B native/limits/build -G Ninja -DCMAKE_BUILD_TYPE=Release` y `cmake --build native/limits/build` |
| Pruebas | `ctest --test-dir native/limits/build`; `dotnet run -c Release --project tools/<Sim>` (ActionSim, CampaignSim, LootSim, PersistSim, LimitsSim) |
| Parche de pools | `dotnet build -c Release tools/nightpatch/NightPatch.csproj -p:CodeWalker=<carpeta con CodeWalker.Core.dll>` |

## Instalar
1. Copiar `<juego>/mods/update/update.rpf` a `update.rpf.antes-pools`.
2. `NightPatch.exe "<juego>"` (`--informe` solo muestra; `--peds N` cambia Peds).
3. Copiar `UltimoRefugio.dll` a `<juego>/scripts/`.
4. Copiar `UltimoRefugioLimits.asi` (de `build/`) y su `.ini` (de `config/`) a `<juego>/`.

## Quitar
- Pools: restaurar `update.rpf.antes-pools`.
- Mod: restaurar `scripts/UltimoRefugio.dll.antes-limites`.
- Plugin: borrar `.asi` e `.ini`, o `ModoSeguro=1`.
- Partidas copiadas: `UltimoRefugio.save.antes-limites`, `guardados.antes-limites`, `partida.antes-limites`.

## Probar
- Diagnóstico: menú Ayuda → «Diagnóstico de límites»; `UltimoRefugioLimits.log`.
- Estrés: menú Ayuda → «Prueba de estrés». Escribe `scripts/UltimoRefugio/estres.csv`.
- Antes y después: poner `etiqueta=` en `limites.ini` y repetir en el mismo sitio y hora.
- Cierres: abrir el juego y **después** `python -I tools/crash_frida.py` (engancharlo antes impide arrancar).
- `tools/monitor_gta.ps1`: memoria y VRAM durante la sesión.

## Compatibilidad
- Solo `1.0.3889.0`; con otra versión el plugin queda en modo seguro.
- Comprobado junto a ScriptHookV 3889, ScriptHookVDotNet 3.7, Menyoo y RageOpenV.
- No instalar a la vez otros ajustadores de pools o heap sin probarlos por separado.
- Tras actualizar el juego o `update.rpf`, repetir el parche.

## Pendiente de probar en juego
- Superar 2300 objetos sin cierre.
- Prueba de estrés completa, con `etiqueta` antes y después, y que borra lo que crea.
- Panel de diagnóstico y menú de Ayuda legibles; luces 48 + 48 de noche.
- Aguante en sesiones largas con los pools ampliados y el heap de serie.
