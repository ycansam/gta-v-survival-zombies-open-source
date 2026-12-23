# Teclas y botones

Tabla completa de acciones: `src/config/Controls.cs` y [controles](../../../sistemas/controles/CLAUDE.md). Menús: `Frontend*` (no reasignables, son los de GTA).

## Escritas fuera de `Controls.cs` (antes de los cambios; hoy salen de `Controls`, salvo los números 177 y 45)
| Sitio (`src/`) | Qué usa |
|---|---|
| `events/Nest.cs:163` | `Control.Context` |
| `campaign/stage/GtaStage.cs:95` | `Control.Context` |
| `ui/InputGlyphs.cs:10` y siguientes | textos "E", "I", "H" fijos |
| `SurvivalScript.cs:217,222` | textos "Y" y "G" fijos |
| `Survival.cs:443` | texto "H o cruceta arriba" |
| `search/`, `vehicles/workshop/`, `vehicles/upgrades/` | número 177 (Atrás) |
| `weapons/wear/JamControl.cs` | número 45 (recargar de GTA) |

## Choques (decisión vigente: se anula el control de GTA con `ui/KeyShield`)
| Tecla | Mod | GTA V modo historia | Decisión |
|---|---|---|---|
| F5 / F6 / F7 | guardar, día/noche, decorado | cambiar de personaje | corregido: anulado siempre |
| F9 / F10 | cargar, apagar el mod | soltar arma / munición | corregido: anulado siempre |
| G | hacer mío (mantener) | granada arrojadiza | corregido: anulado junto a un vehículo |
| B, H, Z, L, K, M, N, T, Y, U | varias | señalar, faros, radar, cine, chat y menús | corregido: anulado siempre |
| E | actuar, salida de emergencia, nido | contexto, bocina, recoger | corregido: anulado con algo que actuar |
| Cruceta der. / abajo | actuar / mochila | contexto / personajes | der.: es el mismo «actuar»; abajo: anulada |
| Atrás (177) | cerrar menús y cancelar | teléfono (no se abre con Atrás) | descartado: sin choque |
