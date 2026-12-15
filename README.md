# Último Refugio
Mod de supervivencia zombi para el modo historia de GTA V Legacy, inspirado en el género de State of Decay. C# (.NET 4.8) sobre ScriptHookVDotNet 3.

## Comandos
| Comando | Qué hace |
|---|---|
| `dotnet build -c Release` | Compila `UltimoRefugio.dll` en la carpeta de salida de `bin` |

## Estructura
| Carpeta o archivo | Qué hace |
|---|---|
| `src/SurvivalScript.cs` | Arranque automático, misiones y teclas |
| `src/Survival.cs` | Composición y orden de actualización |
| `src/config/` | Constantes de ajuste |
| `src/camps/` | Campamentos de refugiados y sus servicios |
| `src/character/` | Creador y aspecto del personaje |
| `src/memory/` | Coches recordados y zonas olvidadas |
| `src/people/` | Personajes con nombre, diálogos y encargos |
| `src/menu/` | Menú de ayuda |
| `src/audio/` | Voces de cada infectado (NAudio) |
| `src/infected/` | Infectados, horda y ruido |
| `src/outbreak/` | Fin de la civilización, ambiente, zonas y barricadas |
| `src/survivors/` | Bandos, puestos, comunidad y compañeros |
| `src/events/` | Nidos, socorros y asaltos |
| `src/save/` | Guardado y carga de la partida |
| `src/GamepadInput.cs` | Controles de mando |
| `src/resources/` | Existencias, saqueo, hambre y guardado |
| `src/refuge/` | Refugio |
| `src/vehicles/` | Combustible y gasolineras |
| `src/hud/` | Pantalla |
| `src/spawning/` | Colocación en el mundo |
| `assets/music/` | Música CC0; se copia a `scripts/UltimoRefugio/music/` |
| `assets/sounds/` | Gemidos CC0; se copian a `scripts/UltimoRefugio/` del juego |
| `tools/` | Comprobación de documentación |

## Controles
Arranca solo. Insert recarga el mod sin cerrar el juego. H o cruceta arriba: menú de ayuda (guardar, cargar, personaje, nueva partida). E: saquear, reclutar o quemar un nido. B: fijar refugio. N: mejorarlo. Mando: cruceta derecha para actuar; mantenerla fija o mejora el refugio. F5 guardar, F9 cargar (mando: mantener cruceta izquierda para guardar). F10: apagar o encender el mod.

Documentación: `docs/README.md`.

Si el mod falla, el detalle queda en `scripts/UltimoRefugio/error.txt` y no se guarda la partida.

Mochila: tecla I o menú (H / cruceta arriba); 20 huecos para armas, víveres y ropa (`src/bag/`).
