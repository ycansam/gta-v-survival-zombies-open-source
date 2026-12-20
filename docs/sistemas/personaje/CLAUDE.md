# Personaje y menú

- El creador se abre en partida nueva o desde el menú; se puede seguir con el personaje de la historia.
- El aspecto propio usa los modelos `mp_m_freemode_01` / `mp_f_freemode_01` y se guarda en la partida.
- Morir de verdad con esos modelos puede colgar el juego: tienen un colchón de salud y al agotarlo se carga la partida (`src/character/Wardrobe.cs`).
- En misiones, al apagar y al recargar se vuelve al personaje de la historia.
- Menú (H o cruceta arriba): controles, guardar, cargar, personaje y nueva partida (la anterior queda en `.old`). El móvil del juego queda desactivado.
- Hipótesis: combinaciones de ropa del creador y que ningún golpe atraviese el colchón.
