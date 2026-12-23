namespace UltimoRefugio.Campaign
{
    /// <summary>Acto 2: buscando respuestas (misiones 5 a 10).</summary>
    internal static class Act2
    {
        private static void AtRefuge(IStage s)
        {
            s.Actor("daniel", Role.Daniel, Places.RefugeDaniel, Act.Idle);
            s.Actor("marta", Role.Marta, Places.RefugeMarta, Act.Idle);
        }

        public static Mission Supplies()
        {
            var m = new Writer(5, "Suministros", "Habla con Daniel en el refugio").StartsAt(Places.RefugeDaniel, "hablar con Daniel");
            m.Mission.Setup = AtRefuge;
            m.Do(s => { AtRefuge(s); s.Vehicle("furgo", "sandking", Places.RefugeCar); });
            m.Talk(m.L(Writer.Daniel, "Quedan cuatro latas y para un herido grave no hay nada. Hay un 24/7 en Harmony sin tocar del todo."),
                m.L(Writer.You, "Voy yo. Si hay gente en esa zona, quiero preguntar por ella."),
                m.L(Writer.Daniel, "Coge la camioneta. Y no hagas el héroe."));
            m.Add(new Board { Goal = "Coge la camioneta", Vehicle = "furgo" });
            m.Go("Conduce hasta el 24/7 de Harmony", new Spot(544f, 2680f, 41.3f), 18f, true);
            m.Clue("Busca comida y medicinas",
                m.Found(Places.Market.Off(2f, 1.5f), "recoger la comida", m.L(Writer.You, "Latas. Con esto aguantamos unos días.")),
                m.Found(Places.Market.Off(-2f, 2f), "recoger las medicinas", m.L(Writer.You, "Vendas y antibióticos. Marta se va a alegrar.")),
                m.Found(Places.Market.Off(0f, -3f), "recoger el agua", m.L(Writer.You, "Agua embotellada. Cargado.")));
            m.Do(s =>
            {
                s.Give("food_can", 4); s.Give("water_bottle", 4); s.Give("medkit", 1); s.Give("antibiotics", 1);
                s.Zombies("horda5", Places.Market.Off(-30f, 10f), 8, 8f);
                s.Zombies("horda5", Places.Market.Off(25f, -20f), 6, 6f);
                s.Music(Mood.Tension);
            }, false);
            m.Talk(m.L(Writer.You, "El ruido los ha traído. Son muchos. ¡Fuera de aquí!"));
            m.Add(new Escape { Goal = "Escapa de la horda", From = Places.Market, Distance = 140f });
            m.Do(s => s.Music(Mood.Calm), false);
            m.Go("Vuelve al refugio", Places.RefugeCar, 25f);
            m.UseOn("Entrega los suministros a Daniel", "daniel", Places.RefugeDaniel, "entregar los suministros");
            m.Talk(m.L(Writer.Daniel, "Has vuelto. Y entero. Puede que me equivocara contigo."),
                m.L(Writer.Marta, "Tienes que oír una cosa. La radio lleva toda la tarde haciendo ruidos."));
            return m.Mission;
        }

        public static Mission Signal()
        {
            var m = new Writer(6, "Una señal", "Habla con Marta sobre la radio").StartsAt(Places.RefugeMarta, "hablar con Marta");
            m.Mission.Setup = AtRefuge;
            m.Do(s => { AtRefuge(s); s.Vehicle("furgo", "sandking", Places.RefugeCar); });
            m.Talk(m.L(Writer.Marta, "Esta radio no da para más. En la comisaría de Sandy Shores había equipos de mano."),
                m.L(Writer.Marta, "Trae uno y busca un sitio alto. Si alguien emite, lo oiremos."));
            m.Go("Ve a la comisaría de Sandy Shores", new Spot(1858f, 3678f, 33.3f), 18f, true);
            m.Do(s => s.Zombies("m6", Places.Sheriff.Off(6f, 8f), 5, 5f));
            m.Use("Coge la radio de la comisaría", Places.Sheriff, "coger la radio");
            m.Do(s => s.Give("radio", 1), false);
            m.Go("Busca una señal más clara en lo alto", Places.Ridge, 30f, true);
            m.Do(s => s.Sound(Cue.Static), false);
            m.Talk(m.L(Writer.Radio, "...zzz... repetidor de Vinewood Hills... evacuados del sector sur..."),
                m.L(Writer.You, "Viene de las antenas de Vinewood."));
            m.Go("Llega al edificio de las antenas", Places.Antenna.Off(-6f, -4f), 25f, true);
            m.Do(s => { s.Guards("guardas6", Places.Antenna.Off(10f, 8f), 2, 4f); s.Zombies("m6b", Places.Antenna.Off(-25f, 20f), 4, 6f); });
            m.Clue("Investiga la emisora",
                m.Found(Places.Antenna, "revisar el emisor", m.L(Writer.Radio, "Traslado de civiles, lista 4. Criterio: sin síntomas tras exposición.")),
                m.Found(Places.Antenna.Off(3f, -3f), "leer el registro de emisiones", m.L(Writer.You, "Evacuaciones con horarios... y «sujetos» que se llevan aparte.")));
            m.Scene(Places.Antenna)
                .Shot(2f, s => { s.Camera(Places.Antenna.Off(5f, -6f, 2.5f), Places.Antenna.Off(0f, 0f, 1f), 40f); s.Sound(Cue.Static); s.Music(Mood.Sad); })
                .Say(m.L("Voz de mujer", "...si alguien me oye... salí de Strawberry... había un perro conmigo... por favor, él sigue dentro..."))
                .Say(m.L(Writer.You, "Esa voz... ¿Laura? ¿Eres tú?"))
                .Say(m.L(Writer.Radio, "...transmisión interrumpida..."), s => s.Sound(Cue.Static))
                .Say(m.L(Writer.You, "Era su voz. O quiero que lo sea. Tengo que saberlo."));
            return m.Mission;
        }

        public static Mission Hospital()
        {
            var m = new Writer(7, "El hospital", "Habla con Marta sobre los heridos evacuados").StartsAt(Places.RefugeMarta, "hablar con Marta");
            m.Mission.Setup = AtRefuge;
            m.Do(s => { AtRefuge(s); s.Vehicle("furgo", "sandking", Places.RefugeCar); });
            m.Talk(m.L(Writer.Marta, "Las listas de traslado salían de Pillbox. Si ella pasó por ahí, habrá un expediente."),
                m.L(Writer.Daniel, "Un hospital. Cientos de enfermos encerrados. Qué gran idea."),
                m.L(Writer.You, "No te he pedido que vengas."));
            m.Go("Ve al hospital Pillbox", Places.Hospital.Off(-10f, -3f), 16f, true);
            m.Do(s => s.Zombies("m7a", Places.Hospital.Off(-22f, 14f), 6, 7f));
            m.Use("Entra en el hospital (usa la puerta)", Places.Hospital, "forzar la puerta de urgencias", 3f);
            m.Clue("Explora y busca documentos médicos",
                m.Found(new Spot(306.5f, -596.5f, 42.3f), "revisar el mostrador de admisión", m.L(Writer.You, "Registro de ingresos... «Traslado a instalación privada». Decenas de nombres.")),
                m.Found(new Spot(326.2f, -572.5f, 42.3f), "registrar la sala de curas", m.L("Informe", "«Paciente con resultados anómalos. Avisar al Dr. Salas. No dar el alta.»")),
                m.Found(new Spot(320f, -579.5f, 42.3f), "abrir el archivador de desaparecidos", m.L(Writer.You, "Personas sanas, apuntadas como fallecidas. Se las llevaron.")));
            m.Scene(Places.Hospital.Off(-1f, -1f))
                .Shot(1.5f, s => { s.Music(Mood.Horror); s.Sound(Cue.Impact); s.Camera(Places.Hospital.Off(-5f, -4f, 2.2f), Places.Hospital.Off(2f, 1f, 1f), 55f); })
                .Shot(2.5f, s =>
                {
                    s.Actor("cadaver1", Role.Intruder, Places.Hospital.Off(2f, 1f), Act.LieDown);
                    s.Actor("cadaver2", Role.Intruder, Places.Hospital.Off(3f, -1f), Act.LieDown);
                    s.Frame("cadaver1", 50f, 4f, 1.5f, "cadaver2");
                    s.Sound(Cue.Heartbeat);
                })
                .Shot(2.5f, s => { s.Order("cadaver1", Act.Attack, Places.Hospital.Off(-3f, -2f)); s.Order("cadaver2", Act.Attack, Places.Hospital.Off(-3f, -3f)); s.Sound(Cue.Scream); })
                .Say(m.L(Writer.You, "Se levantan... ¡están todos despiertos!"));
            m.Do(s => { s.Remove("cadaver1"); s.Remove("cadaver2"); s.Zombies("m7b", Places.Hospital.Off(4f, 2f), 7, 4f); });
            m.Add(new Escape { Goal = "¡Escapa del hospital!", From = Places.Hospital, Distance = 90f });
            m.Talk(m.L(Writer.You, "Dr. Salas. Ese nombre lo voy a recordar."));
            return m.Mission;
        }

        public static Mission Dog()
        {
            var m = new Writer(8, "El perro", "Sal de expedición: habla con Marta").StartsAt(Places.RefugeMarta, "salir de expedición");
            m.Mission.Setup = AtRefuge;
            m.Do(s => { AtRefuge(s); s.Vehicle("furgo", "sandking", Places.RefugeCar); });
            m.Talk(m.L(Writer.Marta, "Hay una gasolinera en la carretera del lago, abajo del valle. Puede quedar algo."));
            m.Go("Explora el valle", Places.Barking.Off(70f, 0f), 30f, true);
            m.Do(s => { s.Actor("bruno", Role.Dog, Places.Barking, Act.Bark); s.Sound(Cue.Bark, Places.Barking); });
            m.Talk(m.L(Writer.You, "Un ladrido. Ese ladrido lo conozco."));
            m.Go("Sigue los ladridos", Places.Barking, 5f);
            m.Scene(Places.Barking.Off(1.5f, 0f).Face(90f))
                .Shot(2f, s => { s.Music(Mood.Hope); s.Frame("bruno", 45f, 3f, 0.8f, "player"); s.Sound(Cue.Bark); })
                .Say(m.L(Writer.You, "¿Bruno? ¡Bruno! Ven aquí, chico."), s => { s.Order("bruno", Act.Follow); s.PlayerAct(Act.Cry); })
                .Say(m.L(Writer.You, "Estás en los huesos... Los infectados ni te miran, ¿verdad?"), s => s.Sound(Cue.Bark))
                .Say(m.L(Writer.You, "Este pañuelo atado al collar es de Laura. Estuviste con ella."))
                .Say(m.L(Writer.You, "No te vuelvo a perder. Vamos a buscarla juntos."), s => s.PlayerAct(Act.Idle));
            m.Go("Vuelve al refugio con Bruno", Places.RefugeGate, 20f);
            m.Do(s => { s.Remove("bruno"); s.Notice("Bruno te acompaña desde ahora."); }, false);
            return m.Mission;
        }

        public static Mission Photograph()
        {
            var m = new Writer(9, "La fotografía", "Marta conoce un punto de evacuación: habla con ella").StartsAt(Places.RefugeMarta, "hablar con Marta");
            m.Mission.Setup = AtRefuge;
            m.Do(s => { s.Actor("daniel", Role.Daniel, Places.RefugeDaniel, Act.Idle); s.Actor("marta", Role.Marta, Places.RefugeMarta, Act.Follow); s.Vehicle("furgo", "sandking", Places.RefugeCar); });
            m.Talk(m.L(Writer.Marta, "En Legion Square montaron un punto de evacuación. Voy contigo."));
            m.Go("Ve al punto de evacuación de Legion Square con Marta", Places.Evacuation, 20f, true);
            m.Do(s => { s.Actor("marta", Role.Marta, Places.Evacuation.Off(4f, 3f), Act.Follow); s.Zombies("m9", Places.Evacuation.Off(35f, 25f), 6, 8f); });
            m.Clue("Busca entre los objetos abandonados",
                m.Found(Places.Evacuation.Off(6f, -4f), "abrir la maleta", m.L(Writer.Marta, "Ropa de niño. Aquí nadie se llevó nada.")),
                m.Found(Places.Evacuation.Off(-8f, 2f), "revisar la mesa de registro", m.L("Registro", "«Convoy 4. Destino: instalación Helix. Autoriza: Dr. V. Salas.»")),
                m.Found(Places.Evacuation.Off(2f, 9f), "recoger la fotografía", m.L(Writer.You, "Es nuestra foto. La llevaba siempre en la cartera. Detrás pone «Convoy 4».")));
            m.Scene(Places.Evacuation.Off(2f, 9f))
                .Shot(2f, s => { s.Music(Mood.Sad); s.PlayerAct(Act.Cry); s.Camera(Places.Evacuation.Off(4f, 7f, 1.8f), Places.Evacuation.Off(2f, 9f, 1.2f), 35f); })
                .Say(m.L(Writer.Marta, "Estuvo aquí. Y salió viva de aquí."), s => s.Frame("marta", 40f, 2.5f, 0.6f, "player"))
                .Say(m.L(Writer.You, "La subieron a un camión de esa gente. Helix."))
                .Say(m.L(Writer.Marta, "Hay un grupo en el desierto que vigila sus movimientos. Ellos sabrán más."), s => s.PlayerAct(Act.Idle));
            return m.Mission;
        }

        public static Mission Missing()
        {
            var m = new Writer(10, "Los desaparecidos", "Habla con Daniel sobre el grupo del desierto").StartsAt(Places.RefugeDaniel, "hablar con Daniel");
            m.Mission.Setup = AtRefuge;
            m.Do(s => { AtRefuge(s); s.Vehicle("furgo", "sandking", Places.RefugeCar); });
            m.Talk(m.L(Writer.Daniel, "Conozco a esa gente. Disparan primero. Lleva medicinas, no palabras."));
            m.Go("Llega al campamento de Stab City", Places.Camp.Off(-14f, 0f), 12f, true);
            m.Do(s =>
            {
                s.Actor("rosa", Role.Survivor, Places.Camp, Act.Aim);
                s.Actor("tomas", Role.Survivor, Places.Camp.Off(3f, 2f), Act.Sit);
                s.Actor("nuria", Role.Survivor, Places.Camp.Off(-2f, 4f), Act.Idle);
                s.Zombies("m10", Places.Camp.Off(40f, 30f), 6, 6f);
            });
            m.Talk(m.L("Rosa", "Quieto ahí. ¿Quién te manda?"), m.L(Writer.You, "Nadie. Busco a mi mujer. Se la llevó Helix."),
                m.L("Rosa", "Palabras. ¿Oyes eso? Vienen del este. Ayúdanos y hablamos."));
            m.Add(new Clear { Goal = "Defiende el campamento", Group = "m10", Around = Places.Camp });
            m.Do(s => s.Order("rosa", Act.Idle), false);
            m.UseOn("Habla con Rosa", "rosa", Places.Camp, "hablar con Rosa");
            m.Talk(m.L("Rosa", "Te has ganado un sitio en el fuego. Pregunta."));
            m.UseOn("Habla con Tomás", "tomas", Places.Camp.Off(3f, 2f), "hablar con Tomás");
            m.Talk(m.L("Tomás", "A mi hermana la mordieron y no cambió. A los dos días vinieron a por ella."),
                m.L("Tomás", "Todos los que se llevan son así: gente que no se transforma. Los abren para copiarlo."));
            m.UseOn("Habla con Nuria", "nuria", Places.Camp.Off(-2f, 4f), "hablar con Nuria");
            m.Talk(m.L("Nuria", "Sus camiones salen de Harmony hacia el este. El laboratorio está en la costa."),
                m.L("Nuria", "Y vimos bajar a una mujer con una chaqueta y una mochila roja. Caminaba."),
                m.L(Writer.You, "Entonces puede que siga viva. Laura puede estar viva."));
            return m.Mission;
        }
    }
}
