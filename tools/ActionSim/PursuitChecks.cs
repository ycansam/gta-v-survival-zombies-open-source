using System;
using UltimoRefugio.Config;
using UltimoRefugio.Infected;

namespace ActionSim
{
    internal static class PursuitChecks
    {
        private const int Step = 500;

        public static void Run(Action<bool, string> check)
        {
            Climb(check);
            High(check);
            Tire(check);
            Blast(check);
        }

        // Pasa el reloj por el vigilante; la posición depende del segundo.
        private static void Play(ClimbWatch watch, int from, int to,
            Func<float, (float Hunter, float Prey, float Flat, float Speed)> at, bool gripped = false)
        {
            for (int now = from; now <= to; now += Step)
            {
                var s = at(now / 1000f);
                watch.Update(now, s.Hunter, s.Prey, s.Flat, s.Speed, gripped);
            }
        }

        private static (float, float, float, float) Roof(float t) => (0f, 6f, 3f, 0f);
        private static (float, float, float, float) Flat(float t) => (0f, 0f, 3f, 0f);

        private static void Climb(Action<bool, string> check)
        {
            var w = new ClimbWatch();
            Play(w, 0, 3000, Roof);
            check(w.StuckMs(3000) == 3000, "tejado: 3 s atascado a los 3 s");
            Play(w, 3500, 20000, Roof);
            check(w.StuckMs(20000) >= PursuitSettings.UnreachableMs, "tejado: inalcanzable a los 20 s");

            w = new ClimbWatch();
            bool gave = false;
            for (int now = 0; now <= 60000; now += Step)
            {
                w.Update(now, now / 2000f, 30f, 10f, 1f, false);
                gave |= w.StuckMs(now) >= PursuitSettings.UnreachableMs;
            }
            check(!gave, "escaleras: subiendo no se rinde");

            w = new ClimbWatch();
            gave = false;
            for (int now = 0; now <= 60000; now += Step)
            {
                w.Update(now, now / 1000f, now / 1000f + 8f, 10f, 2f, false);
                gave |= w.StuckMs(now) >= PursuitSettings.UnreachableMs;
            }
            check(!gave, "cuesta: subiendo los dos no se rinde");

            w = new ClimbWatch();
            Play(w, 0, 30000, Flat);
            check(w.StuckMs(30000) == 0, "llano: nunca cuenta");

            w = new ClimbWatch();
            Play(w, 0, 30000, Roof, true);
            check(w.StuckMs(30000) == 0, "agarrado: nunca cuenta");

            w = new ClimbWatch();
            Play(w, 0, 20000, t => (t % 2f < 1f ? 0.5f : -0.5f, 6f, 3f, 1f));
            check(w.StuckMs(20000) >= PursuitSettings.UnreachableMs, "tejado con vaivén: se rinde");

            w = new ClimbWatch();
            Play(w, 0, 5000, Roof);
            Play(w, 5500, 7000, Flat);
            Play(w, 7500, 10000, Roof);
            check(w.StuckMs(10000) == 10000, "corte de 2 s: no reinicia");

            w = new ClimbWatch();
            Play(w, 0, 5000, Roof);
            Play(w, 5500, 8000, Flat);
            Play(w, 8500, 10000, Roof);
            check(w.StuckMs(10000) == 1500, "corte de 3 s: reinicia");

            w = new ClimbWatch();
            Play(w, 0, 15000, Roof);
            w.Noise(15000);
            Play(w, 15500, 34500, Roof);
            check(w.StuckMs(34500) < PursuitSettings.UnreachableMs, "ruido a los 15 s: a los 34,5 sigue");
            Play(w, 35000, 35000, Roof);
            check(w.StuckMs(35000) >= PursuitSettings.UnreachableMs, "ruido a los 15 s: se rinde a los 35");

            w = new ClimbWatch();
            Play(w, 0, 20000, t => (6f, 0f, 3f, 0f));
            check(w.StuckMs(20000) >= PursuitSettings.UnreachableMs, "presa abajo y cazador quieto: se rinde");
        }

