# Botín

Qué se encuentra, con qué rareza y estado, y cómo se ajusta. Subtemas:

| Si vas a tocar | Lee |
|---|---|
| Muebles, interiores, búsqueda con tiempo | [contenedores](contenedores/CLAUDE.md) |
| Ropa, armas, linterna, frío y lluvia | [equipo](equipo/CLAUDE.md) |
| Zonas, topes, reposición, cadáveres, sucesos, objetos especiales | [mundo](mundo/CLAUDE.md) |

## Rareza y estado (`src/items/`)
- Seis rarezas (`Rarity.cs`): común, poco común, raro, muy raro, épico, legendario. `RarityProfile.cs` pondera cada lugar; «muy raro» es la media de raro y épico.
- Estado 1-100 (`ItemCondition.cs`) en comida, bebida y armas; montones de distinto estado no se juntan.
- Comida y agua: ≥75 alimenta todo; ≥40 el 60 %; menos, el 35 % y hace daño (`resources/Consumption.cs`). Lo caducado no se consume solo.
- Guardado de un montón: `id:cantidad:carga:accesorios[:estado]`. Copiar siempre con `ItemStack.With`.
- Lugares (`LootProfile.cs`, valores nuevos al final del enum): cada fila suma 100. Sorteo en `LootRoller.cs`, objetos por lugar en `LootPools.cs`.

## Ajustes
- `scripts/UltimoRefugio/botin.ini` (`config/LootTuning.cs`), se crea solo e Insert lo recarga. Multiplicadores: `dificultad`, `vacios`, `tiempo_busqueda`, `ruido_busqueda`, `reposicion`, `sucesos`, `peso_<rareza>`, `grupo_<grupo>`, `tiempo_<registro>`, `vacio_<mueble>`, `zona_<zona>`, `cadaveres`, `vehiculos`, `botin_sucesos`, `conjuntos`.
- Valores base en código: `config/BalanceSettings`, `SearchSettings`, `ClothingSettings`, `InteriorLootSettings`, `containers/ContainerProfile`, `items/zones/ZoneProfile`.

## Comprobación
- `dotnet run -c Release --project tools/LootSim`: tablas, proporciones, límites, guardado y no duplicación (muebles, coches, cadáveres, suelo).
- La lógica que se comprueba no depende del juego; lo que la usa sí, y solo se ve jugando.

## Limitaciones
- El motor no abre cajones ni neveras del mapa: hay aviso sobre el mueble.
- Sin culatas: el juego no tiene ese componente.
- Todos los registros usan la misma animación (`mini@repair`).
- La guantera es un compartimento lógico de la puerta del acompañante.
