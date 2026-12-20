# Música y sonidos

- Juego: `scripts\UltimoRefugio\music\`; copia del proyecto: `assets\music\`. Código: `src/audio/Soundtrack.cs`.
- En campamentos: `settlement`, `caravan`, `hope`, `gather`. El resto de la carpeta suena fuera, con silencios de 1 a 3 min.
- Se puede borrar o añadir pistas y recargar (F4 → `Reload()`). No copiar `assets\music` al juego sin avisar: devolvería las borradas.
- Volumen de los gemidos según distancia: se oyen hasta 40 m (gritones 70) y apagados tras una pared (`ZombieVoices.cs`).
- Las personas no sueltan frases ni quejidos del juego (`src/survivors/OpenSeason.cs`).
- Gemidos: `zombie-1.wav` a `zombie-24.wav` en `scripts\UltimoRefugio\` (`src/audio/Mixer.cs`).
