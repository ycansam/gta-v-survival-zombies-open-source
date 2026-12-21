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

## Topes
- `MaxProps` 1000 (antes 850, +18 %): cabe la flora nueva de campo y montaña.
- `MeadowCap` 1250 (antes 1100, +14 %), `MeadowPerCell` 170 (antes 150, +13 %): más praderas cerca del jugador.
- `TreeCap` 170 sin cambio. Todo pasa por el techo del mundo (`PropBudget`, 1900): no se toca.

## Campo y montaña
`DistrictRules`: Country y Mountain tienen flora (30/40), árboles (2/3), praderas dispersas y hierba en arcenes, antes vacíos.

## Diagnóstico
`traza.txt` lista al cargar modelos: `decor: aceptados`, `decor: bioma X ...` y los nombres rechazados (no existe, no carga, medida).
- Lista negra (`src/decor/DecorBan.cs`): nunca se colocan modelos `proc_*` (procedurales del juego) ni `h4_*`/`mph4_*` (DLC de Cayo Perico). Tras añadir la vegetación nueva el juego se cerró dos veces en el hilo de dibujado (`d3d11.dll` en la pila, 22:12 con 866 objetos y 22:33 con 1878): hipótesis, sin confirmar, de que uno de esos modelos rompe el dibujado.
