using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace UltimoRefugio.Actions
{
    /// <summary>Lo que declara cada acción: nombre en teclas.ini, tecla, mantenido (ms; 0 = pulsar) y si repite al mantener.</summary>
    internal sealed class ActionDef
    {
        public ActionId Id;
        public string Name;
        public Keys Default;
        public int HoldMs;
        public bool Repeats;
    }

    /// <summary>Teclas de cada acción, con las del fichero de ajustes encima de las de serie. Sin duplicados.</summary>
    internal sealed class KeyBindings
    {
        public static readonly IReadOnlyList<ActionDef> Defaults = new[]
        {
            Def(ActionId.Interact, "actuar", Keys.E),
            Def(ActionId.PlaceRefuge, "fijar_refugio", Keys.B),
            Def(ActionId.UpgradeRefuge, "mejorar_refugio", Keys.N),
            Def(ActionId.Menu, "menu", Keys.H),
            Def(ActionId.Backpack, "mochila", Keys.I),
            Def(ActionId.Journal, "registro", Keys.M),
            Def(ActionId.Music, "musica", Keys.K),
            Def(ActionId.Save, "guardar", Keys.F5),
            Def(ActionId.Load, "cargar", Keys.F9),
            Def(ActionId.Toggle, "apagar_mod", Keys.F10),
            Def(ActionId.RaiseTents, "subir_tiendas", Keys.PageUp, repeats: true),
            Def(ActionId.LowerTents, "bajar_tiendas", Keys.PageDown, repeats: true),
            Def(ActionId.Headlights, "faros", Keys.L),
            Def(ActionId.Flashlight, "linterna", Keys.T),
            Def(ActionId.NightFilter, "filtro_noche", Keys.J),
            Def(ActionId.Debug, "depuracion", Keys.U),
            Def(ActionId.Repair, "reparar", Keys.O),
            Def(ActionId.Engine, "motor", Keys.Z),
            Def(ActionId.ClaimCar, "hacer_mio", Keys.G, holdMs: 1500),
            Def(ActionId.DogCall, "llamar_perro", Keys.Y, holdMs: 1500),
            Def(ActionId.DayNight, "dia_noche", Keys.F6),
            Def(ActionId.Decor, "decorado", Keys.F7),
            Def(ActionId.DogLook, "aspecto_perro", Keys.OemPeriod),
            Def(ActionId.TestGate, "probar_entrada", Keys.End),
        };

        // Consola y recarga de ScriptHookVDotNet, Esc (pausa) y las que usan los menús.
        private static readonly Keys[] Reserved =
            { Keys.None, Keys.F4, Keys.Insert, Keys.Escape, Keys.Return, Keys.Back, Keys.Up, Keys.Down, Keys.Left, Keys.Right };

        private readonly Dictionary<ActionId, Keys> _keys = Defaults.ToDictionary(d => d.Id, d => d.Default);

        public List<string> Problems { get; } = new List<string>();

        public Keys Of(ActionId id) => _keys[id];

        public bool TryAction(Keys key, out ActionDef action)
        {
            action = Defaults.FirstOrDefault(d => _keys[d.Id] == key);
            return action != null;
        }

        /// <summary>Teclas usadas por más de una acción.</summary>
        public IEnumerable<Keys> Duplicates() => _keys.Values.GroupBy(k => k).Where(g => g.Count() > 1).Select(g => g.Key);

        /// <summary>Lee líneas «accion=Tecla». Lo inválido, reservado o repetido se queda como estaba y se anota.</summary>
        public static KeyBindings Parse(IEnumerable<string> lines)
        {
            var bindings = new KeyBindings();
            var wanted = new Dictionary<ActionId, Keys>();
            foreach (var raw in lines ?? Enumerable.Empty<string>())
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith("mando_")) continue;
                var parts = line.Split(new[] { '=' }, 2);
                var def = parts.Length == 2 ? Defaults.FirstOrDefault(d => d.Name == parts[0].Trim().ToLowerInvariant()) : null;
                if (def == null) bindings.Problems.Add("línea desconocida: " + line);
                else if (!Enum.TryParse(parts[1].Trim(), true, out Keys key) || !Enum.IsDefined(typeof(Keys), key) || Reserved.Contains(key))
                    bindings.Problems.Add($"tecla no válida para {def.Name}: {parts[1].Trim()}");
                else wanted[def.Id] = key;
            }
            // Todas a la vez, para que intercambiar dos teclas valga; las que choquen vuelven a la de serie.
            foreach (var pair in wanted) bindings._keys[pair.Key] = pair.Value;
            for (var clash = bindings.Duplicates().ToList(); clash.Count > 0; clash = bindings.Duplicates().ToList())
            {
                foreach (var def in Defaults.Where(d => clash.Contains(bindings._keys[d.Id]) && bindings._keys[d.Id] != d.Default))
                {
                    bindings.Problems.Add($"{bindings._keys[def.Id]} está repetida: {def.Name} se queda en {def.Default}");
                    bindings._keys[def.Id] = def.Default;
                }
            }
            return bindings;
        }

        private static ActionDef Def(ActionId id, string name, Keys key, int holdMs = 0, bool repeats = false) =>
            new ActionDef { Id = id, Name = name, Default = key, HoldMs = holdMs, Repeats = repeats };
    }
}
