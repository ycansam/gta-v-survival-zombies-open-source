# Ciudades de las fortalezas

Cada fortaleza tiene dentro una mini ciudad (`src/factions/town/`). La fortaleza de la Guardia (hostil, en una llanura vacía elegida por `PlazaSite`); El Aeródromo (los Libres) en Sandy Shores.

- Calle mayor desde la entrada: hamburguesas, fideos, bar, perritos, frutería, parrilla y trueque.
- Alrededor: armería, taller (chatarrería), clínica (farmacia), huerto, depósito de agua, almacén, chabolas, tiendas, hogueras y letrinas.
- Al fondo, el mando con dos escoltas: el coronel Abel Montero (la Guardia) o Rufo Cardona, el Alcalde (los Libres). Habla con E y reparte suministros cada 20 min.
- Tenderos y vecinos duermen de 21:00 a 6:00; mando y escoltas no.
- Muralla interior con portón, bastiones con vigía y parapetos; guirnaldas, chabolas de chapa y bidones ardiendo. La Guardia: sacos y luz blanca; los Libres: chatarra y luz cálida.
- Luces y fuegos los dibuja `TownLights.cs` (máximo 24 a la vez).
- Lo construido es fijo: cada sitio se apunta en `partida\ciudades.txt` y al recargar se levanta igual. Borrar ese archivo (con el mod descargado) obliga a medir de nuevo.
- Guardias en puestos fijos y vigías en lo alto de bastiones y barracones; los vecinos pasean por toda la fortaleza.
- Herir a su gente enfada al bando.

## Ajustar
- Plano y barrios: `TownPlan.cs`. Edificios: `StandBlueprints.cs`, `QuarterBlueprints.cs`, `GuardiaKit.cs`, `LibresKit.cs`.
- Cada edificio busca hueco llano sin pisar calles; si no cabe se omite, salvo el mando y los puestos, que se buscan otro por toda la fortaleza. El resultado queda en `scripts\UltimoRefugio\partida\pueblo.txt` (`bando|número|edificio|veredicto|original>final@desplazamiento`).
