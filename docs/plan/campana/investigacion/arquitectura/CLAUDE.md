# Arquitectura para la campaña (investigación, solo lectura)

Rutas relativas a `src/`. Líneas verificadas al leer el código.

## 1. Composición y ciclo (`Survival.cs`, clase `Survival` línea 29)
- Ctor `Survival(SaveFile save, string soundFolder)` :159. Crea todos los sistemas; `_people = new NamedSurvivors` :239, `_talk = new Conversation` :240, `_creator = new Creator` :257.
- `Start(Ped player, bool resume, bool afterDeath=false)` :312: lee `_save.Read()`, aplica `WorldVersion=3` (:31; si cambia, reparte mundo de nuevo), carga cada sistema con `SaveFile.List/Number`, `Restore`, y `Mark()`. Semilla nueva: `Persist()` :396.
- `Update(Ped)` :487: `_creator.Update()` :492, `_talk.Update()` :499, autoguardado por `_nextAutosave`. Fin de carga con `_chooseLook` abre el creador: :555-558 llama `Customize()`.
- `Stop(Ped, bool undress)` :1013 captura y persiste; `Discard(bool undress)` :1040 retira todo sin escribir; `Downed` :401; `Creating` :404; `Talking` :414; `OtherPanelOpen` :417; `ModalOpen` :421; `UiBlocked` :424 (= `LoadingGate.Loading`).
- `SurvivalScript.cs` (`SurvivalScript : Script`, ctor :37, `Run()` :90, `OnKeyDown` :220): ciclo por `Tick`, `Reload()` :275 (descarta y relee), `NewGame()` :287 (`Slots.Create()` + `Activate`). Fallo: `Fail()` :76 escribe `UltimoRefugio/error.txt` y para sin guardar.

## 2. Arranque y Nueva partida
- `startup/StartupFlow.cs`: `Update()` :33 muestra `MainMenu` (`MainMenu.cs:14`, `MainChoice` :11: Continue, Load, New, Exit). Continue/Load/New llaman `Slots.Activate(_menu.Slot)`; `Resume = choice != New` :48.
- `startup/BootCover.cs:15 Hold()`, `:34 Release(bool fade)`. `SessionMarker.FirstRun` (`startup/SessionMarker.cs:11`).
- Nueva partida: `Survival.Start` sin clave `look` ⇒ `_chooseLook` :349; el creador se abre al cargar (:555). `Look.Serialize()` = "historia" o valores; `Look.Load` :29; `Wardrobe.Wear(Look)` `character/Wardrobe.cs:31`.
- `character/Creator.cs:27 Open(Look)`, `:37 Update()`, `:65 Close()`. Sin visto bueno, `Customize()` (Survival.cs:406) vuelve a abrirlo.

## 3. Guardado (`save/`)
- Ruta: `scripts/UltimoRefugio/guardados/slotN.save` (`save/SaveSlots.cs:21`); activa en `activo.txt`; mundo vivo en `partida/` con dueño `mundo.txt`. `MaxSlots=24` :15.
- Formato: líneas `clave=valor` (`save/SaveFile.cs`). `Read()` :20 (última clave gana). `Write(...)` :25 escribe `.tmp` y sustituye (`File.Replace` con `.bak`).
- Helpers: `Number` :46, `List` :49 (separador `,`), `Point` :52 (`x;y;z`).
- Escritura: `Survival.Persist()` :1161 concatena líneas de cada sistema (`_talk.SaveLine`, `_people.SaveLine`, etc.) y `_storage.SaveLines`, `_enterables.SaveLines`.
- Para una sección nueva: añadir `"campana=" + ...` en `Persist()` :1161 y leer con `SaveFile.List/Number(data, "campana", 0)` en `Start()` (:312-396). Cambio de formato ⇒ subir `WorldVersion` o usar clave nueva sin borrar la antigua.
- Migración de slots: `SaveSlots.Migrate()` :118 (una vez, `migrado.txt`).

