# Auditoría y alcance del goal

## Alcance
El goal se redactó para un servidor FiveM con ESX y `ox_inventory`. El proyecto real es este mod de modo historia (C#), así que:

| Del goal | Aquí |
|---|---|
| Recurso FiveM, ESX, `ox_inventory` | No existen; se usan el mod y su inventario (`src/bag`, `src/items`) |
| Sincronizar linternas entre jugadores | No aplica: un solo jugador |
| Sintaxis Lua/JS | No hay Lua; se comprueba compilando el C# |
| «El servidor arranca sin errores» | Sin verificar: falta que alguien entre en modo historia y mire si el mod carga |
| Un commit por fase | No cumplido: bloques que compilan, porque las fases comparten el controlador |

## Qué más toca lo mismo
| Sistema | Convivencia |
|---|---|
| Cámaras propias (`campaign/stage/CinemaCamera`, `character/Creator`) | No se desactivan las capas durante sus planos: sin comprobar |
| `search/SearchSession`, reparación de motores | Tienen su animación; los gestos no las sustituyen |
| `character/FreeHands`, `bag/Torch`, `vehicles/Headlights` | Sin cambios salvo el haz de la linterna |
| Sacudidas de cámara | Solo `firstperson/camera/CameraShaker` |

## Fases sin código propio
| Fase | Estado |
|---|---|
| 2, cuerpo y ropa | Los pinta la primera persona del juego; el mod no añade nada. Sin comprobar |
| 4, precisión | Con miras no se añade nada; desde la cadera las sacudidas pueden desviar. Sin medir |
| 11, escaleras, puertas, pasillos, interiores | Cámara y colisión del juego. El mod retira sus capas al trepar, saltar o caer; en escaleras de mano sin comprobar. Sin control del recorte de cámara (no hay native) |
