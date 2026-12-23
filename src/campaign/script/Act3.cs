namespace UltimoRefugio.Campaign
{
    /// <summary>Acto 3: la verdad (misiones 11 a 15).</summary>
    internal static class Act3
    {
        private static void AtRefuge(IStage s)
        {
            s.Actor("daniel", Role.Daniel, Places.RefugeDaniel, Act.Idle);
            s.Actor("marta", Role.Marta, Places.RefugeMarta, Act.Idle);
        }

        public static Mission Convoy()
        {
            var m = new Writer(11, "El convoy", "Habla con Daniel: hay un convoy en ruta").StartsAt(Places.RefugeDaniel, "hablar con Daniel");
            m.Mission.Setup = AtRefuge;
            m.Do(s => { AtRefuge(s); s.Vehicle("furgo", "sandking", Places.RefugeCar); });
            m.Talk(m.L(Writer.Daniel, "Nuria avisó por radio: un camión de Helix sale hoy de Harmony."),
                m.L(Writer.Daniel, "Síguelo de lejos. Si te ven, se acabó."));
            m.Go("Encuentra el convoy en Harmony", Places.ConvoyStart.Off(-45f, 0f), 30f, true);
            m.Do(s =>
            {
                s.Vehicle("convoy", "barracks", Places.ConvoyStart);
                s.Actor("chofer", Role.Guard, Places.ConvoyStart.Off(3f, 2f), Act.Idle);
                s.Actor("escolta", Role.Guard, Places.ConvoyStart.Off(4f, -2f), Act.Idle);
                s.Seat("chofer", "convoy", -1);
                s.Seat("escolta", "convoy", 0);
            });
            m.Add(new Tail { Goal = "Sigue al camión sin perderlo", Vehicle = "convoy", To = Places.ConvoyEnd, Speed = 14f });
            m.Do(s => { s.Guards("control11", Places.ConvoyEnd.Off(8f, 6f), 3, 4f); });
            m.Add(new Clear { Goal = "Reduce a la escolta del control", Group = "control11", Around = Places.ConvoyEnd });
            m.Do(s => s.Actor("herido", Role.Guard, Places.ConvoyEnd.Off(6f, 2f), Act.LieDown));
            m.UseOn("Interroga al conductor herido", "herido", Places.ConvoyEnd.Off(6f, 2f), "interrogar al herido");
            m.Talk(m.L("Guardia herido", "No me mates... yo solo conduzco. Llevamos material al complejo Helix."),
                m.L(Writer.You, "¿Dónde?"),
                m.L("Guardia herido", "La costa este, pasado Grand Senora. El complejo Helix, en los antiguos laboratorios Humane. Nadie sale de ahí."),
                m.L(Writer.You, "Yo voy a sacar a alguien."));
            return m.Mission;
        }

        public static Mission Immune()
        {
            var m = new Writer(12, "Inmune", "Marta ha descifrado algo: habla con ella").StartsAt(Places.RefugeMarta, "hablar con Marta");
            m.Mission.Setup = AtRefuge;
            m.Do(s => { AtRefuge(s); s.Vehicle("furgo", "sandking", Places.RefugeCar); });
            m.Talk(m.L(Writer.Marta, "El camión llevaba una tarjeta de acceso. Helix ha montado un puesto de datos en el 24/7 de la autopista de Senora."),
                m.L(Writer.Marta, "Allí guardan los expedientes. Sácalos antes de que los borren."));
            m.Go("Ve al 24/7 de Senora, el puesto de datos de Helix", new Spot(2685.2f, 3281f, 54.2f), 18f, true);
            m.Do(s => { s.Guards("guardas12", Places.ConvoyPost, 3, 8f); s.Prop("terminal", "prop_laptop_01a", Places.ConvoyPost.Off(0f, 0f, 0.8f)); });
            m.Add(new Clear { Goal = "Despeja el puesto", Group = "guardas12", Around = Places.ConvoyPost });
            m.Use("Accede a la información confidencial", Places.ConvoyPost, "descargar los expedientes");
            m.Clue("Revisa la documentación médica",
                m.Found(Places.ConvoyPost.Off(2f, 1f), "leer el expediente", m.L("Expediente", "«Sujeto 17. Laura. Mordedura en antebrazo. Sin conversión en 21 días.»")),
                m.Found(Places.ConvoyPost.Off(-2f, 1f), "leer la orden", m.L("Orden", "«Sujeto 17 con vida. Extracciones diarias. No trasladar sin autorización del Dr. Salas.»")));
            m.Scene(Places.ConvoyPost)
                .Shot(2f, s => { s.Music(Mood.Sad); s.PlayerAct(Act.Cry); s.Camera(Places.ConvoyPost.Off(1f, 3f, 1.7f), Places.ConvoyPost.Off(0f, 0f, 1.2f), 30f, Places.ConvoyPost.Off(0.5f, 1.6f, 1.6f), 14f); })
                .Say(m.L(Writer.You, "Es inmune. La mordieron para salvarme... y no cambió."))
                .Say(m.L(Writer.You, "Está viva. Todo este tiempo ha estado viva."))
                .Say(m.L(Writer.You, "Y la están desangrando como a un animal de laboratorio."), s => s.Sound(Cue.Heartbeat))
                .Say(m.L(Writer.You, "Se acabó tener miedo. Voy a entrar ahí."), s => { s.PlayerAct(Act.Idle); s.Music(Mood.Tension); });
            return m.Mission;
        }

        public static Mission Laboratory()
        {
            var m = new Writer(13, "El laboratorio", "Prepara el asalto: habla con Daniel").StartsAt(Places.RefugeDaniel, "hablar con Daniel");
            m.Mission.Setup = AtRefuge;
            m.Do(s => { AtRefuge(s); s.Vehicle("furgo", "sandking", Places.RefugeCar); });
            m.Talk(m.L(Writer.Daniel, "Yo perdí a mi hermano por no volver a por él. Tú no vas a dejar a nadie."),
                m.L(Writer.Daniel, "Toma. Guardé esto para un día que mereciera la pena."));
            m.Do(s => { s.Arm("WEAPON_CARBINERIFLE", 180); s.Give("medkit", 2); }, false);
            m.Go("Llega a las instalaciones científicas", Places.LabApproach, 25f, true);
            m.Do(s => s.Guards("porton", Places.LabGate.Off(10f, 0f), 3, 6f));
            m.Talk(m.L(Writer.You, "Guardias en el portón. Puedo rodearlo o abrirme paso."));
            m.Go("Encuentra una entrada", Places.LabYard, 14f, true);
            m.Do(s => s.Guards("patio", Places.LabYard.Off(25f, -5f), 4, 8f));
            m.Go("Infíltrate hasta el edificio principal", Places.LabDoor, 14f, true);
            m.Use("Entra en el edificio", Places.LabDoor, "forzar la entrada", 4f);
            m.Do(s => s.Teleport(Places.LabOffice), false);
            m.Checkpoint(Places.LabOffice);
            m.Do(s =>
            {
                s.Actor("cientifico1", Role.Scientist, Places.LabOffice.Off(2f, 1f), Act.Work);
                s.Actor("cientifico2", Role.Scientist, Places.LabOffice.Off(-2f, 2f), Act.Scared);
            });
            m.Use("Registra el despacho", Places.LabOffice, "registrar el despacho");
            m.Talk(m.L("Científico", "¡No dispare! Solo analizo muestras."),
                m.L("Científico", "El virus salió de aquí: un tratamiento de regeneración. Falló en el primer paciente."),
                m.L("Científico", "Salas cree que la sangre de los inmunes dará una cura... que Helix pueda vender."),
                m.L(Writer.You, "¿Dónde está la mujer? Sujeto 17."),
                m.L("Científico", "Sala de extracción. Al fondo, pasado el pabellón."));
            m.Do(s =>
            {
                s.Actor("paciente1", Role.Patient, Places.LabWard.Off(2f, 2f), Act.LieDown);
                s.Actor("paciente2", Role.Patient, Places.LabWard.Off(-2f, 2f), Act.Sit);
                s.Guards("pabellon", Places.LabWard.Off(-10f, -6f), 3, 5f);
            });
            m.Use("Cruza la esclusa", Places.LabOffice, "usar la tarjeta del científico", 4f);
            m.Do(s => s.Teleport(Places.LabWard.Off(4f, 0f)), false);
            m.Checkpoint(Places.LabWard.Off(4f, 0f));
            m.Clue("Explora las salas de experimentación",
                m.Found(Places.LabWard, "leer el diario del proyecto", m.L("Diario", "«Proyecto Génesis. Ensayo 3: los muertos caminan. Sellar el ala B.»")),
                m.Found(Places.LabWard.Off(2f, 2f), "hablar con el paciente", m.L("Paciente", "Ella nos daba ánimos. Decía que su marido vendría. ¿Eres tú?")));
            m.Go("Localiza a Laura", Places.LabCell.Off(0f, 3f), 4f, true);
            return m.Mission;
        }

        public static Mission Reunion()
        {
            var m = new Writer(14, "Reencuentro", "La sala de extracción");
            m.Do(s => { s.Actor("laura", Role.Wife, Places.LabCell, Act.LieDown); s.Actor("bruno", Role.Dog, Places.LabCell.Off(2f, 4f), Act.Idle); });
            m.Add(new Do(_ => { }, false) { Resume = Places.LabCell.Off(0f, 3f) });
            m.UseOn("Libera a Laura", "laura", Places.LabCell, "soltar las correas");
            m.Scene(Places.LabCell.Off(0f, 1.5f).Face(180f))
                .Shot(2f, s => { s.Music(Mood.Hope); s.Frame("laura", 40f, 2.5f, 1f, "player"); s.Order("laura", Act.Cry); })
                .Say(m.L(Writer.Wife, "¿Eres tú? ...No. Otra vez estoy soñando."))
                .Say(m.L(Writer.You, "Soy yo. Estoy aquí. He venido a por ti."), s => { s.Order("laura", Act.Idle); s.PlayerAct(Act.Idle); })
                .Shot(5f, s => { s.Order("laura", Act.Hug); s.PlayerAct(Act.Hug); s.Order("bruno", Act.Follow); s.Sound(Cue.Bark); })
                .Say(m.L(Writer.Wife, "Te dejé en el suelo. Creí que habías muerto por mi culpa."), s => { s.Order("laura", Act.Talk); s.PlayerAct(Act.Idle); })
                .Say(m.L(Writer.You, "Leí tu nota. Me mantuvo en pie."))
                .Say(m.L(Writer.Wife, "Salí a pedir ayuda. Me mordieron en la calle, junto a la parada del autobús."))
                .Say(m.L(Writer.Wife, "Esperé a convertirme. Pasó un día, luego otro. Bruno no se separó de mí hasta que me subieron al camión."))
                .Say(m.L(Writer.Wife, "En la evacuación me hicieron un análisis. El hombre de bata sonrió. Entonces supe que era mala señal."))
                .Say(m.L(Writer.Salas, "Conmovedor. Pero ese brazo vale más que toda la ciudad."), s =>
                {
                    s.Actor("salas", Role.Director, Places.LabCell.Off(0f, 5f).Face(180f), Act.Idle);
                    s.Frame("salas", 35f, 2.5f, 0.5f);
                    s.Music(Mood.Tension);
                })
                .Say(m.L(Writer.Salas, "Cierren el complejo. El sujeto 17 no sale. Del acompañante pueden prescindir."), s => s.Sound(Cue.Alarm))
                .Say(m.L(Writer.Wife, "No van a dejarnos marchar nunca."), s => s.Frame("laura", 40f, 2.5f, 0.6f, "player"))
                .Say(m.L(Writer.You, "No pienso pedirles permiso."));
            m.Do(s => s.Remove("salas"), false);
            return m.Mission;
        }

        public static Mission Flight()
        {
            var m = new Writer(15, "La huida", "Escapa");
            m.Do(s =>
            {
                s.Actor("laura", Role.Wife, Places.LabCell.Off(1f, 1f), Act.Follow);
                s.Actor("bruno", Role.Dog, Places.LabCell.Off(2f, 2f), Act.Follow);
                s.Vehicle("fuga", "granger", Places.LabCar);
                s.Music(Mood.Tension);
                s.Sound(Cue.Alarm);
            });
            m.Add(new Do(_ => { }, false) { Resume = Places.LabCell.Off(0f, 3f) });
            m.Do(s => s.Guards("huida1", Places.LabWard.Off(12f, 8f), 3, 5f));
            m.Use("Sal del pabellón", Places.LabWard, "abrir la esclusa de salida", 4f);
            m.Do(s => s.Teleport(Places.LabDoor), false);
            m.Checkpoint(Places.LabDoor);
            m.Do(s => { s.Guards("huida2", Places.LabYard.Off(0f, 14f), 4, 8f); s.Zombies("brecha", Places.LabYard.Off(30f, -30f), 10, 10f); s.Sound(Cue.Siren); });
            m.Talk(m.L(Writer.Wife, "¡Han abierto el ala B! ¡Los han soltado!"));
            m.Go("Atraviesa las zonas de seguridad", Places.LabExit, 10f, true);
            m.Do(s => s.Zombies("brecha", Places.LabExit.Off(25f, 20f), 5, 6f));
            m.Add(new Board { Goal = "Llega al vehículo", Vehicle = "fuga" });
            m.Add(new Escape { Goal = "Huye del complejo con Laura y Bruno", From = Places.LabYard, Distance = 500f });
            m.Talk(m.L(Writer.Wife, "Lo conseguimos... lo conseguimos."),
                m.L(Writer.You, "Todavía no. Van a buscarte por toda la ciudad."));
            m.Go("Lleva a Laura al refugio", Places.RefugeCar, 30f);
            m.Do(s => { s.Remove("bruno"); s.Remove("laura"); s.Music(Mood.Calm); }, false);
            return m.Mission;
        }
    }
}
