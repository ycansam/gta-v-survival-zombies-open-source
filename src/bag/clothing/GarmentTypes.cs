namespace UltimoRefugio.Bag.Clothing
{
    /// <summary>Tipo de prenda ya identificado: nombre en español, género/número y protección (% de daño que evita).</summary>
    internal static class GarmentTypes
    {
        public enum Form { Masc, Fem, MascPl, FemPl }

        internal struct Type
        {
            public string Name; public Form Form; public int Protection;
            public Type(string name, Form form, int protection) { Name = name; Form = form; Protection = protection; }
        }

        /// <summary>Protección total máxima (%).</summary>
        public const int Cap = ProtectionTable.Cap;

        public static Type T(string n, Form f, int p) => new Type(n, f, p);

        /// <summary>
        /// Nombre genérico por hueco cuando no se puede identificar la prenda real (sin números técnicos).
        /// Huecos del ped: 1 máscara, 2 pelo, 3 torso/brazos, 4 piernas, 5 mochila, 6 pies, 7 accesorios,
        /// 8 camiseta interior, 9 chaleco, 10 insignias, 11 chaqueta; accesorios de ped: 0 sombrero, 1 gafas, 2 orejas, 6 reloj, 7 pulsera.
        /// </summary>
        public static Type Generic(bool prop, int slot, bool custom)
        {
            if (prop)
            {
                switch (slot)
                {
                    case 0: return T("Gorro", Form.Masc, 0);
                    case 1: return T("Gafas", Form.FemPl, 0);
                    case 2: return T("Auriculares", Form.MascPl, 0);
                    case 6: return T("Reloj", Form.Masc, 0);
                    case 7: return T("Pulsera", Form.Fem, 0);
                    default: return T("Complemento", Form.Masc, 0);
                }
            }
            switch (slot)
            {
                case 1: return T("Máscara", Form.Fem, 0);
                case 3: return custom ? T("Brazos", Form.MascPl, 0) : T("Camiseta", Form.Fem, 0);
                case 4: return T("Pantalón", Form.Masc, 0);
                case 5: return T("Mochila", Form.Fem, 0);
                case 6: return T("Calzado", Form.Masc, 0);
                case 8: return T("Camiseta interior", Form.Fem, 0);
                case 9: return T("Chaleco", Form.Masc, 0);
                case 11: return T("Camiseta", Form.Fem, 0);
                default: return T("Complemento", Form.Masc, 0);
            }
        }
    }
}
