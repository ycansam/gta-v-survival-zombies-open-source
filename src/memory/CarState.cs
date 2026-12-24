using System.Globalization;

namespace UltimoRefugio.Memory
{
    /// <summary>
    /// Cómo quedó un vehículo, además de dónde: motor, carrocería, depósito, puertas, ventanas, ruedas y cerradura, y el
    /// sitio del que salió. Sin tipos del juego.
    /// </summary>
    internal struct CarState
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
        private const int Parts = 12, On = 1, DrivenFlag = 2, Wrecked = 4;
        private const float BodyDrop = 100f, EngineDrop = 150f;

        public float Engine, Body, Tank, Dirt, OriginX, OriginY;
        /// <summary>Motor encendido; conducido alguna vez (aparcado, no abandonado); destrozado.</summary>
        public bool EngineOn, Driven, Destroyed;
        public int Lock;
        /// <summary>Un bit por ventana, puerta o rueda.</summary>
        public int Windows, DoorsBroken, DoorsOpen, Tyres;

        public string Write() => string.Join(";", F(Engine), F(Body), F(Tank), F(Dirt),
            ((EngineOn ? On : 0) | (Driven ? DrivenFlag : 0) | (Destroyed ? Wrecked : 0)).ToString(Invariant),
            Lock.ToString(Invariant), Windows.ToString(Invariant), DoorsBroken.ToString(Invariant),
            DoorsOpen.ToString(Invariant), Tyres.ToString(Invariant), F(OriginX), F(OriginY));

        public static CarState? Read(string text)
        {
            var p = (text ?? "").Split(';');
            var s = new CarState();
            if (p.Length != Parts || !N(p[0], out s.Engine) || !N(p[1], out s.Body) || !N(p[2], out s.Tank)
                || !N(p[3], out s.Dirt) || !int.TryParse(p[4], out int flags) || !int.TryParse(p[5], out s.Lock)
                || !int.TryParse(p[6], out s.Windows) || !int.TryParse(p[7], out s.DoorsBroken)
                || !int.TryParse(p[8], out s.DoorsOpen) || !int.TryParse(p[9], out s.Tyres)
                || !N(p[10], out s.OriginX) || !N(p[11], out s.OriginY)) return null;
            s.EngineOn = (flags & On) != 0;
            s.Driven = (flags & DrivenFlag) != 0;
            s.Destroyed = (flags & Wrecked) != 0;
            return s;
        }

        /// <summary>Si algo lo ha estropeado desde aquella foto (un golpe leve del suelo no cuenta).</summary>
        public bool Worsened(CarState before) => Destroyed && !before.Destroyed
            || before.Body - Body > BodyDrop || before.Engine - Engine > EngineDrop
            || (Windows & ~before.Windows) != 0 || (DoorsBroken & ~before.DoorsBroken) != 0 || (Tyres & ~before.Tyres) != 0;

        private static string F(float value) => value.ToString("0.##", Invariant);

        private static bool N(string text, out float value) => float.TryParse(text, NumberStyles.Float, Invariant, out value);
    }
}
