namespace UltimoRefugio.Campaign
{
    /// <summary>Acto 4: el último viaje (misiones 16 a 18).</summary>
    internal static class Act4
    {
        public static Mission Airport()
        {
            var m = new Writer(16, "El aeropuerto", "Habla con Laura en el refugio").StartsAt(Places.RefugeLaura, "hablar con Laura");
            m.Mission.Setup = s =>
            {
                s.Actor("daniel", Role.Daniel, Places.RefugeDaniel, Act.Idle);
                s.Actor("marta", Role.Marta, Places.RefugeMarta, Act.Idle);
                s.Actor("laura", Role.Wife, Places.RefugeLaura, Act.Idle);
            };
            m.Do(s => { m.Mission.Setup(s); s.Vehicle("fuga", "granger", Places.RefugeCar); });
            m.Talk(m.L(Writer.Wife, "Salas no va a parar. Si nos quedamos, vendrán aquí y los matarán a todos."),
                m.L(Writer.Marta, "Hay un helicóptero de evacuación en el helipuerto del aeropuerto. Lo oí en la radio."),
                m.L(Writer.Daniel, "Nosotros nos quedamos a cerrar el camino. Vosotros, volad."));
            m.Use("Prepara el viaje", Places.RefugeCrate, "preparar el equipaje");
            m.Do(s => { s.Give("food_can", 3); s.Give("water_bottle", 3); s.Give("medkit", 1); s.Arm("WEAPON_CARBINERIFLE", 90); }, false);
            m.Do(s => { s.Actor("laura", Role.Wife, Places.RefugeCar.Off(2f, 0f), Act.Follow); s.Actor("bruno", Role.Dog, Places.RefugeCar.Off(3f, 0f), Act.Follow); });
            m.Add(new Board { Goal = "Sube al coche con Laura", Vehicle = "fuga" });
            m.Go("Consigue combustible en la gasolinera de Richman Glen", Places.FuelStop, 30f, true);
            m.Do(s => { s.Actor("laura", Role.Wife, Places.FuelStop.Off(3f, 0f), Act.Follow); s.Zombies("m16a", Places.FuelStop.Off(30f, 20f), 7, 8f); });
            m.Use("Recoge el combustible y los suministros", Places.FuelStop, "cargar el combustible", 6f);
            m.Do(s => { s.Give("fuel_can", 1); s.Zombies("m16b", new Spot(-1150f, -1600f, 4f), 8, 14f); s.Zombies("m16b", new Spot(-1030f, -2500f, 20f), 8, 14f); }, false);
            m.Talk(m.L(Writer.Wife, "Las carreteras están llenas. No pares por nada."));
            m.Go("Atraviesa las carreteras hasta el aeropuerto", Places.Terminal, 30f, true);
            m.Do(s => { s.Actor("laura", Role.Wife, Places.Terminal.Off(3f, 0f), Act.Follow); s.Actor("bruno", Role.Dog, Places.Terminal.Off(4f, 1f), Act.Follow); s.Zombies("m16c", Places.Terminal.Off(-30f, -25f), 8, 8f); });
            m.Go("Localiza el helicóptero", Places.Helipad.Off(8f, 8f), 8f, true);
            return m.Mission;
        }

        private static void AtHelipad(IStage s)
        {
            s.Vehicle("helo", "frogger", Places.Helipad);
            s.Actor("laura", Role.Wife, Places.Helipad.Off(4f, 3f), Act.Idle);
            s.Actor("bruno", Role.Dog, Places.Helipad.Off(5f, 4f), Act.Idle);
        }

