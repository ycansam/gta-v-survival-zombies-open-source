# Investigación: escenas y cinemáticas (estado actual del código)

Solo lectura. Rutas relativas a `src/`. "YA" = usado en el proyecto; "NO VERIFICADO" = conocimiento general, probar antes.

## Cámaras
- `character/Creator.cs:84` `World.CreateCamera(at, Vector3.Zero, 45f)`; `:70` y `:88` `Function.Call(Hash.RENDER_SCRIPT_CAMS, ...)` (activar/desactivar con transición 500 ms).
- `character/Creator.cs:87` `_camera.PointAt(...)`; `:74-75` `IsInvincible`/`IsPositionFrozen` al cerrar.
- Único uso de cámara scripted. No hay `CREATE_CAM` directo.

## Fundidos
- `Screen.FadeOut(ms)` / `Screen.FadeIn(ms)`: `Respawn.cs:27`, `Survival.cs:356`, `camps/Rest.cs:47,68`, `enterables/EnterableTransit.cs:30-61`, `interiors/Entrances.cs:62-122`, `outbreak/LoadingGate.cs:32,70`, `startup/BootCover.cs:21-45`, `SurvivalScript.cs:85`.
- Estado: `Screen.IsFadedOut`, `IsFadingOut`, `IsFadingIn` (`Survival.cs:453,470,460`; `camps/Rest.cs:57` espera a `IsFadedOut` antes de actuar: patrón reutilizable).

## Animaciones (YA usadas)
- `REQUEST_ANIM_DICT` + `HAS_ANIM_DICT_LOADED` + `TASK_PLAY_ANIM(ped, dict, clip, 4f, -4f, ms, flags, 0f, false,false,false)`:
  - `companion/dog/DogClips.cs:9-23` (envoltorio: `Request`, `Loaded`, `Exists`, `Playing`, `Length`, `Play`).
  - `companion/dog/DogAttack.cs:15,67,99`: `creatures@rottweiler@melee@streamed_core@`, `creatures@rottweiler@melee@streamed_taunts@` (clips `taunt_01/02`).
  - `companion/dog/DogSeat.cs:22`: `creatures@rottweiler@in_vehicle@`.
  - `camps/Bedding.cs:50-70`: `Lying()`, `Lay()` con `TASK_PLAY_ANIM_ADVANCED` (13 args) y fallback escenario.
  - `convoys/Freight.cs:13,82-85`: `amb@world_human_picnic@male@base`, clip `base`.
  - `infected/ZombieLook.cs:15-41`: `Claws`, `Swipes` (ataque zombi; clips `heavy_punch_*`, `short_0_punch`, `walking_punch`).
  - `infected/HitReaction.cs:12,22-53`: `melee@unarmed@streamed_core` (`non_melee_damage_front`, `hit_heavy_punch_a/b`), `reaction@shove`.
  - `vehicles/upgrades/ArmorWork.cs:36-50`, `vehicles/workshop/EngineRepair.cs:68-115`: animaciones de taller.
- Movimiento zombi: `SET_PED_MOVEMENT_CLIPSET` con `clipset@anim@ingame@move_m@zombie@core` (`config/InfectedSettings.cs:18`), cara `facials@u_m_y_zombie_01@base` (`:19`).

## Escenarios (YA usados)
- `TASK_START_SCENARIO_IN_PLACE(ped, nombre, 0, true)`: `camps/CampLife.cs:112,146`, `camps/Attendants.cs:113`, `people/NamedSurvivors.cs:123`, `refuge/RefugeServices.cs:114` (`WORLD_HUMAN_CLIPBOARD`), `convoys/GuardDuty.cs:172` (`WORLD_HUMAN_BINOCULARS`).
- `TASK_START_SCENARIO_AT_POSITION` (`camps/Bedding.cs:68`, `WORLD_HUMAN_SUNBATHE_BACK`).
- Perro: `companion/dog/DogRefuge.cs:20,141`: `WORLD_DOG_SITTING_ROTTWEILER` (tumbado/sentado en refugio).

