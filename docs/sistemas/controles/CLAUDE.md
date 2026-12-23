# Controles

Cada acción se declara en `src/actions/KeyBindings` (nombre, tecla, mantener, repetir) y se lee por `src/config/Controls.cs`; no usar teclas sueltas en otro sitio. La tabla muestra las de serie.

- `scripts/UltimoRefugio/teclas.ini` (se crea solo; Insert recarga): `accion=Tecla` y `mando_actuar|mochila|faros|linterna|menu=Control`. Teclas repetidas, reservadas o inválidas se rechazan y se anotan.
- Mantener una tecla no repite (salvo altura de tiendas). En qué estado vale cada una: [interfaz/estados](../interfaz/estados/CLAUDE.md).
- Choques con GTA: `actions/GtaClashes` (por tecla) y `ui/KeyShield` anulan el control del juego que la comparte: cambiar de personaje (F5-F8), soltar arma/munición (F9, F10), señalar (B), faros (H), radar (Z), etc. Los de E solo con algo que actuar delante; la granada (G) solo junto a un coche. Con mando, la rueda de personajes (cruceta abajo).
- El nido y la campaña usan `ui/InteractInput` (la misma tecla de actuar).

| Acción | Teclado | Mando | En GTA además |
|---|---|---|---|
| Actuar, saquear, hablar | E | cruceta derecha (al pulsar; al soltar si hay refugio que fijar o mejorar) | contexto; bocina en coche |
| Fijar refugio | B | mantener cruceta derecha 1,5 s (aviso con barra, solo si vale) | señalar |
| Mejorar refugio | N | mantener cruceta derecha 1,5 s (dentro del refugio) | voz |
| Menú y ayuda | H | cruceta arriba | faros; móvil (anulado) |
| Mochila | I | cruceta abajo (`Controls.PadBag`, `FrontendDown`) | sin comprobar en juego |
| Guardar / cargar | F5 / F9 | solo por menú (y autoguardado cada 3 min) | — |
| Apagar el mod | F10 | — | — |
| Ajustar altura de tiendas | RePág / AvPág | — | — |
| Consola / recargar mods (ScriptHookVDotNet) | F4 / Insert | — | — |

Guardar con la cruceta izquierda se quitó: choca con la rueda de radio. Al guardar sale el indicador de la esquina (`ui/SaveIndicator`). Cargar y Nueva partida piden mantener Aceptar (barra) y Atrás cancela. Refugio con mando: el aviso con barra sale sobre el jugador solo si la acción vale (sin infectados a 30 m; dentro del refugio, mientras falten mejoras).

En menú: cruceta o flechas, aceptar y cancelar. En la mochila (rejilla): flechas o cruceta moverse, Aceptar usar, X (Espacio) tirar uno, Y (Tab) dividir un montón, LB (Q) mover o fundir (dos pulsaciones), RB (E) filtrar, RT (RePág) ordenar.
- E junto a un vehículo sin conductor: abre maletero o interior, o repara el motor (E o Atrás cancelan); en el menú de ayuda, «Hacer mío este vehículo».
- Fin: muestra los autobuses de entrada uno a uno; Mayús+Fin cambia entre autobús que se cruza y paso entre dos.
- L (cruceta derecha en vehículo): faros en ciclo apagadas → cortas → largas. Alumbran aunque el coche esté destrozado.
- Linterna: se compra en los puestos de armas y trueque; alumbra al llevarla en la mano.
- K: modo inmortal sí/no (de serie sí; se recuerda en `inmortal.txt`).
- U: modo depuración (mapa y resumen; de serie no, `depurar.txt`).
- O: repara el vehículo en el que vas o el que tienes al lado y le llena el depósito.
- J: cambia el filtro de la noche a la intemperie (6 opciones, de serie la 5, interior sin luces; se recuerda en `noche.txt`).
- E junto a un camión parado en su destino: comerciar con el conductor.
- . (punto): depuración, cicla el aspecto del perro compañero (se recuerda en `perro.txt`).
