# Campaña «GTA V – DEAD CITY»

18 misiones sobre el mod. Guion: `docs/plan/campana/guion/CLAUDE.md`. Sin probar en juego.

## Piezas (`src/campaign/`)
| Carpeta o archivo | Qué hace |
|---|---|
| `core/` | Motor sin GTA: pasos, escenas, punto de control, `IStage` |
| `script/` | Las 18 misiones (`Act1`-`Act4`), sitios (`Places`) |
| `stage/` | Adaptador a GTA: reparto, grupos hostiles, cámara, pantalla, sonido, jugador |
| `CampaignHost.cs` | Lo que ve `Survival` |

## Comportamiento
- Partida nueva: empieza sola tras el creador de personaje. Partida anterior: menú → «Empezar la campaña».
- Guardado: línea `campana=estado;misión;paso`. Se guarda al activar, en cada punto de control y al cumplir.
- Cargar reanuda el objetivo desde el último punto de control sin mover al jugador de donde guardó; morir reaparece donde empezó el paso. Ambos rehacen el reparto.
- Cinemáticas: mantener Intro o A para saltar.
- Objetivo atascado: menú → «Saltar objetivo de la campaña».
- Perro: no está hasta cumplir la misión 8.
- Zonas azules fijas: casa de Strawberry y refugio de Tongva (`config/CampaignZones.cs`).
- Los infectados de misión son de la horda (mismo comportamiento); los de las escenas son actores.

## Voces
No hay grabaciones: subtítulos. Para añadirlas, copiar `voces/<id>.wav` en `scripts/UltimoRefugio/`; lista en `assets/voces/guion.csv`.

## Limitaciones
- Sin confirmar en juego: coordenadas salvo las que ya usaba el mod, animaciones y escenarios, modelos, sonidos del juego, conducción de la IA.
- El laboratorio no tiene interior propio en el mod: las salas son puntos del complejo.
- Disparos, sirena, helicóptero y alarma son sonidos de interfaz del juego, no efectos reales.
- La televisión es solo subtítulo. La muerte del final es animación: el jugador no muere.

## Comprobar sin jugar
`dotnet run -c Release` en `tools/CampaignSim`: recorre las 18, reanuda desde cada guardado, salta escenas y objetivos. `-- --frases <csv>` regenera la lista de voces.
- Las misiones 2, 3, 4, 14, 15, 17 y 18 empiezan solas al acabar la anterior (son continuación directa); el resto, en un activador.
- Los infectados de las misiones 2 y 3 nacen fuera de la zona azul de Strawberry (radio 35 m).
