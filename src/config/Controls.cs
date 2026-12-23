using System.Windows.Forms;
using Pad = GTA.Control;

namespace UltimoRefugio.Config
{
    /// <summary>
    /// Todas las teclas y botones que usa el mod. Antes de asignar uno nuevo, mirar aquí y en
    /// docs/sistemas/controles/CLAUDE.md, y apuntarlo en los dos.
    /// </summary>
    internal static class Controls
    {
        /// <summary>Nombre corto de una tecla para mostrarla en la interfaz.</summary>
        public static string Name(Keys key)
        {
            switch (key)
            {
                case Keys.PageUp: return "RePág";
                case Keys.PageDown: return "AvPág";
                case Keys.OemPeriod: return ".";
                case Keys.Return: return "Intro";
                case Keys.Back: return "Retroceso";
                case Keys.Space: return "Espacio";
                default: return key.ToString();
            }
        }

        // Teclado
        public const Keys Interact = Keys.E;
        public const Keys PlaceRefuge = Keys.B;
        public const Keys UpgradeRefuge = Keys.N;
        public const Keys Menu = Keys.H;
        public const Keys Backpack = Keys.I;
        /// <summary>Registro de misiones (con mando, desde el menú).</summary>
        public const Keys Journal = Keys.M;
        public const Keys Music = Keys.K;
        public const Keys Save = Keys.F5;
        public const Keys Load = Keys.F9;
        public const Keys Toggle = Keys.F10;
        public const Keys RaiseTents = Keys.PageUp;
        public const Keys LowerTents = Keys.PageDown;
        public const Keys Headlights = Keys.L;
        /// <summary>Encender o apagar la linterna (solo si se tiene).</summary>
        public const Keys Flashlight = Keys.T;
        public const Keys NightFilter = Keys.J;
        public const Keys Debug = Keys.U;
        public const Keys Repair = Keys.O;
        /// <summary>Apagar y encender el motor del vehículo que conduces.</summary>
        public const Keys Engine = Keys.Z;
        /// <summary>Mantener junto a un vehículo, a pie, para hacerlo propio.</summary>
        public const Keys ClaimCar = Keys.G;
        /// <summary>Mantener junto al perro en el refugio (teclado) para llamarlo; con mando, mantener la cruceta derecha.</summary>
        public const Keys DogCall = Keys.Y;
        public const Keys DayNight = Keys.F6;
        /// <summary>Decorado: cambia de capa; Mayús = re-verificar modelos; Ctrl = anotar la posición como edificio.</summary>
        public const Keys Decor = Keys.F7;
        /// <summary>Depuración: cicla el aspecto del perro y lo guarda en perro.txt.</summary>
        public const Keys DogLook = Keys.OemPeriod;
        // F4 (consola) e Insert (recargar) están cogidas por ScriptHookVDotNet.ini.

        // Mando
        public const Pad PadInteract = Pad.Context;            // cruceta derecha; mantener = refugio
        public const Pad PadBag = Pad.FrontendDown;            // cruceta abajo: mochila (sin comprobar si el juego la usa)
        public const Pad PadHeadlights = Pad.VehicleHeadlight; // cruceta derecha, en vehículo
        public const Pad PadEngine = Pad.Duck;                 // en desuso: el motor va en mantener la cruceta de los faros
        public const Pad PadFlashlight = Pad.FrontendLeft;    // cruceta izquierda: encender o apagar la linterna
        public const Pad PadMenu = Pad.Phone;                  // cruceta arriba (el móvil queda anulado)

        /// <summary>Probar los autobuses de la entrada; con Mayús, cambiar el tipo de entrada.</summary>
        public const System.Windows.Forms.Keys TestGate = System.Windows.Forms.Keys.End;
    }
}
