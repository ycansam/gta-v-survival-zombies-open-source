using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using UltimoRefugio.Config;
using UltimoRefugio.Spawning;

namespace UltimoRefugio.Convoys
{
    /// <summary>
    /// El muelle a la vista, siempre igual (DockLayout sobre el muelle guardado): conos, puerta de parada, aviso, sacos y luces
    /// fuera del paso del camión, y dos militares de guardia en sus puestos fijos. Solo existe cerca del jugador.
    /// </summary>
    internal sealed class DockPost
    {
        private const float ShowAt = 220f, HideAt = 280f, MaxDz = 2f;
        private const int MaxSites = 6, PerTick = 6, RespawnMs = 90000;
        private const float RespawnAway = 60f;

        private enum State : byte { Pending, Placed, Dropped }

        private static readonly System.Random Dice = new System.Random();
        private static readonly Dictionary<int, int> StrafeAtMap = new Dictionary<int, int>();

        private sealed class Site
        {
            public Dock Dock;
            public readonly State[] State = new State[DockLayout.Marks.Length];
            public readonly Prop[] Props = new Prop[DockLayout.Marks.Length];
            public readonly Ped[] Guards = new Ped[4];
            public readonly int[] DeadAt = new int[4];
            public bool Logged, Swept;
            public readonly int[] Target = new int[4], IssuedAt = new int[4];
            public readonly bool[] Busy = new bool[4], Settled = new bool[4];
        }

        private readonly Dictionary<string, Site> _sites = new Dictionary<string, Site>();
        private int _next, _nextFight;
        private List<Dock> _lit = new List<Dock>();
        private const float LightAt = 260f;

        public void Update(Vector3 player, IReadOnlyList<Dock> docks, RelationshipGroup group, IReadOnlyList<Ped> threats)
        {
            if (Game.GameTime >= _nextFight)
            {
                _nextFight = Game.GameTime + 400;
                // Si el jugador ha atacado a un convoy, los guardias del muelle también lo tienen como objetivo prioritario.
                var targets = Escort.Hostile ? new List<Ped>(threats) { Game.Player.Character }.OrderBy(Escort.Rank).ToList() : threats;
                foreach (var site in _sites.Values) Fight(site, targets);
            }
            if (Game.GameTime < _next) return;
            _next = Game.GameTime + 1500;
            // Todos los muelles principales cercanos se iluminan, tengan o no ya el decorado puesto (sin tope).
            _lit = Dock.Principal(docks).Where(d => d.Stop.DistanceTo2D(player) < LightAt).ToList();
            // Solo el muelle principal de cada extremo se decora y lleva guardias; los demás son de reserva.
            var valid = Dock.Principal(docks).Where(d => d.omitidas != null).ToList();
            foreach (var id in _sites.Keys.Where(k => !valid.Any(d => d.id == k) || valid.First(d => d.id == k).Stop.DistanceTo2D(player) > HideAt).ToList()) Remove(id);
            foreach (var dock in valid.Where(d => d.Stop.DistanceTo2D(player) < ShowAt).OrderBy(d => d.Stop.DistanceTo2D(player)).Take(MaxSites))
            {
                if (!_sites.TryGetValue(dock.id, out var site)) _sites[dock.id] = site = new Site { Dock = dock };
                site.Dock = dock;
                Mend(site, player, group);
            }
        }

        // De noche cada muelle se ilumina cada fotograma. Pocas luces y potentes por muelle, para no pasar el límite del juego (si no, parpadean).
        /// <summary>Cada fotograma (desde el dibujo): las luces duran un solo fotograma. De 19 h a 7 h. Devuelve cuántas dibuja.</summary>
        public int DrawLights()
        {
            int hour = World.CurrentTimeOfDay.Hours;
            if (hour < 19 && hour >= 7) return 0;
            foreach (var dock in _lit) Illuminate(dock);
            return _lit.Count * 2;
        }

        private static void Illuminate(Dock dock)
        {
            var tower = DockLayout.At(dock, 2f, 9.5f);
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, tower.X, tower.Y, dock.z + 5f, 255, 240, 205, 40f, 6f);
            var mid = DockLayout.At(dock, -16f, 0f);
            Function.Call(Hash.DRAW_LIGHT_WITH_RANGE, mid.X, mid.Y, dock.z + 7f, 255, 235, 190, 55f, 4f);
        }

