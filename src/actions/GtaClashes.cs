using System.Collections.Generic;
using System.Windows.Forms;

namespace UltimoRefugio.Actions
{
    /// <summary>Cuándo se anula el control de GTA que comparte tecla: siempre, con algo que actuar delante o junto a un coche.</summary>
    internal enum ShieldWhen { Always, Interaction, NearVehicle }

    internal struct Clash
    {
        public int Control;
        public ShieldWhen When;
    }

    /// <summary>
    /// Qué controles del modo historia (números de INPUT_*) usan cada tecla. Va por tecla y no por acción: al reasignar en
    /// teclas.ini la protección sigue a la tecla nueva. No incluye lo que anular impediría jugar (andar, apuntar, recargar…).
    /// </summary>
    internal static class GtaClashes
    {
        private static readonly Dictionary<Keys, Clash[]> Table = new Dictionary<Keys, Clash[]>
        {
            // contexto, bocina, recoger, hablar
            { Keys.E, When(ShieldWhen.Interaction, 51, 86, 38, 46) },
            { Keys.B, When(ShieldWhen.Always, 29) },            // señalar
            { Keys.H, When(ShieldWhen.Always, 74) },            // faros
            { Keys.M, When(ShieldWhen.Always, 244) },           // menú de interacción
            { Keys.G, When(ShieldWhen.NearVehicle, 47, 58) },   // granada
            { Keys.Z, When(ShieldWhen.Always, 20, 48) },        // radar ampliado
            { Keys.U, When(ShieldWhen.Always, 303) },
            { Keys.K, When(ShieldWhen.Always, 311) },
            { Keys.L, When(ShieldWhen.Always, 7) },             // cámara lenta de cine
            { Keys.N, When(ShieldWhen.Always, 249) },
            { Keys.T, When(ShieldWhen.Always, 245) },
            { Keys.Y, When(ShieldWhen.Always, 246) },
            { Keys.F5, When(ShieldWhen.Always, 166) },          // cambiar de personaje
            { Keys.F6, When(ShieldWhen.Always, 167) },
            { Keys.F7, When(ShieldWhen.Always, 168) },
            { Keys.F8, When(ShieldWhen.Always, 169) },
            { Keys.F9, When(ShieldWhen.Always, 56) },           // soltar arma
            { Keys.F10, When(ShieldWhen.Always, 57) },          // soltar munición
        };

        public static IReadOnlyList<Clash> Of(Keys key) => Table.TryGetValue(key, out var clashes) ? clashes : new Clash[0];

        private static Clash[] When(ShieldWhen when, params int[] controls)
        {
            var list = new Clash[controls.Length];
            for (int i = 0; i < controls.Length; i++) list[i] = new Clash { Control = controls[i], When = when };
            return list;
        }
    }
}
