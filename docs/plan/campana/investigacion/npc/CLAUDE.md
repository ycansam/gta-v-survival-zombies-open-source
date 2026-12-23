# Investigación NPC y horda (solo lectura)

Rutas relativas a `src/`. Estado: investigación, sin cambios de código ni pruebas en juego.

## 1. Infectados a demanda y retirada
- `infected/Horde.cs:59` `Add(Ped, InfectedKind kind = null, bool? dormant = null)`: ignora nulos y duplicados por Handle.
- Cuerpo: `infected/population/Bodies.cs:45` `Make(Sleeper)` usa `World.CreatePed`. Para un evento: `World.CreatePed(model, at)` + `spawning/Pools.cs:41` `AddPed()` + `Horde.Add`. Patrón real: `events/Nest.cs:180` `Birth`.
- Cupo: `Pools.HordeRoom` (Pools.cs:36), `Horde.Active` (Horde.cs:54).
- Retirar: `Horde.Clear()` (Horde.cs:256, solo al descartar partida, Survival.cs:1058); uno a uno `InfectedPed.Delete()` (infected/InfectedPed.cs:310); `Horde.StowFarthest` (Horde.cs:278) lo guarda en el censo.
- `Population.Embody` (population/Population.cs:131) solo mueve apuntes del censo; un evento no pasa por ahí.

## 2. Zonas sin infectados
- `config/SafeZones.cs:14` `Contains(point, margin)`: refugio asignado (`Home`, radio `SurvivalSettings.RefugeRadius` = 40 m), fortalezas no Army (radio 60 × 1,3), outposts (`SafeZones.Radius`, :34: 52 m civil; 35/45/65 m militar; campamento de refugiados a `OutpostSettings.RefugeesDistance`, zona de 42 m).
- `SafeZones.Home` se fija en `Survival.cs:535` con `_refuge.Position`. No es la casa de Franklin.
- Consultan `SafeZones`: `Bodies.cs` TryFind (:27), `HordeSpawner.cs:22-23`, `Horde.cs:92`, `Companion/dog/DogTargets.cs` Pick.
- Zona azul: NO existe en Strawberry ni en Vinewood Hills. La única definición es `config/DensitySettings.cs` `EmptySpots` (:63-68): tres cimas (Chiliad 450,5600 r140; Gordo 2870,5920 r110; Josiah -1170,4430 r120). `InEmptySpot` (:70) solo lo usa `outbreak/Zones.cs:29`, y solo fuera de carretera con densidad Country o Mountain.
- Strawberry (STRAW) y Vinewood (VINE, DTVINE, WVINE) son `Density.Center`, cupo 90: tienen infectados.
- Casa de Franklin: `enterables/EnterableTable.cs:50` (-14, -1440, 31.1) y :52 (7,4, 537,6, 176). Coords de garaje en `vehicles/personal/FranklinCarRemover.cs:18-19`. No están en SafeZones y no hay outpost a menos de 500 m.

## 3. Aliados que siguen al jugador
- `survivors/Companions.cs:41` `Recruit(player, survivor)`; `Follow` (:115): IsPersistent, grupo `Factions.Survivors`, `SET_PED_AS_GROUP_MEMBER` (:127), `Tactics.Lively`.
- `Restore` (:29) recrea con `World.CreateRandomPed`. Para un aliado de guion: `camps/CampPeople.cs:43` `Create(name, at, essential)`.
- Salida: `Dismiss` (:63), `Clear` (:107). Límite: `SurvivalSettings.MaxCompanions` (:26). Alta en comunidad: `survivors/Community.cs:36` `Join`.
- Se restauran en `Survival.cs` (bloque 616-624).

## 4. Perro compañero (`companion/dog/`)
- Sin desbloqueo: está desde el inicio. El aspecto se elige en `character/Creator.cs:53-55`.
- Activación: `Survival.cs:621` `if (!warming && Switches.On("perro")) _dog.Update(player)`. `Switches.On` devuelve true por defecto (`diagnostics/Switches.cs:44`).
- Aparición: `DogCompanion.Update` (DogCompanion.cs:63) → `DogSpawner.Ensure` (DogSpawner.cs:29) → `EnsureAt` (:32): crea `a_c_rottweiler` (`DogIdentity.IsRottweiler`), fija `DogIdentity.Handle` y aplica `DogSafety.Apply`.
- Sigue: `DogTether.Evaluate` (teletransporte o correr), `DogOrders.Apply`, `DogBrain.Decide`. Coche: `DogRide`, y `DogSpawner.Hide` (:55).
- Guardado: `DogHome.SaveLine` = `perro=<0|1>;aspecto` (DogHome.cs:18), `Load` (:20); se incluye en `Survival.cs:1163`. Mandar al refugio: `DogRefuge.Send` (:47); llamar: `Call` (:89).
- Ocultar hasta una misión: no llamar `_dog.Update` (Survival.cs:621) y llamar `_dog.Clear()` (DogCompanion.cs:131). Alternativa: `DogSpawner.Hide()`. Borrado: `DogSpawner.Delete` (:114).

## 5. ¿Los infectados atacan al perro?
- No. `infected/Senses.cs:75` excluye al perro de los candidatos. `survivors/OpenSeason.cs:26` también. `DogSafety.Apply` (DogSafety.cs:37-43) lo deja invencible y no apuntable.
- Relaciones del perro (`DogSafety.cs:10-22`, :57-71): PLAYER nivel 0; UR_INFECTADOS, UR_SUPERVIVIENTES, UR_HOSTILES, UR_BANDIDOS, UR_ESCOLTA, UR_BANDO0/1 y grupos del juego, nivel 1. Los niveles siguen el enum de GTA (0 compañero, 1 respeto, 5 odio); no comprobado en juego.
- El perro sí ataca: `DogTargets.Pick` lee `Horde.Members` (alcance 18 m; jugador 25 m). `DogAttack.cs:113` exige rottweiler.

## 6. Grupos de relación (`survivors/Factions.cs`)
- UR_INFECTADOS: odio con jugador, supervivientes, hostiles, bandidos. Neutral o odio según `Truce` (:36-46).
- UR_SUPERVIVIENTES: respeto con jugador. UR_HOSTILES: odio con jugador. UR_BANDIDOS: odio con jugador, supervivientes y escolta. UR_ESCOLTA: respeto con jugador y supervivientes. UR_BANDO0/1: rivales.
- Acceso: `Factions.Hostiles`, `Bandits`, `Survivors`, `Escort`, `Rival(side)` (:17-33).

## 7. Hostiles humanos armados reutilizables
- `factions/Garrison.cs:39` `Recruit(point, group, armed)`: modelos y armas según `_home.Army`. Armado: `Arsenal.Give(ped, arma, 600, true)`, armadura 100, combate 46, `Tactics.Lively`, visión 90 m. El grupo lo pasa quien llama.
- `camps/CampGuards.cs:28` `Update(camps, group)`; `Clear` (:36).
- `events/bandits/BanditSpawner.cs:37` `Create(...)` devuelve `Encounter` (`events/Encounter.cs:20` ctor, :43 `IsOver`, :47 `Update`). Rarezas y modelos en `config/BanditSettings.cs` (:36-76).
- `people/MilitaryCast.cs:8` `All()`: personajes militares.

## Limitaciones
- Niveles de relación inferidos del enum de GTA, no verificados en juego.
- Coordenadas de Franklin aproximadas (vienen del código).
- No se compiló ni se ejecutó nada.
