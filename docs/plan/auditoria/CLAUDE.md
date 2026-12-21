# Auditoría para el overhaul de supervivencia (2026-12-20)

## Hallazgo clave
El proyecto **no es** `simple-zombiesmod`: es «Último Refugio», mod propio (C#, SHVDN3, ~26 700 líneas, 1 commit) con infectados, convoyes, fortalezas, campamentos y guardado ya hechos. `simple-zombiesmod` no está instalado ni en el repo. Se parte de Último Refugio; el mod de referencia solo se estudia (sin copiar código).

## Ya existe (conservar)
Infectados (4 tipos, sentidos, ruido, correa, horda, población persistente), voces, nidos, ruinas, decorado, campamentos con comercio por materiales, fortalezas rivales, convoyes, hospital, noche, guardado con semilla, depuración (U). Zombis no sueltan dinero (no hay código de dinero salvo restaurarlo al morir).

## Existe pero hay que cambiar
| Sistema | Estado actual | Archivo |
|---|---|---|
| Mochila | 20 huecos fijos; armas = todas las del jugador; comida/agua/materiales como contadores | `src/bag/` |
| Existencias | 5 contadores enteros, sin objetos con identidad | `src/resources/Inventory.cs` |
| Loot | Se entrega directo al inventario al pulsar E; 7 tipos de caja, sin rareza | `LootTable.cs`, `Scavenging.cs`, `Searching.cs` |
| Gasolineras | 10 fijas, sin existencias; reposición por cooldown en ms de juego, no por reloj | `src/vehicles/Fuel.cs` |
| Gasolina | Infinita por defecto | `NeedsSettings.InfiniteFuel` |
| Marcadores | Se crean todos al inicio (gasolineras, puestos, campamentos, nidos) | `Fuel.Mark`, `Outposts`, `RefugeeCamps` |
| Minimapa/zombis | Radar de ruido y blips de zombi ya existen; rango visual no comparado con detección | `infected/NoiseRadar.cs`, `ZombieBlips.cs` |
| HUD | Solo barras de hambre/sed | `src/hud/SurvivalHud.cs` (63 líneas) |

## Nuevo (no existe)
Objetos físicos recogibles con rareza; inventario por slots con peso y apilado; mochilas con capacidad; accesorios y calibres; arma única con soltado; tablas de loot por tipo de lugar y vehículo; descubrimiento de marcadores; búnkeres; comerciantes de vehículos y médico; UI de conducción; vegetación y césped.

## Viabilidad técnica (ScriptHookVDotNet, sin NUI/HTML)
- UI de slots con iconos SVG: solo con sprites/texturas 2D (`CustomSprite`/`.ytd`) o dibujo propio; SVG directo no se carga.
- Mochila con modelo: requiere prop de GTA adjunto al ped (componente de ropa) o prop propio; modelos nuevos exigen mod de archivos.
- Césped flotante y variedad vegetal: son archivos del juego (ymap/ytyp), no scripts; solo viable con paquete de mapa (`tools/mappack` ya existe).
- Un arma única: soltar el arma previa como pickup con accesorios y munición es viable con `CREATE_AMBIENT_PICKUP` y componentes.
- Reloj: usar `World.CurrentDate`; el día del juego dura 48 min reales por defecto (reposición cada 24 min).

## Riesgos
Reescribir inventario toca guardado, tienda, saqueo, hambre y menú a la vez; formato de `UltimoRefugio.save` cambia. Rediseño de marcadores toca 8 sistemas. Sin pruebas automáticas: todo se prueba en juego.

## Orden propuesto
1 Modelo de objeto + rareza + tablas (`src/items/`). 2 Inventario por slots sobre eso, con migración del guardado. 3 Pickups físicos y arma única. 4 Mochilas y accesorios. 5 Gasolineras con existencias y reloj. 6 Descubrimiento de marcadores y depuración. 7 Economía y comerciantes. 8 Búnkeres y campamentos. 9 UI de conducción. 10 Mundo (vegetación, minimapa).

## Decisiones (2026-12-20)
- Base: Último Refugio (no simple-zombiesmod). Objetivo: completar las 12 fases del overhaul encadenadas, sin pedir «continua».
- Fase 2 obj. 1 hecho: `src/items/` (rareza, definición, montón, catálogo, perfiles y sorteo de loot). Compila; aún no está conectado al juego.
- Siguiente: inventario por slots sobre `ItemStack` y migración del guardado.