        private static void High(Action<bool, string> check)
        {
            HighGround Declared()
            {
                var high = new HighGround();
                high.Declare(1000, 0f, 0f, 10f);
                return high;
            }
            var h = Declared();
            check(h.Refuses(4f, 10f), "alto: rechaza a los de abajo");
            check(!h.Refuses(9.5f, 10f), "alto: no rechaza a los que están al nivel");
            h.Follow(2000, 1f, 1f, 10f, 0, true);
            check(h.Refuses(4f, 10f), "alto: quieto y callado sigue igual");
            h.Follow(1000 + PursuitSettings.RefuseMs + 1, 0f, 0f, 10f, 0, true);
            check(!h.Refuses(4f, 10f), "alto: caduca");
            h = Declared();
            h.Follow(2000, 0f, 0f, 8f, 0, true);
            check(!h.Refuses(0f, 8f), "alto: al bajar se olvida");
            h = Declared();
            h.Follow(2000, 61f, 0f, 10f, 0, true);
            check(!h.Refuses(4f, 10f), "alto: al alejarse se olvida");
            h = Declared();
            h.Follow(2000, 0f, 0f, 10f, 1500, true);
            check(!h.Refuses(4f, 10f), "alto: un ruido fuerte lo borra");
            h = Declared();
            h.Follow(2000, 0f, 0f, 10f, 0, false);
            check(!h.Refuses(4f, 10f), "alto: subir a un vehículo lo borra");
            h = Declared();
            h.Reached(2000);
            check(!h.Refuses(4f, 10f), "alto: si alguien llega se borra");
            check(!h.Declare(6000, 0f, 0f, 10f), "alto: no se declara si alguien llegó hace menos de 5 s");
            check(h.Declare(7000, 0f, 0f, 10f), "alto: pasados 5 s sí");
        }

        private static void Tire(Action<bool, string> check)
        {
            var s = new Stamina(0);
            bool early = false;
            for (int now = 0; now < 25000; now += Step) early |= s.Update(now, true, 20f);
            check(!early, "aguante: antes de 25 s no se cansa");
            check(s.Update(25000, true, 20f), "aguante: cansado a los 25 s");
            check(s.Update(34500, false, 20f), "aguante: sigue cansado casi 10 s");
            check(!s.Update(35000, true, 20f), "aguante: se recupera a los 10 s");

            s = new Stamina(0);
            bool tired = false;
            for (int now = 0; now <= 60000; now += Step) tired |= s.Update(now, true, 5f);
            check(!tired, "aguante: a 5 m no se cansa");
        }

        private static void Blast(Action<bool, string> check)
        {
            var random = new Random(7);
            float worst = 0f;
            int most = 0;
            bool all = true;
            for (int i = 0; i < 200; i++)
            {
                float px = (float)(random.NextDouble() * 296 - 148), py = (float)(random.NextDouble() * 296 - 148),
                    pz = (float)(random.NextDouble() * 296 - 148);
                int queries = 0;
                all &= BlastFinder.Locate((x0, y0, z0, x1, y1, z1) =>
                {
                    queries++;
                    return px >= x0 && px <= x1 && py >= y0 && py <= y1 && pz >= z0 && pz <= z1;
                }, 0f, 0f, 0f, PursuitSettings.BlastWatch, out float x, out float y, out float z);
                worst = Math.Max(worst, Math.Max(Math.Abs(x - px), Math.Max(Math.Abs(y - py), Math.Abs(z - pz))));
                most = Math.Max(most, queries);
            }
            check(all && worst < 1.5f, $"explosión: error por eje {worst:0.00} m");
            check(most <= 25, $"explosión: {most} consultas");
            check(!BlastFinder.Locate((a, b, c, d, e, f) => false, 0f, 0f, 0f, 150f, out _, out _, out _), "explosión: caja vacía");
        }
    }
}