        public void Clear() { foreach (var id in _sites.Keys.ToList()) Remove(id); Owned.Clear(); }

        private void Remove(string id)
        {
            var site = _sites[id];
            foreach (var prop in site.Props) if (prop != null && prop.Exists()) { Owned.Remove(prop.Handle); prop.Delete(); }
            foreach (var guard in site.Guards) if (guard != null && guard.Exists()) { Escort.Release(guard); guard.Delete(); }
            _sites.Remove(id);
        }

        // Pone lo que falta, poco a poco, siempre en el mismo sitio; lo que no cabe se omite y nunca se mueve.
        private void Mend(Site site, Vector3 player, RelationshipGroup group)
        {
            var dock = site.Dock;
            if (!site.Swept) { site.Swept = true; SweepLeftovers(site, group); }
            int made = 0;
            for (int i = 0; i < DockLayout.Marks.Length && made < PerTick; i++)
            {
                if (dock.omitidas.Contains(i)) { site.State[i] = State.Dropped; continue; }
                if (site.State[i] == State.Dropped) continue;
                var mark = DockLayout.Marks[i];
                var at = DockLayout.At(dock, mark.Along, mark.Side);
                if (site.State[i] == State.Placed && site.Props[i] != null && site.Props[i].Exists())
                {
                    TidyCone(site.Props[i], mark, at, dock, player);
                    continue;
                }
                if (!Spawn.Ground(at, out var ground)) continue;
                if (System.Math.Abs(ground.Z - dock.z) > MaxDz) { site.State[i] = State.Dropped; continue; }
                if (World.GetNearbyVehicles(ground, mark.Radius + 0.5f).Any()) continue;
                // Nunca dos iguales apilados: si ya hay uno en ese sitio (de otro muelle o de antes), este se omite.
                if (World.GetNearbyProps(ground, 1.2f).Any(o => o.Exists() && o.Model.Hash == new Model(mark.Model).Hash)) { site.State[i] = State.Dropped; continue; }
                var model = new Model(mark.Model);
                if (!model.IsValid) { site.State[i] = State.Dropped; Diagnostics.StuckLog.Add(dock.Stop, $"muelle {dock.id}: modelo {mark.Model} no existe"); continue; }
                model.Request(200);
                if (!model.IsLoaded) continue;
                bool cone = mark.Model == "prop_roadcone02a";
                var prop = World.CreatePropNoOffset(model, cone ? ground + new Vector3(0f, 0f, 0.05f) : ground, cone);
                model.MarkAsNoLongerNeeded();
                if (prop == null) continue;
                prop.Heading = dock.rumbo + mark.Turn;
                // Los conos son físicos y se pueden tirar y empujar; el resto del decorado queda fijo.
                if (!cone) prop.IsPositionFrozen = true;
                site.Props[i] = prop;
                Owned.Add(prop.Handle);
                site.State[i] = State.Placed;
                made++;
            }
            // De día dos guardias; de noche, cuatro (los dos extra se retiran al amanecer).
            int wanted = Scenario.Night.Is ? DockLayout.Posts.Length : 2;
            for (int n = 0; n < DockLayout.Posts.Length; n++)
            {
                if (n < wanted) { MendGuard(site, n, player, group); continue; }
                var extra = site.Guards[n];
                if (extra == null) continue;
                if (extra.Exists() && !extra.IsOnScreen) { Escort.Release(extra); extra.Delete(); site.Guards[n] = null; site.DeadAt[n] = 0; }
                else if (!extra.Exists()) site.Guards[n] = null;
            }
            if (!site.Logged && site.State.All(s => s != State.Pending))
            {
                site.Logged = true;
                Diagnostics.StuckLog.Add(dock.Stop, $"muelle {dock.id} decorado: {site.State.Count(s => s == State.Placed)}/{DockLayout.Marks.Length} props ({dock.omitidas.Count} omitidos, {site.State.Count(s => s == State.Dropped) - dock.omitidas.Count} descartados), {site.Guards.Count(g => g != null)}/2 guardias");
            }
        }

