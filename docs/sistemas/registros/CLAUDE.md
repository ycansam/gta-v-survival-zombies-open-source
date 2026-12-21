# Registros de depuración

Carpeta `scripts/UltimoRefugio/`. Cada línea de un transporte lleva `[tag]` (6 letras): sirve para seguirlo entre `atascos.txt` y `traza.txt`.

## `atascos.txt` (eventos)
- Ciclo: `aparece`, `se retira`, `llega a`, `descargado`, `cargado, sale`, `plan nuevo`, `sin plan`, `retenido`, `frenado y retenido`, `suelta`.
- Conducción: `modo A → B · estado` en cada cambio de modo; `choque camión/remolque` (v, rumbo, modo, `obstáculo:` qué es, tamaño y por qué se trata como fijo); `obstáculo tomado por fijo desapareció/se movió` (el catálogo lo aprende como empujable); `vigilante: inmóvil 30 s`; `GIRO …`.
- Giros (`Turnaround`): `giro: empieza / plan de N maniobras / no avanza / se desvía / terminado / falla`; `giro: rejilla N libres … celdas con algo a la altura del camión`.
- Entregas y rutas: `entrega ocupada`, `ruta cruza <asentamiento>`, `colocado en destino`, `sin sitio para colocarse`.
- Escolta: `escolta insurgent: torreta…`, `escolta equipo`, `escolta: baja (...)`, `escolta: dispara sin objetivo asignado`, `escolta delantera sin plazas`.
- Muelles: `muelle rXeYcN ok`, `sin muelle rXeY: motivo`, `muelles: N firmas iguales…`.

## `traza.txt` (1 línea/s por camión con cuerpo)
Rumbo, modo, orden, v real/pedida, s, desvío lateral, fijo, movible, curva, gobernador, articulación, atasco, progreso, `RETENIDO`, `REMOLQUE-SUELTO`.

Pasan a `.antes` al superar 6 MB.

## Cierres bruscos del juego
- `ultimo-estado.txt`: estado cada 0,5 s. Si el arranque siguiente no encuentra «CIERRE LIMPIO», lo copia a `cierres.txt`.
- `ultimo-paso.bin` (`Breadcrumb`): los últimos 120 pasos (crear/borrar props, infectados y marcadores, abrir menús, fin de cada etapa) en un fichero proyectado en memoria: sobrevive a un cierre en mitad de una llamada del juego. Al arrancar tras un cierre brusco se vuelca a `cierres.txt` bajo «ULTIMOS PASOS»; el último es lo que se hacía al caer.
- Windows guarda el módulo y el desplazamiento del fallo en el Visor de eventos (Aplicación, «Application Error»).
