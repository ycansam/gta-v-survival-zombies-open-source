# Detección y persecución: distancias

Valores en metros. Código: `src/infected/{Senses,Presence,Leash,NoiseSense,Curiosity,Horde}.cs` y `src/config/NoiseSettings.cs`. Si cambia un valor, actualizar esta tabla.

## Vista (de frente y sin obstáculos)
| Jugador | Día | Noche |
|---|---|---|
| Corriendo | 63 | 84 |
| Quieto | 45 | 60 |
| Andando | 34 | 45 |
| Agachado | 14 | 18 |
| En coche arrancado / parado | 58 / 27 | 78 / 36 |

Linterna encendida (de noche o bajo techo): ×1,5. Bajo techo sin linterna: ×0,4.

## Notan cerca sin ver
Agachado 0,8 · quieto 1 · andando 2,5 · corriendo 12 · esprintando 18 · coche arrancado 30, apagado 4.

## Correa: hasta dónde persiguen
| Jugador | Día | Noche |
|---|---|---|
| A pie | 90 | 117 |
| Coche a menos de 22 km/h | 70 | 91 |
| Coche entre 22 y 50 km/h | 50 | 65 |
| Coche a más de 50 km/h | 28 | 36 |

Persiguen a la vez 16 de día y 24 de noche. Un tiro directo siempre despierta.

## Ruido (de noche ×1,3): van a mirar el punto
| Ruido | m | Ruido | m |
|---|---|---|---|
| Silenciador | 15 | Explosión, arma pesada | 190 |
| Pistola | 70 | Grito de gritón (cada 20 s) | 65 |
| Subfusil | 85 | Claxon | 60 |
| Escopeta | 100 | Choque | 45 |
| Fusil, ametralladora | 120 | Tiroteo ajeno | 100 |
| Francotirador | 150 | Asedio al refugio | 190 |

Golpes y armas blancas no suenan.

## A quién atacan
Quien dispara (incluido el artillero de la escolta) se localiza a 70 m sin verlo, durante 5 s. Se reparten: cada 4 que ya acosan a una presa la hacen "el doble de lejana" (`Attention.cs`). Los dos militares de la escolta son presa siempre; el de la torreta va al descubierto y quien muere dentro de un vehículo se levanta a su lado.

## Subido a algo
Se apiñan debajo, arañan sin trepar (`Perch.cs`) y no te olvidan mientras estés a menos de 15 m en horizontal; agarran hasta 1,9 m de altura.
