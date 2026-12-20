# Muelles de carga

Cada extremo de ruta de los transportes tiene muelles: una parada orientada donde el camión entra y sale de frente, sin giros ni teleport. Estado: **solo el paso 1 (generar, validar y guardar)**; la conducción aún no los usa.

## Datos
- `partida/muelles.json` (con `seed`): un muelle principal por sitio (`DockSites`: asentamiento = cortes base/campamento/fortaleza/refugio(s) a <100 m; un extremo de ruta cuelga del sitio a <120 m, o es una `paradaNeM`). Cada sitio guarda hasta 4 candidatos (`<sitio>cN`, campo `sitio`); solo el primero libre (`Dock.Principal`) se decora, lleva guardias, luz e icono. Un muelle más cerca de otro sitio se invalida («ajeno»). Un muelles.json sin `sitio` se regenera. Campos: parada `x,y,z`, `rumbo`, aproximación `ax,ay` (70 m antes), salida `ox,oy` (60 m después), `llegada`/`salida` (m), `estado` ok|invalido, `motivo`, `firma`.
- Huella: de −55 a +65 m del centro, ±4 m, más un círculo de 9 m para los puestos de guardia (`DockGeometry`).

## Código (`src/convoys/docks/`)
- `DockFinder`: tramos rectos sin cruces ni autopista hasta 70 m fuera del corte del asentamiento del extremo (radio+10; relajado: tramo de 30 m y hasta 190 m, sin exigir evitar giros en U); los más lejos se descartan y se rebuscan; llegada y salida por el grafo sin giro en U (contra el sentido del muelle ×400).
- `DockRules`: la huella debe estar libre de cortes (r+10 m), decorado (radio del catálogo) y coches aparcados (3 m). Siempre los cuatro conjuntos.
- `DockSignature`: hash FNV-1a de lo que rodea al muelle; si cambia, se revalida. `DockBook` lo comprueba cada 60 s si cambian `ObjectCatalog.Version`, `Blockades.Version` o el número de piezas.

## Pasos pendientes
2. El planner lleva al muelle. 3. Aproximación y parada exacta (quitar Positioning y teleport). 4. Salida recta. 5. Muelle bloqueado en vivo: otro muelle, retrasar o esperar; nunca teleport.

## Verificar (`atascos.txt`)
Líneas `muelle rXeYcN ok …` por muelle, `sin muelle rXeY: …` con el motivo, `muelles: N firmas iguales, M revalidados …`.
- Decorado fijo (`DockLayout`, `DockPost`): siempre la misma fórmula sobre el muelle (along −40..+6,5, a >5 m del eje): 14 conos sueltos con física (sin filas, sin apilar; vuelven a su sitio lejos de la vista), 2 vallas de parada, aviso, sacos, 2 luces; `omitidas` en `muelles.json` (lo que no cabe se omite, firma `l|versión`). 2 guardias (4 de noche) en puestos fijos (a 7,5 m), repuestos a los 90 s lejos y sin verse. Aparece a <220 m (máx. 3 muelles).
- Mapa: `DockBlips` pone un icono pequeño (garaje, amarillo, 1,0) por muelle válido.
- Guía por defecto: cada muelle de ruta guarda `entrada` y `salida_ruta` (220 m de la llegada y la salida validadas). `Planner` abre el plan con ella y sigue recto hasta la parada (y de la parada al punto de salida); de ahí el camión calcula su ruta. Un muelle sin guía se regenera.
- El vehículo militar (y el delantero de noche) no colisiona con el camión ni el remolque (`Escort.PassThrough`).
- La entrada gira por un arco de ~24 m en el punto de aproximación (`Planner.Round`) y las curvas se toman a √(4,5·radio) m/s, mínimo 5.
- Rutas (`RouteFinder`): A* por enlace con castigo de giros (>55°: 80 m + 2,5 m/°; 90° ≈ 170 m, media vuelta ≈ 390 m), para preferir un rodeo recto a un atajo con varios giros.
