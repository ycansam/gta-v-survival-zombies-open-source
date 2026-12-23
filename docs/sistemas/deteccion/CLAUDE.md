# Detección y persecución: distancias

Valores en metros. Código: `src/infected/{Senses,Presence,Leash,NoiseSense,Curiosity,Horde,ZombieBlips}.cs` y `src/config/NoiseSettings.cs`. Si cambia un valor, actualizar esta tabla.

## Vista (de frente y sin obstáculos)
Base 32 m de día y 43 de noche (`Senses.cs`), por el factor de postura (`Presence.SightFactor`).
| Jugador | Día | Noche |
|---|---|---|
| Corriendo | 45 | 60 |
| Quieto | 32 | 43 |
| Andando | 24 | 32 |
| Agachado | 10 | 13 |
| En coche arrancado / parado | 42 / 19 | 56 / 26 |

Linterna encendida (de noche o bajo techo): ×1,5. Bajo techo sin linterna: ×0,4.

## Notan cerca sin ver
Parado a pie 0 (ni ruido ni círculo amarillo) · agachado 1 · andando 2,2 · corriendo 8 · esprintando 14 · coche arrancado 10 + 3,75 por m/s (máx. 125), apagado 0 (`Presence.StepRadius`; es ruido continuo).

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
| Silenciador | 0 | Explosión / arma pesada | 384 / 169 |
| Pistola | 69 | Grito de gritón (cada 20 s) | 48 |
| Subfusil | 84 | Claxon | 72 |
| Escopeta | 100 | Nido ardiendo | 170 |
| Fusil, ametralladora | 121 | Tiroteo ajeno | 120 |
| Francotirador | 158 | Asedio al refugio | 228 |

Sin ruido: golpes (al aire o acertando), choques, registrar, cajas de suministros y romper huevos.

Un ruido llega a todo su alcance durante los 3 s que dura (sin encogerse) y, mientras suena, los infectados lejanos dejan de pensar a ratos para poder oírlo; el oído de todos está siempre activo.

**Ruido fuerte** (del jugador y de 22 m o más: disparo, claxon, explosión, coche): quien lo oye sin tener línea de vista va al origen con prisa por la malla de navegación, con error de 1,5 m. Mientras sigan llegando ruidos de ese origen renueva el destino (si se movió más de 6 m) y no se rinde; espera hasta 45 s (30 s los ruidos suaves). Al llegar y verte, la persecución es la normal, con el mismo tope de perseguidores. Los ruidos suaves (andar) siguen con error de hasta 3,5 m.

**Llamada de grupo** (`Horde.Call`, `NoiseSettings.PackCall`): quien golpea a su presa (a menos de 6 m del jugador, de su coche o de un superviviente; el coche a menos de 25 km/h) emite cada 700 ms un ruido de 45 m, urgente, con tope de 6 emisiones por segundo y solo si está a menos de 120 m del jugador. No es ruido del jugador: no cuenta en el radar amarillo ni en `Reach`, no se funde con otros ruidos y ocupa como mucho 6 de las 12 plazas. Quien lo oye y no tiene presa va con prisa al atacante más cercano (el ruido más próximo), sin comprobar que vea al jugador. Primera llamada tras 6 s de silencio: `Breadcrumb "infectado: llamada de grupo"`.

## Interiores (`src/infected/Acoustics.cs`)
Lo que suena dentro de un interior del juego solo lo oyen quienes están en ese mismo interior: disparos, golpes, pasos, gritos, llamadas de grupo y el «notar sin ver». Lo de la calle se oye también dentro. La vista no cambia. Bajo techo no se dibuja el círculo amarillo. Los sitios hechos con objetos (mapas de Menyoo) no son interiores para el juego y no retienen el ruido. Sin probar en juego.

## A quién atacan
Quien dispara (incluido el artillero de la escolta) se localiza a 70 m sin verlo, durante 5 s. Se reparten: cada 4 que ya acosan a una presa la hacen "el doble de lejana" (`Attention.cs`). Los dos militares de la escolta son presa siempre; el de la torreta va al descubierto y quien muere dentro de un vehículo se levanta a su lado.

## Subido a algo
Se apiñan debajo, arañan sin trepar (`Perch.cs`) y no te olvidan mientras estés a menos de 15 m en horizontal; agarran hasta 1,9 m de altura.

## Qué enseña el minimapa
Solo dos círculos, sin animación (`NoiseRadar.cs`): rojo, hasta dónde te ven (`Senses.SightRange`; nada en coche apagado con cristales sanos); amarillo, ruido (un ruido suelto se mantiene 1 s). La correa no se dibuja. Puntos de infectados (`ZombieBlips.cs`, escala 0,6): todos hasta 450 m, también los dormidos sin cuerpo del censo (punto por coordenada, gris), para que nadie aparezca de golpe. Al tomar cuerpo, su punto de censo se borra y pasa al del personaje en el mismo ciclo (250 ms). Tope de 350 puntos: primero los con cuerpo, luego los más cercanos.
