using System;
using System.Linq;
using System.Windows.Forms;
using UltimoRefugio.Actions;

namespace ActionSim
{
    internal static class InputChecks
    {
        public static void Run(Action<bool, string> check)
        {
            var defaults = new KeyBindings();
            check(!defaults.Duplicates().Any(), "teclas de serie duplicadas: " + string.Join(",", defaults.Duplicates()));
            var ids = Enum.GetValues(typeof(ActionId)).Cast<ActionId>().ToList();
            check(ids.All(id => KeyBindings.Defaults.Count(d => d.Id == id) == 1), "cada acción se declara una vez");
            check(KeyBindings.Defaults.Select(d => d.Name).Distinct().Count() == KeyBindings.Defaults.Count, "nombres de teclas.ini repetidos");

            var changed = KeyBindings.Parse(new[] { "# nota", "mochila=P", "mando_mochila=FrontendDown" });
            check(changed.Of(ActionId.Backpack) == Keys.P && changed.Problems.Count == 0, "reasignar la mochila");
            var swapped = KeyBindings.Parse(new[] { "mochila=H", "menu=I" });
            check(swapped.Of(ActionId.Backpack) == Keys.H && swapped.Of(ActionId.Menu) == Keys.I, "intercambiar dos teclas");
            var clash = KeyBindings.Parse(new[] { "mochila=E" });
            check(clash.Of(ActionId.Backpack) == Keys.I && clash.Problems.Count == 1 && !clash.Duplicates().Any(), "tecla repetida se rechaza");
            var bad = KeyBindings.Parse(new[] { "mochila=Insert", "menu=NoExiste", "volar=V", "actuar=999999" });
            check(bad.Problems.Count == 4 && !bad.Duplicates().Any(), "teclas reservadas o inválidas se rechazan");

            // Cada tecla de serie que GTA también usa tiene su control anulado.
            var shared = new[] { Keys.E, Keys.B, Keys.H, Keys.M, Keys.G, Keys.Z, Keys.F5, Keys.F6, Keys.F7, Keys.F9, Keys.F10 };
            foreach (var key in shared) check(GtaClashes.Of(key).Count > 0, $"{key} choca con GTA sin protección");
            check(GtaClashes.Of(Keys.PageUp).Count == 0, "una tecla libre no anula nada");

            var gate = new KeyGate();
            check(gate.Press(1), "primera pulsación");
            check(!gate.Press(1), "mantener no repite");
            check(gate.Press(1, repeats: true), "lo que admite repetición repite");
            gate.Release(1);
            check(gate.Press(1), "tras soltar vuelve a valer");
            gate.Sweep(_ => false);
            check(gate.Press(1), "un soltar perdido no deja la tecla muerta");

            var notices = new NoticeFilter();
            check(notices.Allow("a", 1000) && !notices.Allow("a", 2000) && notices.Allow("b", 2000), "aviso repetido");
            check(notices.Allow("a", 6000), "pasado un rato se repite");
        }
    }
}