## Caída y muerte (YA usado)
- `infected/Knockdown.cs:19`: `SET_PED_TO_RAGDOLL(victim, DownMs, DownMs+1000, 0, false,false,false)`. No hay clip de caída propio.
- `Respawn.cs:27` (fundido 900 ms al morir); `SurvivalScript.cs:125`: `_revived`, `CanControlCharacter`.

## Invencibilidad y control (YA usados)
- `player.IsInvincible`: `SurvivalScript.cs:170` (ocupado = menú/modal/gracia/inmortalidad), `character/Creator.cs:41,74`, `companion/dog/DogSafety.cs:37`.
- `IsPositionFrozen`: `character/Creator.cs:75,82`, `interiors/Entrances.cs:93,104`, `enterables/EnterableTransit.cs:35-150`, `outbreak/LoadingFreeze.cs:30-64`.
- `SET_PLAYER_INVINCIBLE` (`LoadingFreeze.cs:30,64`), `PAUSE_CLOCK` (`:29,62`).
- Bloqueo de entrada: `ui/InputFocus.cs:37-40` `BlockGame()` → `DISABLE_ALL_CONTROL_ACTIONS(0)` (solo si `Enabled`; lo llama quien tiene el foco cada fotograma).
- Modal: `ui/UiModal.cs:13-19` (`Register(Func<bool>)`, `Active`); `Survival.cs:453` no actúa con modal abierto.
- Congelar mundo durante carga: `outbreak/LoadingFreeze.cs` (ped y horda, `Reach` 450 m).

## Pantallas y texto
- `menu/FrameOverlay.cs:11-37`: `Script` con `Tick`; `Show(Action)` / `Hide()` (internal); reporta errores a `UltimoRefugio/error.txt`. Pinta en script propio para evitar parpadeo.
- `menu/LoadingOverlay.cs:9-31`: `Show(progress, zombies)` / `Hide()`, pinta `LoadingScreen` en su Tick.
- `ui/UiKit.cs:70-83` `Text(text, x, y, scale, color, alignment, bold)`: envuelve `TextElement` (try/catch de `InvalidOperationException`). Otros: `Panel` (:86), `Box` (:98), `Bar` (:130), `Hint` (:115), `Sprite` (:45), `Rect` (:41), `Layer` (:36).
- `ui/ControlsStrip.cs:41`, `ui/SaveIndicator.cs:16`, `ui/KeyCap.cs:42`.

## Lista para la campaña (NO VERIFICADO salvo marca)
- Falta: cámara propia fuera del creador y controlador de escena; diccionarios de doméstica, TV, abrazo y despertar no existen en el código.
- Mujer tareas domésticas: escenario `WORLD_HUMAN_...` de limpieza (NO VERIFICADO); usar `TASK_START_SCENARIO_IN_PLACE` como en `CampLife.cs`.
- Perro tumbado: `WORLD_DOG_SITTING_ROTTWEILER` YA; `creatures@rottweiler@...` tumbado (NO VERIFICADO).
- Perro ladrando: `creatures@rottweiler@amb@world_dog_barking@idle_a` (NO VERIFICADO).
- Ver la tele: escenario `WORLD_HUMAN_...` sentado o `amb@...` de sofá (NO VERIFICADO).
- Caer inconsciente: `SET_PED_TO_RAGDOLL` YA (`Knockdown.cs:19`).
- Despertar: `get_up@...` (NO VERIFICADO).
- Ataque zombi: `melee@unarmed@streamed_core` / `creatures@...` YA (`ZombieLook.cs`, `HitReaction.cs`).
- Abrazo de pareja: `mp_ped_interaction` (NO VERIFICADO).
- Muerte: ragdoll YA; clip de muerte propio NO VERIFICADO.
