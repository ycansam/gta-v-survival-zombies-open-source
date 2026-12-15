using GTA;

namespace UltimoRefugio.People
{
    /// <summary>Gente de los campamentos civiles.</summary>
    internal static class CampCast
    {
        public static Person[] All() => new[]
        {
            new Person
            {
                Name = "Jimena", Role = "Maestra serena", Model = "ig_patricia", Weapon = WeaponHash.Nightstick, Home = Cast.At(9, 6f, -6f),
                Greeting = "Habla bajo, los pequeños duermen.",
                About = "Enseño a leer entre alarmas. Alguien tendrá que leer después.",
                Rumors = new[] { "Mis alumnos dibujan zombies con sombrero.", "Si la moral cae, la gente se marcha sin despedirse." },
                Favor = new Favor { Ask = "Necesitan comer antes de aprender. Trae 3 de comida.", Wants = Supply.Comida, Amount = 3,
                    Thanks = "Gracias. El botiquín del cole te servirá.", Gives = Supply.Medicinas, GiftAmount = 2, Morale = 15 },
                Friend = "La clase te ha puesto nombre de superhéroe.",
            },
            new Person
            {
                Name = "DJ Remo", Role = "Locutor sin emisora, intensísimo", Model = "ig_lazlow", Weapon = WeaponHash.Bottle, Home = Cast.At(9, -6f, 5f),
                Greeting = "¡Y con ustedes... alguien que todavía respira!",
                About = "Tenía millones de oyentes. Ahora tengo dos y una radio rota.",
                Rumors = new[] { "La música baja no los atrae. Creo.", "He oído sirenas donde no queda nadie." },
                Favor = new Favor { Ask = "Cinco materiales y vuelvo al aire.", Wants = Supply.Materiales, Amount = 5,
                    Thanks = "¡En directo! Toma mis garrafas, yo no salgo de aquí.", Gives = Supply.Garrafas, GiftAmount = 3, Morale = 15 },
                Friend = "Esta canción va para ti.",
            },
            new Person
            {
                Name = "Lester el Listo", Role = "Estratega desconfiado", Model = "ig_lestercrest", Weapon = WeaponHash.SwitchBlade, Home = Cast.At(9, 8f, 7f),
                Greeting = "No te he invitado, pero ya contaba con que vinieras.",
                About = "Planeaba golpes. Ahora planeo cómo llegar a mañana.",
                Rumors = new[] { "Todo puesto militar tiene un punto ciego.", "Las estrellas se te pasan si desapareces un rato." },
                Favor = new Favor { Ask = "Para mi red de cámaras: 7 materiales.", Wants = Supply.Materiales, Amount = 7,
                    Thanks = "Excelente. Un juguete para que sigas respirando.", Weapon = WeaponHash.CombatPDW, Morale = 5 },
                Friend = "Te estoy viendo. Es un cumplido.",
            },
            new Person
            {
                Name = "Chef Armando", Role = "Cocinero dramático", Model = "ig_chef", Weapon = WeaponHash.Machete, Home = Cast.At(10, 6f, 6f),
                Greeting = "¿Hueles eso? Yo tampoco. No hay ingredientes.",
                About = "Tuve reseñas. Cinco estrellas, casi todas mías.",
                Rumors = new[] { "El cactus se come si tienes mucha hambre y poca dignidad.", "La sed mata antes que el hambre." },
                Favor = new Favor { Ask = "Dame 4 de agua y hago sopa para veinte.", Wants = Supply.Agua, Amount = 4,
                    Thanks = "¡Magnífico! Táperes para el camino.", Gives = Supply.Comida, GiftAmount = 8, Morale = 10 },
                Friend = "Tu mesa está reservada.",
            },
            new Person
            {
                Name = "Ramona", Role = "Granjera dura y generosa", Model = "ig_maude", Weapon = WeaponHash.Hatchet, Home = Cast.At(10, -7f, 4f),
                Greeting = "Si pisas el huerto, te entierro en él.",
                About = "Aquí planto y aquí me quedo.",
                Rumors = new[] { "Los muertos no suben bien las cuestas. Mentira, sí suben.", "Un huerto en el refugio te quita preocupaciones." },
                Favor = new Favor { Ask = "La bomba del pozo pide 5 materiales.", Wants = Supply.Materiales, Amount = 5,
                    Thanks = "Sale agua. Llévate la tuya.", Gives = Supply.Agua, GiftAmount = 9, Morale = 10 },
                Friend = "El pozo lleva tu nombre. Mal escrito.",
            },
            new Person
            {
                Name = "Ron el Nervioso", Role = "Paranoico con razón", Model = "ig_nervousron", Weapon = WeaponHash.Pistol, Home = Cast.At(10, 7f, -5f),
                Greeting = "¿Te han seguido? Dime que no te han seguido.",
                About = "Avisé de esto en los foros. Nadie me leyó.",
                Rumors = new[] { "Los helicópteros no vienen a rescatar a nadie.", "Escuchan. Los de la radio. Todos." },
                Favor = new Favor { Ask = "No duermo sin mis pastillas. 2 medicinas, por favor.", Wants = Supply.Medicinas, Amount = 2,
                    Thanks = "Toma, lo guardaba para el fin del mundo. O sea, esto.", Weapon = WeaponHash.AssaultRifle, Morale = 5 },
                Friend = "No se lo digas a nadie. Gracias.",
            },
            new Person
            {
                Name = "Barry", Role = "Activista relajado y despistado", Model = "ig_barry", Weapon = WeaponHash.PoolCue, Home = Cast.At(12, 6f, 6f),
                Greeting = "Paz, amigo. También para los mordedores. Desde lejos.",
                About = "Luchaba por plantas medicinales. Ahora son medicina de verdad.",
                Rumors = new[] { "Si respiras hondo, corres mejor. No está probado.", "Los gritones se callan con un buen golpe." },
                Favor = new Favor { Ask = "Para mis infusiones, 3 de agua.", Wants = Supply.Agua, Amount = 3,
                    Thanks = "Qué buena vibra. Remedios caseros para ti.", Gives = Supply.Medicinas, GiftAmount = 4, Morale = 10 },
                Friend = "La paz sea contigo y con tus garrafas.",
            },
            new Person
            {
                Name = "Tania", Role = "Valiente y sarcástica", Model = "ig_tanisha", Weapon = WeaponHash.Machete, Home = Cast.At(12, -6f, -6f),
                Greeting = "Otro héroe. Coge número.",
                About = "Perdí mi casa, no la puntería.",
                Rumors = new[] { "En las gasolineras siempre hay alguien escondido.", "Los uniformes no te hacen de los buenos." },
                Favor = new Favor { Ask = "Mi gente no cena. 4 de comida y somos amigos.", Wants = Supply.Comida, Amount = 4,
                    Thanks = "Vale, no eres inútil. Toma.", Weapon = WeaponHash.CombatPistol, Morale = 5 },
                Friend = "Mi héroe de oferta.",
            },
            new Person
            {
                Name = "Hao", Role = "Corredor callejero acelerado", Model = "ig_hao", Weapon = WeaponHash.Wrench, Home = Cast.At(12, 8f, -4f),
                Greeting = "¿Sigues yendo a pie? Qué antiguo.",
                About = "Tuneaba coches. Ahora les soldo barrotes.",
                Rumors = new[] { "Un deportivo aguanta menos que un todoterreno.", "Si el motor humea, bájate antes de que se pare." },
                Favor = new Favor { Ask = "Para la próxima máquina: 3 garrafas.", Wants = Supply.Garrafas, Amount = 3,
                    Thanks = "Flama. Piezas de calidad.", Gives = Supply.Materiales, GiftAmount = 10, Morale = 5 },
                Friend = "Cuando quieras carrera, ya sabes. Sin zombies no tiene gracia.",
            },
            new Person
            {
                Name = "Wade", Role = "Inocente y de buen corazón", Model = "ig_wade", Weapon = WeaponHash.Bat, Home = Cast.At(11, 6f, -5f),
                Greeting = "Hola. ¿Eres de los que muerden? Espero que no.",
                About = "Mi amigo me dijo que esperara aquí. Hace un mes.",
                Rumors = new[] { "Vi a uno atrapado en un columpio. Sigue allí.", "Las latas sin etiqueta son sorpresa." },
                Favor = new Favor { Ask = "Tengo hambre. ¿Me das 2 de comida?", Wants = Supply.Comida, Amount = 2,
                    Thanks = "¡Gracias! Te doy mi colección de cosas brillantes.", Gives = Supply.Materiales, GiftAmount = 7, Morale = 10 },
                Friend = "¡Mi mejor amigo del mes!",
            },
            new Person
            {
                Name = "Beatriz", Role = "Exactriz que sigue actuando", Model = "ig_tracydisanto", Weapon = WeaponHash.GolfClub, Home = Cast.At(11, -7f, 5f),
                Greeting = "¿Autógrafo? No tengo boli, pero la intención cuenta.",
                About = "Iba a ser famosa. Ahora soy la más famosa de esta tienda.",
                Rumors = new[] { "Grité una vez para ensayar. Vinieron doce.", "Maquillarse de zombie no funciona. Lo probé." },
                Favor = new Favor { Ask = "Necesito 4 de agua. Para la piel.", Wants = Supply.Agua, Amount = 4,
                    Thanks = "Divino. Acepta este obsequio del camerino.", Gives = Supply.Medicinas, GiftAmount = 3, Morale = 10 },
                Friend = "Mi público fiel. Los dos.",
            },
        };
    }
}
