# Objetivo (/goal) — survival zombie completo

Regla del usuario (2026-12-20): el comportamiento de los infectados de Último Refugio no se toca; del mod de referencia solo se toman sistemas, no zombis.
Ninguno de estos requisitos es opcional; no omitir ni simplificar sin justificación técnica y aprobación. No declarar hecho lo no probado en juego. Zombis actuales intactos. Base: Último Refugio (decidido 2026-12-20).
Estados: `hecho` compila y conectado · `parcial` · `—` sin empezar. Verificado en juego solo que el mod carga y corre sin errores (64-96 FPS); lo demás sigue sin probar.

| # | Requisito | Estado |
|---|---|---|
| 1 | Auditoría y copia de seguridad | hecho: auditoría en `docs/plan/auditoria/CLAUDE.md`; copia del estado previo en `backups/antes-del-overhaul.zip` (commit de partida, sin versionar) |
| 2 | Una sola arma; la anterior se suelta con accesorios y munición | hecho, sin probar (`src/weapons/`) |
| 3 | Mochilas (modelos, capacidades, rarezas, equipar, persistir) | hecho, sin probar: 3 mochilas equipables con modelo en la espalda (`BackpackGear.cs`); salen del saqueo |
| 4 | Todas las gasolineras (reposición cada 24 min reales por reloj de juego); gasolina como objeto | hecho, sin probar: descubre surtidores, existencias y bidón (`GasStations.cs`); en depuración (U) se ven también 20 surtidores aún no descubiertos con coordenadas aproximadas (marcador rojo) |
| 5 | Rango de detección frente a minimapa | hecho, sin probar: círculos de vista, persecución y ruido reales; puntos solo dentro de lo que atrae (detección intacta) |
| 6 | Objetos físicos recogibles en el suelo con nombre, rareza y acción | hecho, sin probar: `WorldItems.cs`; cajas, cadáveres y vehículos abren `LootMenu.cs`; lo no cogido queda en el suelo |
| 7 | UI de inventario por slots con iconos | hecho, sin probar: kit propio `src/ui/` y maniquí de equipo (`docs/sistemas/interfaz/CLAUDE.md`); casillas redondeadas, rareza en color, cantidad, peso, ficha, mover, dividir y tirar (`BagMenu.cs`); un PNG por objeto generado con `tools/icons.py` (`assets/icons/`, copiar a `scripts/UltimoRefugio/icons/`); SVG no se puede cargar en el juego; sin PNG cae al pictograma |
| 8 | Búnkeres con loot propio | hecho, sin probar: 5 recintos exteriores con botín único de nivel 1-3 y zona caliente de infectados (`bunkers/`); sin interior (el juego no lo abre); coordenadas a verificar en juego |
| 9 | Quitar ~mitad de campamentos y el refugio de la Guardia, sin huérfanos | hecho, sin probar: campamentos 9 a 5 (`OutpostSettings`); La Guardia reubicada en llanura vacía y hostil (decisión del usuario); personajes de sitios quitados se mudan (`Cast.At`) |
| 10 | Comisarías y bases militares: rareza, color, accesorios | hecho, sin probar: 10 comisarías y 7 bases con zonas de saqueo (`LootSettings`), accesorios como objetos compatibles solo con el arma que los admite |
| 11 | Marcadores ocultos hasta descubrir; DEBUG los muestra todos | hecho, sin probar: `Discovery.cs` cubre puestos, campamentos, nidos, fortalezas, zonas de saqueo y gasolineras; los de convoyes y bandidos son dinámicos y no se ocultan |
| 12 | Hospitales y farmacias con loot médico | hecho, sin probar: tablas distintas para hospital (cura grave) y farmacia; 5 hospitales y 4 farmacias en zonas fijas |
| 13 | Loot distinto por tipo de lugar | hecho, sin probar: 20 perfiles (`LootProfile.cs`) por lugar, vehículo y muertos |
| 14 | Silenciador reduce el ruido real | hecho, sin probar: arma silenciada = 0 m de ruido (`Loudness`); accesorios equipables y quitables (`Attachments.cs`); la lógica de atención de los infectados no se toca, así que el tirador aún puede ser localizado a corta distancia |
| 15 | Césped pegado al suelo, variedad, rendimiento | hecho, sin probar: vegetación baja apoyada midiendo el suelo bajo su huella real (rejilla 3x3 girada por su rumbo, `GroundFit.cs`), enterrada más en pendiente, y revisada cada segundo contra el suelo real a menos de 55 m (`GroundAudit.cs`); decorado recortado un 40-60 % (`DecorSettings`) |
| 16 | Refugio: mecánico/vehículos, médico, comida | hecho, sin probar: en el refugio propio aparecen médico y cocinero (mejora 1) y mecánico (mejora 2) (`RefugeServices.cs`); el mecánico repara, blinda, refuerza, pinta y vende una camioneta; blindaje y pintura se guardan con el coche; se paga con objetos |
| 17 | Zombis sin dinero; sueltan ropa y objetos comunes | hecho, sin probar: `DeathDrops.cs` (observa cadáveres, no toca su IA) |
| 18 | Militares sueltan armas sin munición, munición, accesorios, chalecos | hecho, sin probar: armas casi siempre descargadas; chalecos y accesorios solo si están en el catálogo (chaleco épico sí) |
| 19 | Loot en todo el mapa: casas, interiores, alcantarillas, trenes, vehículos | hecho, sin probar: celdas de 50 m por zona, 10 lugares ocultos (desagües, túneles, metro, estaciones; coordenadas aproximadas) con botín único en la boca, vehículos y vagones por clase; sin interiores propios porque el juego no los abre |
| 20 | Economía por trueque con valor por objeto y rareza | hecho, sin probar: pago con lo más barato por `ItemDef.Value` (`Inventory.Pay`); chatarra al vender |
| 21 | Persistencia de todo | hecho, sin probar: huecos, mochila, armas e ítems en suelo, gasolineras, descubiertos, celdas y búnkeres, blindaje y pintura de coches; falta persistir el progreso de saqueo de cajas ya existente (ya guardaba `looted`) |
| 22 | Optimización: loot por proximidad, sin duplicados | hecho: props solo a menos de 70-130 m, tope de 150 objetos y 80 armas, celdas con semilla fija; medido en juego (2026-12-20, conduciendo por Los Santos con 195 personajes, 128 vehículos y 2300 objetos): 64-96 FPS y sin errores en 5 min |
| 23 | Debug de loot, marcadores, gasolineras, entidades | hecho, sin probar: tecla U añade recuento de objetos por rareza, celdas, búnkeres, mochila y gasolineras; muestra todos los marcadores ya conocidos |
| 24 | UI de conducción rediseñada | hecho, sin probar: panel abajo a la derecha con velocidad, gasolina, casco y motor (`DrivingHud.cs`) |

Código: `src/items/` (modelo), `src/resources/` (existencias, saqueo). Fases y orden: [auditoria](../auditoria/CLAUDE.md).