        public static Mission LastHope()
        {
            var m = new Writer(17, "La última esperanza", "El helicóptero");
            m.Do(AtHelipad);
            m.Add(new Do(_ => { }, false) { Resume = Places.Helipad.Off(8f, 8f) });
            var wide = Places.Helipad.Off(14f, 14f, 5f);
            m.Scene(Places.Helipad.Off(3.5f, 4.5f))
                .Shot(2f, s => { s.Music(Mood.Hope); s.Clock(19); s.Camera(wide, Places.Helipad.Off(0f, 0f, 1.5f), 50f, wide.Off(-4f, -4f, -1f), 14f); })
                .Say(m.L(Writer.Wife, "Está entero. No me lo creo. Está entero."), s => { s.Order("laura", Act.Talk); s.Frame("laura", 45f, 3f, 0.6f, "player"); })
                .Say(m.L(Writer.You, "Sube. En una hora estaremos lejos de todo esto."))
                .Shot(3f, s => { s.Sound(Cue.Engine); s.Sound(Cue.Helicopter); s.Camera(Places.Helipad.Off(3f, 2f, 2f), Places.Helipad.Off(0f, 0f, 2f), 35f); })
                .Shot(2.5f, s => { s.Sound(Cue.Impact); s.Music(Mood.Horror); })
                .Say(m.L(Writer.You, "No arranca. El rotor está dañado. Le han quitado piezas."))
                .Say(m.L(Writer.Salas, "¿De verdad creíais que dejaba una puerta abierta?"), s => s.Sound(Cue.Static))
                .Shot(3f, s => { s.Sound(Cue.Siren); s.Sound(Cue.Zombies, Places.Runway); })
                .Say(m.L(Writer.Wife, "¿Oyes eso? Vienen. Vienen todos."), s => s.Order("laura", Act.Scared))
                .Shot(5f, s =>
                {
                    s.Camera(Places.Helipad.Off(2f, 2f, 3f), Places.Runway.Off(0f, 0f, 1f), 50f, Places.Helipad.Off(2f, 2f, 8f), 5f);
                    s.Sound(Cue.Scream);
                });
            m.Do(s =>
            {
                s.Order("laura", Act.Follow);
                s.Order("bruno", Act.Follow);
                s.Zombies("horda17", Places.Runway, 14, 15f);
                s.Zombies("horda17", Places.Helipad.Off(45f, 10f), 10, 10f);
                s.Zombies("horda17", Places.Helipad.Off(-10f, 50f), 10, 10f);
            });
            // Aparte y sin repetir: al reanudar no se vuelve a dar munición.
            m.Do(s => s.Arm("WEAPON_CARBINERIFLE", 60), false);
            m.Talk(m.L(Writer.You, "¡A la terminal! ¡Corre y no mires atrás!"));
            m.Go("Intenta abrir paso hacia la terminal", Places.Helipad.Off(30f, 30f), 8f);
            m.Talk(m.L(Writer.You, "Por aquí no se puede. ¡Atrás, atrás!"));
            m.Add(new Wait { Goal = "Aguanta junto a Laura", Seconds = 30f });
            m.Talk(m.L(Writer.Wife, "Por todos lados... Estamos rodeados."));
            return m.Mission;
        }

        public static Mission Silence()
        {
            var m = new Writer(18, "Silencio", "Silencio");
            m.Do(AtHelipad);
            m.Add(new Do(_ => { }, false) { Resume = Places.Helipad.Off(6f, 5f) });
            var me = Places.Helipad.Off(4.6f, 3.4f);
            var close = me.Off(2.5f, 2.5f, 1.4f);
            var scene = m.Scene();
            scene.Shot(1f, s => { s.Teleport(me); s.Music(Mood.Sad); s.Camera(close, me.Off(0f, 0f, 1.2f), 40f, close.Off(1f, 1f, 0.6f), 12f); })
                .Shot(3f, s =>
                {
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * 0.785f;
                        var at = me.Off(9f * (float)System.Math.Cos(angle), 9f * (float)System.Math.Sin(angle));
                        s.Actor("final" + i, Role.Intruder, at, Act.Idle);
                        s.Order("final" + i, Act.Attack, me);
                    }
                    s.Sound(Cue.Zombies, me);
                })
                .Say(m.L(Writer.Wife, "Mírame a mí. No a ellos. A mí."), s => { s.Order("laura", Act.Hug); s.PlayerAct(Act.Hug); s.Frame("laura", 40f, 3f, 0.8f, "player"); })
                .Say(m.L(Writer.You, "Te encontré."))
                .Say(m.L(Writer.Wife, "Me encontraste. ...Bruno, vete. ¡Vete!"), s => s.Order("bruno", Act.Flee, Places.Runway.Off(-180f, -90f)))
                .Shot(3f, s => { s.Sound(Cue.Scream); s.Sound(Cue.Heartbeat); s.Order("laura", Act.Dead); s.PlayerAct(Act.Dead); })
                .Shot(7f, s => { s.Sound(Cue.Bark); s.Follow("bruno", 6f, 2f); })
                .Shot(9f, s =>
                {
                    s.Camera(Places.Runway.Off(0f, 0f, 30f), Places.Runway.Off(-100f, -50f, 0f), 50f, new Spot(-900f, -2300f, 320f), 9f);
                    s.Sound(Cue.Siren); s.Sound(Cue.Zombies);
                })
                .Shot(8f, s => { s.Camera(new Spot(-900f, -2300f, 320f), new Spot(-200f, -800f, 60f), 60f, new Spot(-850f, -2200f, 420f), 8f); s.Sound(Cue.Helicopter); })
                .Shot(2f, s => s.Black(true, 1800))
                .Shot(6f, s => { s.Music(Mood.Credits); s.Title("GTA V – DEAD CITY", "Fin de la campaña", 6f); })
                .Shot(4f, s => s.Title("Reparto", "Tú · Laura · Daniel · Marta · Dr. Víctor Salas · Bruno", 4f))
                .Shot(4f, s => s.Title("Último Refugio", "Una historia de supervivencia en Los Santos", 4f))
                .Shot(4f, s => s.Title("Gracias por jugar", "Bruno sigue ahí fuera", 4f));
            m.Do(s =>
            {
                s.ClearCast();
                s.Black(true, 0);
                s.PlayerAct(Act.Idle);
                s.Music(Mood.None);
                s.Teleport(Places.RefugeGate);
                s.Clock(8);
                s.Black(false, 2000);
                s.Notice("Campaña terminada. Puedes seguir explorando el mundo.");
            }, false);
            return m.Mission;
        }
    }
}
