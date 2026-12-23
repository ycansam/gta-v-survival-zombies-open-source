# Audio, voces y subtítulos (investigación DEAD CITY)

Solo lectura, 2026-12-22. Sin pruebas en juego. NO VERIFICADO = no confirmado en código ni documentación citable.

## Audio propio
- Gemidos: `assets/sounds/zombie-1.wav` a `zombie-24.wav` (24). Licencia declarada CC0 (`README.md:38`). Autor por archivo: NO VERIFICADO.
- Música: `assets/music/*` (19 pistas mp3/flac/wav). Licencia CC0 declarada (`README.md:37`). Origen: NO VERIFICADO.
- Copia en juego `...\scripts\UltimoRefugio\`: 13 pistas en `music\` y los 24 gemidos en raíz. Faltan 6 pistas del proyecto: caravan, echoes, hope, plague, scavenger, settlement. Tres de las cuatro pistas de campamento (`settlement`, `caravan`, `hope`) no están en el juego.
- No hay carpeta de voces ni de diálogos en el proyecto ni en el juego. No existe ninguna grabación de campaña localizada.

## Reproducción actual (archivo:línea)
- `src/audio/Mixer.cs:16` `Mixer(string folder)`: carga todos los `*.wav` (`Load`, línea 42, NAudio `AudioFileReader`); salida `WaveOutEvent` 150 ms.
- `Mixer.cs:29` `Voice Play(int clip, float pitch, float left, float right)`; `:36` `Add(ISampleProvider)`; `:38` `Remove(...)`.
- `src/audio/Voice.cs:12` `Voice(float[] samples, float pitch)`: lee una muestra por fotograma y la escribe en L y R. Ignora canales y frecuencia del fichero.
- `src/audio/ZombieVoices.cs:26` `Update(IEnumerable<InfectedPed>, bool quiet)`; `:58` `Speak`; `:86` `Gains` (alcance 40 m, gritones 70 m, pared con `HAS_ENTITY_CLEAR_LOS_TO_ENTITY` en `:70`).
- `src/audio/Soundtrack.cs:31` `Soundtrack(Mixer, string folder)`; `:42` `Update(bool inCamp, bool fighting)`; `:21` `CampTracks`. Este sí convierte mono y remuestrea a 44100.
- Frases de NPC: solo subtítulos. `src/camps/ChatLines.cs:6,15,23,29,36` (listas y 6 historias); `src/camps/Chatter.cs:26` `Talk(...)` → `Screen.ShowSubtitle(line, LineMs)` en `:41`. Llamada desde `src/Survival.cs:749`.
- Patrón de subtítulo con nombre: `src/factions/town/Leader.cs:90`.

## Llamadas nativas de voz y sonido ya usadas
| Llamada | Dónde |
|---|---|
| `PLAY_PED_AMBIENT_SPEECH_NATIVE(ped, "GENERIC_HI", "SPEECH_PARAMS_STANDARD")` | `src/camps/CampLife.cs:158` (único nombre de voz del repo) |
| `STOP_CURRENT_PLAYING_AMBIENT_SPEECH`, `STOP_PED_SPEAKING`, `DISABLE_PED_PAIN_AUDIO`, `SET_PED_CAN_PLAY_AMBIENT_ANIMS` | `src/companion/dog/DogVoice.cs:11-14`, `src/infected/InfectedPed.cs:60-62`, `src/survivors/OpenSeason.cs:15` |
| `PLAY_SOUND_FRONTEND(-1, "CHECKPOINT_PERFECT", "HUD_MINI_GAME_SOUNDSET", true)` | `src/refuge/RefugePoints.cs:67` |
| `START_AUDIO_SCENE`, `STOP_AUDIO_SCENE`, `IS_AUDIO_SCENE_ACTIVE`, `SET_AUDIO_FLAG("PoliceScannerDisabled")` | `src/outbreak/Atmosphere.cs:42-44`, `:85` |

## Disponibles en SHVDN3 (no usadas)
Nombres presentes en `ScriptHookVDotNet3.dll` 3.6.0 (`C:\Users\yeray\.nuget\packages\scripthookvdotnet3\3.6.0\lib\net48\`): `PLAY_PED_AMBIENT_SPEECH_NATIVE`, `PLAY_PED_AMBIENT_SPEECH_WITH_VOICE_NATIVE`, `PLAY_PED_AMBIENT_SPEECH_WITH_VOICE`, `PLAY_SOUND_FROM_COORD`, `PLAY_SOUND_FROM_ENTITY`, `TRIGGER_MUSIC_EVENT`, `START_AUDIO_SCENE`, `PLAY_SOUND_FRONTEND`, `PLAY_PAIN`.
- El nombre confirma solo que existe el hash. Firmas, efecto y nombres de voz o de escena: NO VERIFICADO. El XML de documentación no los describe.

## Propuesta para grabaciones futuras
- Carpeta: `assets/voces/<personaje>/<escena>/` y, al arrancar, `scripts\UltimoRefugio\voces\` (añadir a la tabla de `README.md`).
- Nombre: `<personaje>_<escena>_<NNN>.wav`, p. ej. `marta_intro_010.wav`. El `NNN` coincide con el id de la línea en el guion (`docs/plan/campana/guion/CLAUDE.md`).
- Formato obligatorio: WAV mono 44100 Hz. `Voice` no convierte canales ni frecuencia; un estéreo o 22050 Hz sonaría mal (`Voice.cs:12`, `Mixer.cs:42`). Otra opción es añadir la conversión que ya hace `Soundtrack.cs:84-85`.
- Sin fichero: siempre se muestra el subtítulo; la voz solo si `File.Exists`. Nunca un sonido inventado.
- Animaciones de habla: NO VERIFICADO. Sin ellas, subtítulo y, si se confirma, `PLAY_PED_AMBIENT_SPEECH_NATIVE`.

## Limitaciones
- Ninguna línea de campaña tiene grabación. El sistema de subtítulos actual (`Screen.ShowSubtitle`, duración fija) no tiene cola ni prioridad.
- Los nombres de voz de GTA usados en el mod son solo `GENERIC_HI`. Cualquier otro nombre debe marcarse NO VERIFICADO hasta probarse en juego.
