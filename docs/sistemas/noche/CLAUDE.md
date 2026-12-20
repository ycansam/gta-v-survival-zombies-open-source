# Noche oscura

Dos capas:

1. **Archivos del juego** (`tools/nightpatch`): copia `update\update.rpf` a `mods\update\update.rpf` y cambia en la copia los climas (`timecycle\w_*.xml`) y `visualsettings.dat`: sin resplandor de ciudad, cielo y luna tenues, sin luces lejanas y sin que la imagen se aclare sola. Valores en `NightValues.cs`.
2. **El mod**: apagón, interiores oscuros y filtro opcional (tecla J).

La carpeta `mods` la carga `RageOpenV.asi` (código abierto, `github.com/Chiheb-Bacha/RageOpenV`), compilado desde fuente.

## Rehacer el parche
Tras una actualización del juego o al cambiar valores, con el juego cerrado:
1. Compilar `CodeWalker.Core` (`github.com/dexyfex/CodeWalker`).
2. `dotnet build -c Release -p:CodeWalker=<carpeta de la dll>` en `tools\nightpatch`.
3. `NightPatch.exe "<carpeta de GTA V>"` (parte siempre del original).

## Quitarlo
Borrar `RageOpenV.asi` y la carpeta `mods` de la carpeta del juego. Los originales no se modifican.