        // Los dos guardias disparan a lo que ven (línea limpia) en 45 m; sin nadie a la vista vuelven a su puesto.
        private static void Fight(Site site, IReadOnlyList<Ped> threats)
        {
            for (int n = 0; n < DockLayout.Posts.Length; n++)
            {
                var guard = site.Guards[n];
                if (guard == null || !guard.Exists() || guard.IsDead) continue;
                var post = DockLayout.Posts[n];
                var home = DockLayout.At(site.Dock, post.Along, post.Side);
                var target = threats.Where(t => t.Exists() && !t.IsDead && t.Position.DistanceTo(guard.Position) < 45f)
                    .OrderBy(Escort.Rank).ThenBy(t => t.Position.DistanceTo(guard.Position)).FirstOrDefault(t => GuardDuty.Clear(guard, guard.Position, t));
                // Hay amenazas cerca pero ninguna a la vista (algo se interpone): no dispara, busca otro sitio desde el que verla.
                var hidden = target != null ? null : threats.Where(t => t.Exists() && !t.IsDead && t.Position.DistanceTo(guard.Position) < 45f)
                    .OrderBy(Escort.Rank).ThenBy(t => t.Position.DistanceTo(guard.Position)).FirstOrDefault();
                if (hidden != null)
                {
                    if (Game.GameTime - site.IssuedAt[n] > 2500 && Survivors.Tactics.FiringSpot(guard, hidden, home, 3f, 8f, 10f) is Vector3 view)
                    {
                        site.Busy[n] = false;
                        site.Settled[n] = false;
                        site.Target[n] = 0;
                        site.IssuedAt[n] = Game.GameTime;
                        Function.Call(Hash.CLEAR_PED_TASKS, guard);
                        Survivors.Tactics.Go(guard, view, 3000);
                    }
                    continue;
                }
                if (target != null)
                {
                    // Dispara en ráfagas y, cada pocos segundos, se desplaza a otro sitio cercano desde el que sigue viendo al objetivo.
                    if (site.Busy[n] && site.Target[n] == target.Handle)
                    {
                        if ((!StrafeAtMap.TryGetValue(guard.Handle, out int due) || Game.GameTime >= due))
                        {
                            StrafeAtMap[guard.Handle] = Game.GameTime + 3500 + (int)(Dice.NextDouble() * 4000);
                            if (Survivors.Tactics.FiringSpot(guard, target, home, 2.5f, 5f, 8f) is Vector3 side)
                            {
                                Survivors.Tactics.Go(guard, side, 1800);
                                site.IssuedAt[n] = Game.GameTime - 2600;
                                continue;
                            }
                        }
                        if (Game.GameTime - site.IssuedAt[n] < 4000) continue;
                    }
                    site.Busy[n] = true;
                    site.Settled[n] = false;
                    site.Target[n] = target.Handle;
                    site.IssuedAt[n] = Game.GameTime;
                    Function.Call(Hash.SET_CURRENT_PED_WEAPON, guard, (uint)post.Weapon, true);
                    Function.Call(Hash.TASK_SHOOT_AT_ENTITY, guard, target, -1, unchecked((int)0xC6EE6B4C));
                }
                else if (site.Busy[n] || !site.Settled[n] || guard.Position.DistanceTo2D(home) > 1.5f)
                {
                    if (site.Busy[n]) { Function.Call(Hash.CLEAR_PED_TASKS, guard); site.Busy[n] = false; site.Target[n] = 0; site.IssuedAt[n] = Game.GameTime; }
                    // De vuelta a su puesto (sin salir a por nadie) y, ya allí, mira donde debe y guarda.
                    if (guard.Position.DistanceTo2D(home) > 1.5f)
                    {
                        if (Game.GameTime - site.IssuedAt[n] > 3000)
                        {
                            site.IssuedAt[n] = Game.GameTime;
                            Function.Call(Hash.TASK_FOLLOW_NAV_MESH_TO_COORD, guard, home.X, home.Y, home.Z, 1f, 6000, 0.5f, false, 0f);
                        }
                    }
                    else
                    {
                        site.Settled[n] = true;
                        guard.Heading = site.Dock.rumbo + post.Turn;
                        Function.Call(Hash.TASK_GUARD_CURRENT_POSITION, guard, 1.5f, 2.5f, true);
                    }
                }
            }
        }

