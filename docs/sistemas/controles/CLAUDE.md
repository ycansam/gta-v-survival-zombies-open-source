# Controles

Definidos en `src/config/Controls.cs`; no usar teclas sueltas en otro sitio.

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

En menú: cruceta o flechas, aceptar y cancelar. En la mochila (rejilla): flechas o cruceta moverse, Aceptar usar, X (Espacio) tirar uno, Y (Tab) dividir un montón, LB (Q) mover o fundir (dos pulsaciones).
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
