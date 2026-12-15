using GTA;
using GTA.Math;

namespace UltimoRefugio.People
{
    internal enum Supply { Comida, Agua, Medicinas, Materiales, Garrafas }

    /// <summary>Algo que pide y lo que da a cambio, una sola vez.</summary>
    internal sealed class Favor
    {
        public string Ask { get; set; }
        public Supply Wants { get; set; }
        public int Amount { get; set; }
        public string Thanks { get; set; }
        public Supply? Gives { get; set; }
        public int GiftAmount { get; set; }
        public WeaponHash? Weapon { get; set; }
        public int Morale { get; set; }
    }

    internal sealed class Person
    {
        public string Name { get; set; }
        public string Role { get; set; }
        public string Model { get; set; }
        public WeaponHash Weapon { get; set; }
        public Vector3 Home { get; set; }
        public string Greeting { get; set; }
        public string About { get; set; }
        public string[] Rumors { get; set; }
        public Favor Favor { get; set; }
        /// <summary>Lo que dice cuando ya le cumpliste.</summary>
        public string Friend { get; set; }
    }
}