        // Tras un Reload() los guardias de la versión anterior siguen vivos y ya no los controla nadie: se retiran.
        // Props de decorado que este mod ha puesto en esta sesión: no se barren.
        private static readonly HashSet<int> Owned = new HashSet<int>();

        private static void SweepLeftovers(Site site, RelationshipGroup group)
        {
            int removed = 0;
            foreach (var ped in World.GetNearbyPeds(site.Dock.Stop, 25f))
            {
                if (!ped.Exists() || ped.IsPlayer || ped.RelationshipGroup != group || Escort.IsMember(ped)) continue;
                if (site.Guards.Contains(ped)) continue;
                ped.Delete();
                removed++;
            }
            // Y el decorado de una versión anterior (con colisión) que sigue en el sitio.
            var models = DockLayout.Marks.Select(m => new Model(m.Model).Hash).Distinct().ToList();
            int props = 0;
            // Los props del mundo no se borran nunca: solo se retiran militares sobrantes de versiones anteriores.
            if (removed + props > 0) Diagnostics.StuckLog.Add(site.Dock.Stop, $"muelle {site.Dock.id}: {removed} militares y {props} props sueltos de una versión anterior retirados");
        }

        // Un cono empujado o volcado vuelve a su sitio solo cuando nadie lo ve (jugador a más de 60 m y fuera de pantalla).
        private static void TidyCone(Prop prop, DockMark mark, Vector3 slot, Dock dock, Vector3 player)
        {
            if (mark.Model != "prop_roadcone02a") return;
            bool moved = prop.Position.DistanceTo2D(slot) > 1.5f || prop.UpVector.Z < 0.8f;
            if (!moved || prop.Position.DistanceTo(player) < 60f || prop.IsOnScreen) return;
            if (!Spawn.Ground(slot, out var ground)) return;
            prop.Position = ground + new Vector3(0f, 0f, 0.05f);
            prop.Heading = dock.rumbo + mark.Turn;
            prop.Velocity = Vector3.Zero;
        }

        // Un guardia caído se repone en su mismo puesto: a los 90 s, con el jugador lejos y sin verlo.
        private void MendGuard(Site site, int n, Vector3 player, RelationshipGroup group)
        {
            var dock = site.Dock;
            var post = DockLayout.Posts[n];
            var at = DockLayout.At(dock, post.Along, post.Side);
            var guard = site.Guards[n];
            if (guard != null && guard.Exists() && !guard.IsDead) return;
            if (guard != null)
            {
                if (site.DeadAt[n] == 0) site.DeadAt[n] = Game.GameTime;
                if (Game.GameTime - site.DeadAt[n] < RespawnMs || at.DistanceTo(player) < RespawnAway
                    || Function.Call<bool>(Hash.IS_SPHERE_VISIBLE, at.X, at.Y, at.Z, 1.5f)) return;
                if (guard.Exists()) { Escort.Release(guard); guard.Delete(); }
                site.Guards[n] = null;
                site.DeadAt[n] = 0;
            }
            if (!Spawn.Ground(at, out var ground)) return;
            var fresh = Crew.Person(ConvoySettings.Soldier, ground + new Vector3(0f, 0f, 0.1f), group);
            if (fresh == null) return;
            fresh.Heading = dock.rumbo + post.Turn;
            Escort.Enlist(fresh, post.Weapon);
            Function.Call(Hash.TASK_GUARD_CURRENT_POSITION, fresh, 1.5f, 2.5f, true);
            Function.Call(Hash.SET_PED_SPHERE_DEFENSIVE_AREA, fresh, ground.X, ground.Y, ground.Z, 2.5f, false, false);
            Function.Call(Hash.SET_PED_COMBAT_MOVEMENT, fresh, 1);
            Function.Call(Hash.SET_PED_KEEP_TASK, fresh, true);
            site.Guards[n] = fresh;
            site.Settled[n] = true;
        }
    }
}