## 4. Encargos y misiones existentes
- `people/Cast.cs:11 Core` y `people/CampCast.cs:10`: personajes con `Person` (`people/Person.cs:21-33`: Name, Role, Model, Weapon, Home, Greeting, About, Rumors, Favor, Friend) y `Favor` (`Person.cs:9-18`: Ask, Wants, Amount, Thanks, Gives, GiftAmount, Weapon, Morale).
- `people/Conversation.cs`: `Open(Person, Ped)` :38; `Update()` :50 (panel con 4 filas: ¿Quién eres?, rumores, encargo, Adiós; `DISABLE_ALL_CONTROL_ACTIONS`); `Deal(bool)` :87 (descuenta, da recompensa y `_done.Add`); `Wrap` :127 (62 caracteres).
- `people/NamedSurvivors.cs`: `Mark()` :72 (blip `BlipSprite.Friend` blanco por persona), `Update(Ped)` :85 (aparece cerca de `Home` con `OutpostSettings.PeopleRadius`), `InReach` :104 (`TalkRadius=2.8f`), `SaveLine` :36 y `Restore` :48 (`people=nombre|x;y;z|salud`).
- `Survival.Interact(Ped)` :734: prioridad `_people.InReach` ⇒ `_talk.Open`.
- `events/`: `Encounters.cs:18` (aparición de grupos), `Encounter.cs:12` (grupo con vehículo), `Emergencies.cs:15` (socorro y asaltos).
- `config/MissionScripts.cs`: `Terminate` :10 (lista de scripts originales), `Never` :69 (protegidos), `BlipSprites` :78, `IsProtected` :86.
- `outbreak/MissionLock.cs` (clase :15): `Update(Ped)` :24; cada 3 s `TerminateScripts` :53 con `TERMINATE_ALL_SCRIPTS_WITH_THIS_NAME`, `SET_RANDOM_EVENT_FLAG false` :34, `HideBlips` :71. Cada 250 ms `FreeMovement` :85. Se apaga con `activas=1` en `scripts/UltimoRefugio/misiones.txt` (`Enabled()` :41). Se omite con sesión de red (:26).

## 5. Blips, marcadores, avisos, árbitro
- Blips: `World.CreateBlip(pos)` (`NamedSurvivors.cs:76`), `ped.AddBlip()` (`events/BanditBlips.cs:24`), `Function.Call(Hash.ADD_BLIP_FOR_RADIUS, ...)` (`diagnostics/DebugZones.cs:40`). Nombre con `blip.Name`.
- Aviso de acción: `ui/WorldPrompt.cs:16 Show(text, Vector3 at, float? progress, string keyLabel)`; token `~INPUT_CONTEXT~`; con progress = "Mantener".
- Avisos de texto: `GTA.UI.Notification.Show(text)` (`Survival.cs:397`); subtítulo `Screen.ShowSubtitle(text, ms)` (:706).
- `ui/InteractionArbiter.cs`: prioridades `Service=90, Loot=80, Door=70, Vehicle=60, RefugePoint=40, Rest=20` (:14). `Claim(id, prio, dist)` :32; `Frame()` :41 (histéresis 300 ms); `Allows(id)` :29; interruptor `un_accionable` :23.
- `ui/UiModal.cs`: `Register(Func<bool>)` :19 (el script registra `_menu.IsOpen || _survival.ModalOpen`, SurvivalScript.cs:48); `Active` :25 (6 fotogramas tras cerrar); `Block()` :34.
- `Survival.ShowPrompt` :1168 y `Interact` usan el árbitro con `InteractId = "interactuar"` (Survival.cs:1201).

## Restricciones detectadas
- Misiones originales: sus scripts se terminan y `SET_MISSION_FLAG` se pone a false (MissionLock :68). Una misión propia con `GET_MISSION_FLAG` activo ⇒ `SurvivalScript.Run` :104 para el mod.
- `Survival.Discard` :1047 dice que las misiones necesitan el personaje de la historia (sin ropa del creador).
- Listas de `MissionScripts` sin verificar en juego (comentario :5).
