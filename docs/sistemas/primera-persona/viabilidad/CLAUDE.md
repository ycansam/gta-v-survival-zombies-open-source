# Viabilidad

No hay natives de FOV, sensibilidad, posición ni recorte de la cámara en primera persona (revisado en la base alloc8or/gta5-nativedb-data el 2026-12-23).

## Completo (juego o mod)
| Punto | Quién lo hace |
|---|---|
| Altura de ojos, postura, colisión, interiores, escaleras, trepar, puertas | Juego |
| Cuerpo, brazos, piernas, ropa, guantes, chaleco; mochila como objeto | Juego y `BackpackMount` |
| Miras, visores, recarga, desenfundado, retroceso, accesorios | Juego |
| Pasos por superficie, armas, puertas, cristales, ambiente | Juego |
| Cabeceo vertical y respiración de cámara, pulso por arma | Mod |
| Forma de andar por herida, carga y cansancio | Mod |
| Gestos de usar y recoger; registrar y reparar ya existían | Mod |
| Vehículos: vibración e inclinación por clase | Mod |
| Linterna de cabeza, mano o pecho, tono, potencia, sombra | Mod |
| Respiración, latido y roce; opciones guardadas y perfiles | Mod |

## Con alternativa
| Pedido | Alternativa y motivo |
|---|---|
| FOV | Ajustes del juego > Cámara; por script no hay native |
| Sensibilidad horizontal y vertical | Ajustes del juego |
| Posición de arma, manos y cámara por vehículo | La del juego; cambiarla exige editar metadatos en los archivos del juego |
| Sway y retroceso «sin cambiar la precisión» | Con miras no se añade nada. Desde la cadera las sacudidas pueden desviar algo; se ponen a 0 |
| Gestos propios | Animaciones del juego, aproximadas (curarse usa la de ponerse una camisa) |
| Clipping de ropa o mochila | Lo decide el modelo; no se corrige por script |

## Imposible o sin base
| Pedido | Motivo |
|---|---|
| Balanceo lateral, cabeceo horizontal e inclinación de lado | La cámara nativa no gira de lado y mover el rumbo giraría al personaje |
| Tumbarse | GTA V no tiene esa postura para el jugador |
| Animación de inspeccionar arma | Faltan animaciones propias |
| Fracturas, sangrado, infección, estrés | El mod no tiene esos sistemas |
| Sincronización entre jugadores | Solo modo historia |
