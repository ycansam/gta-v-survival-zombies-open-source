using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;

namespace UltimoRefugio.People
{
    /// <summary>Los personajes con nombre: quiénes son, dónde están y qué dicen.</summary>
    internal static class Cast
    {
        private static readonly Person[] Core =
        {
            new Person
            {
                Name = "Sargento Ibarra", Role = "Fort Zancudo. Seco y de pocas palabras", Model = "s_m_y_marine_03",
                Weapon = WeaponHash.CarbineRifle, Home = new Vector3(-1584f, 2801f, 17f),
                Greeting = "Manos donde las vea. ... Bien. No pareces uno de ellos.",
                About = "Tres turnos sin relevo y un perímetro con más agujeros que hombres. Eso es lo que soy.",
                Rumors = new[] { "Los grandes, los que aguantan un cargador entero, salen del sur.",
                    "Si tocas un vehículo sin permiso, disparamos. No es personal.",
                    "Los disparos los llaman. Mis novatos tardaron en aprenderlo. Algunos no llegaron." },
                Favor = new Favor { Ask = "Mis hombres llevan dos días sin comer caliente. Tráeme 5 de comida.", Wants = Supply.Comida, Amount = 5,
                    Thanks = "No suelo deber favores. Toma, a ti te hará más falta.", Weapon = WeaponHash.AdvancedRifle, Morale = 5 },
                Friend = "El de la comida. Pasa, nadie te va a molestar... hoy.",
            },
            new Person
            {
                Name = "Doctora Salas", Role = "Campamento del centro. Agotada y amable", Model = "s_f_y_scrubs_01",
                Weapon = WeaponHash.Knife, Home = new Vector3(-71f, -816f, 36f),
                Greeting = "¿Te han mordido? Dime la verdad antes de acercarte.",
                About = "Era residente de traumatología. Ahora soy todo el hospital.",
                Rumors = new[] { "Los que gritan avisan al resto. Si oyes uno, vete o cállalo.",
                    "En los hospitales quedan medicinas. También quedan pacientes.",
                    "Duermo cuatro horas. El arma la tengo por si alguien no despierta bien." },
                Favor = new Favor { Ask = "Se me acaban los antibióticos. Necesito 3 medicinas.", Wants = Supply.Medicinas, Amount = 3,
                    Thanks = "Acabas de salvar a un niño. Llévate agua limpia, la hervimos anoche.", Gives = Supply.Agua, GiftAmount = 6, Morale = 10 },
                Friend = "El crío ya camina. Pregunta por ti.",
            },
            new Person
            {
                Name = "Chispas", Role = "Base del estadio. Mecánico bocazas", Model = "s_m_m_autoshop_01",
                Weapon = WeaponHash.Wrench, Home = new Vector3(-207f, -2006f, 30f),
                Greeting = "¡Eh, eh! Si traes un coche hecho trizas, no llores. Todos lloran.",
                About = "Yo arreglaba deportivos de ricos. Los ricos se fueron en helicóptero. Sin pagar.",
                Rumors = new[] { "Sin puerta, eres un bocadillo. Repara antes de salir.",
                    "Hay gasolina en los coches abandonados. Y a veces dueños.",
                    "Los tanques de Zancudo aguantan lo que les eches. Lo difícil es llevárselos." },
                Favor = new Favor { Ask = "Con 6 materiales monto un torno decente. ¿Te animas?", Wants = Supply.Materiales, Amount = 6,
                    Thanks = "¡Precioso! Te he apartado gasolina de la buena.", Gives = Supply.Garrafas, GiftAmount = 4, Morale = 5 },
                Friend = "Mi socio capitalista. El torno va de lujo, no preguntes por el ruido.",
            },
            new Person
            {
                Name = "Capitana Reyes", Role = "Base del puerto. Calculadora y franca", Model = "s_f_y_ranger_01",
                Weapon = WeaponHash.SniperRifle, Home = new Vector3(495f, -3044f, 6f),
                Greeting = "Te vi venir hace diez minutos. Haces mucho ruido.",
                About = "Vigilo el mar esperando un barco que la radio prometió. Yo ya no prometo nada.",
                Rumors = new[] { "Hay bandidos en la carretera. Frenan coches con los suyos en medio.",
                    "De noche se ve el brillo de los nidos. Quemarlos baja la presión.",
                    "Si tienes que correr, corre antes de cansarte, no después." },
                Favor = new Favor { Ask = "Mi gente bebe de un bidón oxidado. Consígueme 5 de agua.", Wants = Supply.Agua, Amount = 5,
                    Thanks = "Cumples. Eso ya es raro. Este rifle no lo presto, lo regalo.", Weapon = WeaponHash.SniperRifle, Morale = 5 },
                Friend = "Si llega el barco, tienes sitio. Si llega.",
            },
            new Person
            {
                Name = "Padre Anselmo", Role = "Campamento de Paleto. Sereno, con dudas", Model = "ig_priest",
                Weapon = WeaponHash.Bat, Home = new Vector3(-436f, 6024f, 31f),
                Greeting = "Siéntate. Aquí no preguntamos qué hiciste para llegar vivo.",
                About = "Bendije a muchos antes de tener que dispararles. No sé cuál de las dos cosas les sirvió más.",
                Rumors = new[] { "La gente con moral alta aguanta. La que se rinde, se va de noche.",
                    "Al norte hay menos de ellos. Menos también de todo lo demás.",
                    "Un nido quemado vale más que cien sermones. No lo repitas." },
                Favor = new Favor { Ask = "Somos muchas bocas. Con 4 de comida pasamos la semana.", Wants = Supply.Comida, Amount = 4,
                    Thanks = "No tengo oro. Tengo vendas y gente que rezará por ti.", Gives = Supply.Medicinas, GiftAmount = 3, Morale = 15 },
                Friend = "Te tenemos presente. Los niños te han dibujado, con muy mala mano.",
            },
            new Person
            {
                Name = "Marga", Role = "Del Perro. Contrabandista con sonrisa", Model = "g_f_y_lost_01",
                Weapon = WeaponHash.MicroSMG, Home = new Vector3(-1146f, -516f, 33f),
                Greeting = "Antes de que preguntes: nada es gratis, cariño. Ni la conversación.",
                About = "Vendía cosas que no debía. Ahora vendo agua. Gano más y duermo peor.",
                Rumors = new[] { "Los militares guardan lo bueno en las pistas. Yo no te he dicho nada.",
                    "Los coches en la autopista casi nunca están registrados del todo.",
                    "Fíate de quien te pida algo. Desconfía de quien te lo ofrezca." },
                Favor = new Favor { Ask = "Tengo un cliente que paga bien las garrafas. Dame 3.", Wants = Supply.Garrafas, Amount = 3,
                    Thanks = "Trato cerrado. Materiales de primera, sin hacer preguntas.", Gives = Supply.Materiales, GiftAmount = 10 },
                Friend = "Mi proveedor favorito. No se lo digas a los otros dos.",
            },
            new Person
            {
                Name = "Tomás", Role = "Campamento del desierto. Cazador viejo y gruñón", Model = "ig_hunter",
                Weapon = WeaponHash.SniperRifle, Home = new Vector3(1394f, 3614f, 35f),
                Greeting = "Si vienes a charlar, mal sitio. Si vienes a aprender, siéntate.",
                About = "Cuarenta años cazando. La pieza nueva camina despacio y no se asusta.",
                Rumors = new[] { "Un tiro se oye a cien metros. El cuchillo, a dos.",
                    "El bruto tira al suelo. No dejes que se te pegue.",
                    "El desierto está vacío, y por eso me gusta." },
                Favor = new Favor { Ask = "Se me ha roto el filtro y el pozo sabe a muerto. Trae 4 de agua.", Wants = Supply.Agua, Amount = 4,
                    Thanks = "Mmh. Carne seca. No me des las gracias, vete.", Gives = Supply.Comida, GiftAmount = 7 },
                Friend = "Otra vez tú. ... Hay café. No te acostumbres.",
            },
            new Person
            {
                Name = "Nico", Role = "Pistas de Zancudo. Chaval de la radio, habla sin parar", Model = "a_m_y_skater_01",
                Weapon = WeaponHash.Crowbar, Home = new Vector3(-2094f, 3106f, 33f),
                Greeting = "¡Persona nueva! ¿Has oído algo? Yo oigo voces. En la radio. Creo.",
                About = "Monté una antena con perchas. El sargento dice que no sirve. Sirve.",
                Rumors = new[] { "Anoche alguien leyó coordenadas en bucle. O era la lista de la compra.",
                    "Las patrullas responden rápido si les atacas. Muy rápido.",
                    "Mi madre está en algún refugio. Cada noche digo su nombre al aire." },
                Favor = new Favor { Ask = "Con 4 materiales arreglo la antena. ¡Porfa!", Wants = Supply.Materiales, Amount = 4,
                    Thanks = "¡Señal! Toma mis garrafas, yo no sé ni conducir.", Gives = Supply.Garrafas, GiftAmount = 2, Morale = 10 },
                Friend = "¡Mi técnico! Sigo escuchando. Algún día contestan.",
            },
        };

        /// <summary>Junto a un puesto de OutpostSettings, desplazado unos metros.</summary>
        // Los números son los de la lista original de sitios; los quitados se mudan a otro que siga en pie.
        private static readonly string[] OriginalSites =
        {
            "Base militar: Fort Zancudo", "Base militar: pistas de Zancudo", "Base militar: estadio", "Base militar: puerto",
            "Control militar: costa oeste", "Control militar: autopista norte", "Control militar: autopista norte",
            "Control militar: costa oeste", "Control militar: Sandy Shores", "Campamento del centro", "Campamento del desierto",
            "Campamento del centro", "Campamento del centro",
        };

        // Va después de OriginalSites: los campos estáticos se inicializan en orden de aparición.
        public static readonly Person[] All = Core.Concat(MilitaryCast.All()).Concat(CampCast.All()).ToArray();

        public static Vector3 At(int site, float x, float y)
        {
            var home = OutpostSettings.All.FirstOrDefault(o => o.Name == OriginalSites[site]) ?? OutpostSettings.All[0];
            return home.Position + new Vector3(x, y, 0f);
        }
    }
}
