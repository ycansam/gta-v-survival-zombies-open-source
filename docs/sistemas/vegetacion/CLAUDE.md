# Vegetación por bioma

Estado vigente del decorado vegetal (`src/decor/`). Nombres de modelo tomados de `menyooStuff/PropList.txt`; `ModelProbe` descarta en el juego los que no existan o midan mal.

## Cómo se elige
- `Biomes.At(x, y)`: bioma por celda de 100 m (`GET_NAME_OF_ZONE`, tabla en `Biomes.cs`; zonas no listadas salen de `DensitySettings.Of`; parques de `ParkZones` = Residential; zona vacía = None, sin filtro).
- `BiomeTags.For(modelo)`: en qué biomas encaja cada nombre (reglas por fragmento; sin regla, en todos).
- `DecorModels.Pick(..., biome)` reduce los válidos al bioma; si no queda ninguno, usa todos. `PropPlacer` lo llama una vez por pieza.
- `BiomeMix`: reparto de tipos (hierba/maleza/arbusto/árbol) por bioma en flora, praderas y arcenes.
- Catálogo versionado: `modelos.txt` lleva `# catalogo;<hash>`; si cambia `DecorCatalog`, se vuelve a verificar solo.

## Biomas y vegetación
| Bioma | Zonas (ejemplos) | Vegetación |
|---|---|---|
| Desert | DESRT SANDY ALAMO ARMYB HARMO | cactus, joshua, agave, mezquite, hierba y maleza seca, matas muertas |
| Forest | PALFOR CANNY CMSW | pinos, cedros, abedules, arces, robles, helechos, troncos caídos |
| Mountain | MTCHIL MTGORDO SANCHIA TATAMO | pinos, cedros, helechos, matas secas |
| Coast | BEACH DELPE PALETO PBLUFF | palmeras, cañas, eucaliptos, mangle, juncos |
| Farm | GRAPES TONGVAH NCHU | cultivos, hierba verde, olivos, vid, heno |
| Residential | parques, ROCKF DAVIS RANCHO VINE | césped, setos, macetas, palmeras, jacarandas |
| Urban | DOWNT AIRP TERMINA | poca hierba y maleza, matas secas |

## Topes y ritmo
- `MaxProps` 1200 es el tope global (praderas incluidas); sublímites `MeadowCap` 550 y `TreeCap` 170. El decorado para en `DecorCeiling` (1700 objetos del mundo, comprobado cada fotograma y sumando lo creado), bajo `PropBudget` (1900); el juego cae con ~2300.
- 2 piezas por fotograma y 0,9 ms como máximo (`CreatesPerFrame`, `BudgetMs`).
- Solo se crea lo que se dibuja: cada pieza espera hasta estar a su LOD + 30 m (hierba 100, arbustos 150, árboles y escombros 250) y se retira, de vuelta a la cola, pasado LOD + 60 m (`DecorStreamer.Hide`).
- Esperar a que no se mire (`Spawn.InFace`) o a que cargue el suelo lejano no gasta intentos.

## Causa hallada (dic. 2026)
- `interruptores.txt` del juego tenía `decorado=0` (prueba de cierres): sin decorado. El juego cerraba igual sin él.
- Con decorado, ~3/4 de la hierba se creaba más allá de su LOD (invisible) y la pradera no contaba en `MaxProps`: el techo del mundo se llenaba de piezas que no se veían y se bloqueaba lo cercano; las piezas a la vista agotaban sus intentos en 12 s y la celda quedaba vacía hasta alejarse 400 m.
- LOD largos (árboles 800 m) y 5 piezas por fotograma con el techo mirado cada 2 s: cierre al girar la cámara (llegó a 2192 objetos).
- Escenas de carretera: celdas marcadas como hechas aunque el nodo no hubiera cargado y nunca olvidadas; coches a la vista descartados tras 5 intentos. Ahora se reintentan y se olvidan al alejarse.

## Campo y montaña
`DistrictRules`: Country y Mountain tienen flora (30/40), árboles (2/3), praderas dispersas y hierba en arcenes, antes vacíos.

## Diagnóstico
`traza.txt` lista al cargar modelos: `decor: aceptados`, `decor: bioma X ...` y los nombres rechazados (no existe, no carga, medida).
- Lista negra (`src/decor/DecorBan.cs`, activa por defecto; `vetos=0` la apaga): nunca se colocan modelos `proc_*` (procedurales del juego), `h4_*`/`mph4_*` (DLC de Cayo Perico) ni `*_nxg*` (parches de maleza). Estuvo apagada por defecto hasta el 2026-12-21 y los cierres en `d3d11` seguían. Tras añadir la vegetación nueva el juego se cerró dos veces en el hilo de dibujado (`d3d11.dll` en la pila, 22:12 con 866 objetos y 22:33 con 1878): hipótesis, sin confirmar, de que uno de esos modelos rompe el dibujado.
