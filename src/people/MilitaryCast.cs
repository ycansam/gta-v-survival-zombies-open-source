using GTA;

namespace UltimoRefugio.People
{
    /// <summary>Gente de las bases, controles y sus refugiados.</summary>
    internal static class MilitaryCast
    {
        public static Person[] All() => new[]
        {
            new Person
            {
                Name = "Cabo Ferrer", Role = "Bromista que tapa el miedo", Model = "s_m_y_marine_01", Weapon = WeaponHash.CarbineRifle, Home = Cast.At(0, 42f, 6f),
                Greeting = "¡Alto! Contraseña... Era broma, ya no quedan contraseñas.",
                About = "Me alisté por la paga. Aún espero la primera.",
                Rumors = new[] { "El sargento sonríe una vez al año. Te la has perdido.", "Los corredores llegan antes que el ruido. Mira atrás." },
                Favor = new Favor { Ask = "Comparto ración con tres. Trae 3 de comida y te quiero para siempre.", Wants = Supply.Comida, Amount = 3,
                    Thanks = "¡Hermano! Toma, gasolina que distraje del depósito.", Gives = Supply.Garrafas, GiftAmount = 2, Morale = 5 },
                Friend = "El de las raciones. Si preguntan, no me has visto.",
            },
            new Person
            {
                Name = "Teniente Vidal", Role = "Burocrática hasta en el fin del mundo", Model = "ig_michelle", Weapon = WeaponHash.Pistol, Home = Cast.At(0, 48f, -6f),
                Greeting = "Nombre y motivo de la visita. Lo apunto.",
                About = "Llevo el inventario. Alguien tiene que saber lo que no tenemos.",
                Rumors = new[] { "Falta un camión en mis listas desde hace una semana.", "Los controles de salida piden refuerzos que no existen." },
                Favor = new Favor { Ask = "Necesito 4 materiales para blindar el archivo. Sí, el archivo.", Wants = Supply.Materiales, Amount = 4,
                    Thanks = "Queda registrado. Le corresponde este lote médico.", Gives = Supply.Medicinas, GiftAmount = 3, Morale = 5 },
                Friend = "Su expediente es el único que está en verde.",
            },
            new Person
            {
                Name = "Soldado Quiroga", Role = "Joven, asustado y leal", Model = "a_m_y_runner_01", Weapon = WeaponHash.SMG, Home = Cast.At(1, 40f, 5f),
                Greeting = "No dispares. Yo tampoco. Creo.",
                About = "Diecinueve años. Hice la instrucción en dos semanas.",
                Rumors = new[] { "Por la noche oigo arañar la valla.", "Los aviones tienen combustible para un viaje. Nadie sabe adónde." },
                Favor = new Favor { Ask = "No he bebido desde ayer. ¿Tienes 3 de agua?", Wants = Supply.Agua, Amount = 3,
                    Thanks = "Gracias... Llévate mis vendas, yo me mareo con la sangre.", Gives = Supply.Medicinas, GiftAmount = 2, Morale = 5 },
                Friend = "Sigo vivo. En parte por ti.",
            },
            new Person
            {
                Name = "Mecánica Roser", Role = "Práctica y sin paciencia", Model = "ig_maryann", Weapon = WeaponHash.PumpShotgun, Home = Cast.At(1, 48f, -4f),
                Greeting = "Si vienes a mirar, sujeta esto.",
                About = "Mantengo pájaros de guerra con cinta y fe.",
                Rumors = new[] { "Un coche sin motor no te salva de nada.", "El humo del capó es un aviso, no un adorno." },
                Favor = new Favor { Ask = "Cinco materiales y saco otra garrafa de este trasto.", Wants = Supply.Materiales, Amount = 5,
                    Thanks = "Hecho. Combustible filtrado, del bueno.", Gives = Supply.Garrafas, GiftAmount = 4, Morale = 5 },
                Friend = "Mi proveedor. No toques la llave inglesa.",
            },
            new Person
            {
                Name = "Sargenta Lucía", Role = "Protectora, habla claro", Model = "s_f_y_cop_01", Weapon = WeaponHash.CarbineRifle, Home = Cast.At(2, 40f, 8f),
                Greeting = "Aquí dentro hay niños. Compórtate.",
                About = "Era policía de barrio. El barrio ya no está.",
                Rumors = new[] { "Los bandidos esperan junto a coches cruzados.", "No entres en un túnel si oyes gruñidos." },
                Favor = new Favor { Ask = "Los críos piden algo que no sea lata. Trae 5 de comida.", Wants = Supply.Comida, Amount = 5,
                    Thanks = "Toma mi escopeta de repuesto. Ganada.", Weapon = WeaponHash.SpecialCarbine, Morale = 5 },
                Friend = "Los niños preguntan cuándo vuelves.",
            },
            new Person
            {
                Name = "Don Ezequiel", Role = "Exbanquero, tacaño y teatral", Model = "ig_bankman", Weapon = WeaponHash.GolfClub, Home = Cast.At(2, 48f, -2f),
                Greeting = "¿Vienes a robarme? Todos vienen a robarme.",
                About = "Tuve tres casas. Ahora tengo una tienda de campaña y principios.",
                Rumors = new[] { "El dinero solo sirve para encender hogueras.", "Quien tiene agua manda. Apúntatelo." },
                Favor = new Favor { Ask = "Te cambio materiales por agua. Cuatro de agua, y no regateo.", Wants = Supply.Agua, Amount = 4,
                    Thanks = "Un trato es un trato. Cuenta los materiales, yo ya lo hice dos veces.", Gives = Supply.Materiales, GiftAmount = 9 },
                Friend = "Cliente preferente. Sin descuento.",
            },
            new Person
            {
                Name = "Kike el Grúa", Role = "Gruista parlanchín", Model = "ig_floyd", Weapon = WeaponHash.Hammer, Home = Cast.At(3, 40f, -7f),
                Greeting = "¡Cuidado con el cable! Ah, que no hay cable.",
                About = "Muevo contenedores para tapar brechas. Soy la muralla con ruedas.",
                Rumors = new[] { "En la autopista hay coches que aún arrancan.", "El que grita trae amigos. Siempre." },
                Favor = new Favor { Ask = "Con 6 materiales refuerzo la puerta del puerto.", Wants = Supply.Materiales, Amount = 6,
                    Thanks = "Puerta blindada. Te debo una ronda de conservas.", Gives = Supply.Comida, GiftAmount = 8, Morale = 10 },
                Friend = "La puerta aguanta, compadre.",
            },
            new Person
            {
                Name = "Enfermera Pilar", Role = "Irónica y muy capaz", Model = "s_f_m_maid_01", Weapon = WeaponHash.Knife, Home = Cast.At(3, 50f, 3f),
                Greeting = "Si sangras, a la derecha. Si lloras, también.",
                About = "Veinte años de urgencias. Esto es un lunes largo.",
                Rumors = new[] { "Una venda a tiempo vale por tres luego.", "Los mordiscos no son lo peor. La fiebre sí." },
                Favor = new Favor { Ask = "Me quedan dos gasas. Tráeme 2 medicinas.", Wants = Supply.Medicinas, Amount = 2,
                    Thanks = "Bien hecho. Agua hervida, para que no te me pongas malo.", Gives = Supply.Agua, GiftAmount = 5, Morale = 5 },
                Friend = "Mi paciente menos pesado.",
            },
            new Person
            {
                Name = "Rulo", Role = "Camionero filósofo", Model = "ig_cletus", Weapon = WeaponHash.Crowbar, Home = Cast.At(4, 40f, 4f),
                Greeting = "La carretera enseña. Sobre todo a no parar.",
                About = "Hice un millón de kilómetros. Ahora hago guardia en una silla.",
                Rumors = new[] { "Al oeste los coches abandonados tienen de todo.", "No duermas dentro del coche con la puerta rota." },
                Favor = new Favor { Ask = "Sin gasoil el generador calla. Trae 3 garrafas.", Wants = Supply.Garrafas, Amount = 3,
                    Thanks = "Luz otra vez. Llévate lo que encontré en la cabina.", Gives = Supply.Materiales, GiftAmount = 8, Morale = 10 },
                Friend = "La luz sigue encendida gracias a ti.",
            },
            new Person
            {
                Name = "Vanesa", Role = "Periodista obsesionada con la verdad", Model = "ig_kerrymcintosh", Weapon = WeaponHash.SwitchBlade, Home = Cast.At(5, 40f, -3f),
                Greeting = "¿Puedo citarte? No importa, no hay imprenta.",
                About = "Escribo lo que pasó para que alguien lo lea. O lo queme.",
                Rumors = new[] { "Hubo una orden de evacuación que nunca se cumplió.", "Los militares saben más de lo que dicen." },
                Favor = new Favor { Ask = "No pienso con hambre. 3 de comida y te cuento mi mejor fuente.", Wants = Supply.Comida, Amount = 3,
                    Thanks = "La fuente dice que la munición está en las comisarías. Toma medicinas.", Gives = Supply.Medicinas, GiftAmount = 3, Morale = 5 },
                Friend = "Sales en el capítulo cuatro. Quedas bien.",
            },
            new Person
            {
                Name = "Eusebio", Role = "Abuelo tranquilo con mal genio", Model = "ig_old_man1a", Weapon = WeaponHash.SniperRifle, Home = Cast.At(6, 40f, 5f),
                Greeting = "A mi edad ya no corro. Así que dispara tú.",
                About = "He visto dos crisis y una riada. Esta es la más ruidosa.",
                Rumors = new[] { "Los lentos engañan: se juntan.", "De joven cacé en estas colinas. Ahora cazan ellos." },
                Favor = new Favor { Ask = "Me duele la cadera. Una medicina, o 2, si eres generoso: 2.", Wants = Supply.Medicinas, Amount = 2,
                    Thanks = "Coge mi rifle viejo, todavía escupe.", Weapon = WeaponHash.MarksmanRifle, Morale = 5 },
                Friend = "Buen muchacho o muchacha. No veo bien.",
            },
            new Person
            {
                Name = "Sonia la Rubia", Role = "Motera, directa y leal", Model = "ig_ashley", Weapon = WeaponHash.MicroSMG, Home = Cast.At(7, 40f, -5f),
                Greeting = "Bonitas piernas para correr. Úsalas.",
                About = "Mi banda se disolvió a mordiscos. Literalmente.",
                Rumors = new[] { "En moto nadie te protege. Nadie.", "Los bandidos de la carretera eran colegas. Ya no." },
                Favor = new Favor { Ask = "Dos garrafas y vuelvo a sentirme viva.", Wants = Supply.Garrafas, Amount = 2,
                    Thanks = "Toma. Se lo quité a uno que no lo necesitará.", Weapon = WeaponHash.AssaultSMG, Morale = 5 },
                Friend = "Cuando quieras ruta, me avisas.",
            },
            new Person
            {
                Name = "Paco Ruiz", Role = "Tendero optimista", Model = "ig_josef", Weapon = WeaponHash.Bat, Home = Cast.At(8, 40f, 6f),
                Greeting = "¡Bienvenido! Hoy todo está agotado.",
                About = "Tenía un ultramarinos. Fiaba a todo el pueblo. Error.",
                Rumors = new[] { "En los pueblos la despensa sigue en la trastienda.", "El agua estancada se hierve dos veces." },
                Favor = new Favor { Ask = "Cuatro de comida y monto el mostrador otra vez.", Wants = Supply.Comida, Amount = 4,
                    Thanks = "¡Reapertura! Regalo de la casa.", Gives = Supply.Agua, GiftAmount = 8, Morale = 10 },
                Friend = "Para ti siempre hay algo debajo del mostrador.",
            },
        };
    }
}
