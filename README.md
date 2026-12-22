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
| `src/lighting/` | Iluminación ambiental dinámica: farolas y lámparas reales con estado (buena, averiada, muerta); ajustes en `config/LightingSettings.cs`, interruptor `iluminacion_dinamica` |
| `src/survivors/` | Bandos, puestos, comunidad y compañeros |
| `src/companion/dog/` | Perro compañero (sigue, muerde infectados, invulnerable); ver `docs/sistemas/perro/CLAUDE.md` |
| `src/events/` | Nidos, socorros y asaltos |
| `src/save/` | Guardado y carga de la partida |
| `src/GamepadInput.cs` | Controles de mando |
| `src/resources/` | Existencias, saqueo, hambre y guardado |
| `src/refuge/` | Refugio |
| `src/vehicles/` | Combustible, gasolineras, reparar motores (`workshop/`), maleteros (`storage/`) y coche personal (`personal/`); ver `docs/sistemas/vehiculos/CLAUDE.md` |
| `src/items/` | Objetos, rarezas y tablas de loot |
| `src/weapons/` | Una sola arma principal y armas tiradas en el suelo |
| `src/hud/` | Pantalla |
| `src/ui/` | Kit de dibujo de la interfaz (paneles, casillas, tema); ver `docs/sistemas/interfaz/CLAUDE.md` |
| `src/spawning/` | Colocación en el mundo |
| `assets/music/` | Música CC0; se copia a `scripts/UltimoRefugio/music/` |
| `assets/sounds/` | Gemidos CC0; se copian a `scripts/UltimoRefugio/` del juego |
| `tools/` | Comprobación de documentación e iconos (`icons.py` genera `assets/icons/`, que se copia a `scripts/UltimoRefugio/icons/`) |

## Controles
Arranca solo. Insert recarga el mod sin cerrar el juego. H o cruceta arriba: menú (guardar, cargar, personaje, nueva partida, ayuda); cruceta abajo: mochila. E: saquear, reclutar o quemar un nido. B: fijar refugio. N: mejorarlo. Mando: cruceta derecha para actuar; mantenerla (con aviso y barra) fija o mejora el refugio. F5 guardar, F9 cargar (mando: desde el menú; autoguardado cada 3 min). F10: apagar o encender el mod.

Documentación: `docs/CLAUDE.md`.

Si el mod falla, el detalle queda en `scripts/UltimoRefugio/error.txt` y no se guarda la partida.

Mapas externos de Menyoo: se colocan solos desde `scripts/UltimoRefugio/mapas/`; ver `docs/sistemas/mapas-externos/CLAUDE.md` (`src/externalmaps/`).
Mochila: tecla I o menú (H / cruceta arriba); rejilla de huecos con peso máximo; ver `docs/sistemas/objetos/CLAUDE.md` (`src/bag/`, `src/items/`).
