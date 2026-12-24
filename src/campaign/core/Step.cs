using System;

namespace UltimoRefugio.Campaign
{
    /// <summary>Un paso de misión. <see cref="Update"/> devuelve verdadero cuando se ha cumplido.</summary>
    internal abstract class Step
    {
        /// <summary>Texto del objetivo visible; nulo deja la pantalla limpia.</summary>
        public string Goal;

        /// <summary>Marcador del mapa; nulo si no hace falta.</summary>
        public Spot? Mark;

        /// <summary>Si no es nulo, aquí se reanuda tras morir o recargar, devolviendo al jugador a este punto.</summary>
        public Spot? Resume;

        /// <summary>Se vuelve a ejecutar al reanudar, para rehacer el reparto anterior al punto de control.</summary>
        public virtual bool Replay => false;

        public virtual void Enter(IStage stage)
        {
            stage.Objective(Goal);
            stage.Marker(Mark);
        }

        public abstract bool Update(IStage stage);

        /// <summary>Lo ya hecho dentro del paso, para guardarlo; cero si no lleva cuenta.</summary>
        public virtual int Partial => 0;

        /// <summary>Tras <see cref="Enter"/>, devuelve lo que ya estaba hecho.</summary>
        public virtual void Recover(IStage stage, int done) { }

        /// <summary>Lo que hay que dejar hecho si el jugador salta el objetivo desde el menú.</summary>
        public virtual void Skip(IStage stage) { }
    }

    /// <summary>Orden instantánea (reparto, objetos, hora...).</summary>
    internal sealed class Do : Step
    {
        private readonly Action<IStage> _order;
        private readonly bool _replay;

        public Do(Action<IStage> order, bool replay = true) { _order = order; _replay = replay; }

        public override bool Replay => _replay;

        public override void Enter(IStage stage) => _order(stage);

        public override bool Update(IStage stage) => true;
    }

    /// <summary>Llegar a un sitio.</summary>
    internal sealed class Go : Step
    {
        public Spot To;
        public float Radius = 6f;

        public override void Skip(IStage stage) => stage.Teleport(To);

        // En plano: la altura de los sitios es aproximada.
        public override bool Update(IStage stage)
        {
            var to = stage.Settle(To);
            stage.Marker(to);
            return stage.Player.Flat(to) <= Radius && System.Math.Abs(stage.Player.Z - to.Z) < 40f;
        }
    }

    /// <summary>Acción con el botón de actuar junto a un punto o un personaje.</summary>
    internal sealed class Use : Step
    {
        public Spot At;
        public string Actor;
        public string Prompt;
        public float Radius = 2.5f;

        public override bool Update(IStage stage)
        {
            if (Actor != null)
            {
                stage.Marker(stage.WhereIs(Actor));
                return stage.UsePressed(stage.WhereIs(Actor), Prompt, Radius);
            }
            var at = stage.Settle(At);
            stage.Marker(at);
            return stage.UsePressed(at, Prompt, Radius);
        }
    }

    /// <summary>Varios puntos que registrar, en cualquier orden; cada uno con su frase.</summary>
    internal sealed class Search : Step
    {
        public sealed class Clue
        {
            public Spot At;
            public string Prompt, LineId, Speaker, Text;
        }

        public Clue[] Clues;
        public float Radius = 2.5f;
        private bool[] _done;

        public override void Enter(IStage stage)
        {
            _done = new bool[Clues.Length];
            stage.Objective(Goal + " (0/" + Clues.Length + ")");
            stage.Marker(Clues[0].At);
        }

        public override int Partial
        {
            get
            {
                int mask = 0;
                for (int i = 0; _done != null && i < _done.Length; i++)
                    if (_done[i]) mask |= 1 << i;
                return mask;
            }
        }

        public override void Recover(IStage stage, int done)
        {
            for (int i = 0; i < Clues.Length; i++) _done[i] = (done & 1 << i) != 0;
            stage.Objective(Goal + " (" + Found() + "/" + Clues.Length + ")");
        }

        private int Found()
        {
            int found = 0;
            foreach (var done in _done) if (done) found++;
            return found;
        }

        public override bool Update(IStage stage)
        {
            int next = Nearest(stage.Player);
            if (next < 0) return true;
            var clue = Clues[next];
            var at = stage.Settle(clue.At);
            stage.Marker(at);
            if (!stage.UsePressed(at, clue.Prompt, Radius)) return false;
            _done[next] = true;
            if (clue.Text != null) stage.Say(clue.LineId, clue.Speaker, clue.Text, Reading.Seconds(clue.Text));
            int found = Found();
            stage.Objective(Goal + " (" + found + "/" + Clues.Length + ")");
            return found == Clues.Length;
        }

        private int Nearest(Spot player)
        {
            int best = -1;
            for (int i = 0; i < Clues.Length; i++)
                if (!_done[i] && (best < 0 || Clues[i].At.Distance(player) < Clues[best].At.Distance(player))) best = i;
            return best;
        }
    }

    /// <summary>Conversación: frases seguidas; el botón de saltar pasa a la siguiente.</summary>
    internal sealed class Talk : Step
    {
        public Line[] Lines;
        private int _index;
        private float _until;

        public override void Enter(IStage stage)
        {
            base.Enter(stage);
            _index = -1;
            _until = 0f;
        }

        public override bool Update(IStage stage)
        {
            if (_index >= 0 && stage.Now < _until && !stage.SkipRequested()) return false;
            if (++_index >= Lines.Length) return true;
            var line = Lines[_index];
            float seconds = Reading.Seconds(line.Text);
            _until = stage.Now + seconds;
            stage.Say(line.Id, line.Speaker, line.Text, seconds);
            return false;
        }
    }

    /// <summary>Aguantar un tiempo.</summary>
    internal sealed class Wait : Step
    {
        public float Seconds;
        private float _until;

        public override void Enter(IStage stage)
        {
            base.Enter(stage);
            _until = stage.Now + Seconds;
        }

        public override bool Update(IStage stage) => stage.Now >= _until;
    }

    /// <summary>Alejarse de un sitio.</summary>
    internal sealed class Escape : Step
    {
        public Spot From;
        public float Distance;

        public override void Enter(IStage stage)
        {
            base.Enter(stage);
            stage.Marker(From);
        }

        public override bool Update(IStage stage) => stage.Player.Flat(From) >= Distance;
    }

    /// <summary>Acabar con un grupo, o dejarlo atrás.</summary>
    internal sealed class Clear : Step
    {
        public string Group;
        public Spot Around;
        public float LeaveAt = 150f;

        public override void Enter(IStage stage)
        {
            base.Enter(stage);
            stage.Marker(Around);
        }

        public override bool Update(IStage stage) =>
            stage.HostilesCleared(Group) || stage.Player.Flat(Around) >= LeaveAt;
    }

    /// <summary>Un vehículo que no llega a existir teniéndolo cerca no puede dejar la misión sin salida.</summary>
    internal sealed class Absence
    {
        private const float Near = 100f, Patience = 20f;
        private float _since = -1f;

        public void Reset() => _since = -1f;

        public bool GivenUp(IStage stage, string vehicle)
        {
            if (stage.Exists(vehicle) || stage.Player.Flat(stage.WhereIs(vehicle)) >= Near) { Reset(); return false; }
            if (_since < 0f) _since = stage.Now;
            return stage.Now - _since >= Patience;
        }
    }

    /// <summary>Subir a un vehículo de la campaña.</summary>
    internal sealed class Board : Step
    {
        public string Vehicle;
        private readonly Absence _absence = new Absence();

        public override void Enter(IStage stage)
        {
            _absence.Reset();
            stage.Objective(Goal);
            stage.Marker(stage.WhereIs(Vehicle));
        }

        public override bool Update(IStage stage)
        {
            stage.Marker(stage.WhereIs(Vehicle));
            if (stage.PlayerIn(Vehicle)) return true;
            if (!_absence.GivenUp(stage, Vehicle)) return false;
            stage.Notice("El vehículo no está disponible: sigue sin él.");
            return true;
        }
    }

    /// <summary>Viaje de pasajero: conduce otro. Saltar (o tardar demasiado) te deja en destino.</summary>
    internal sealed class Ride : Step
    {
        public string Vehicle;
        public Spot To;
        public float Speed = 20f, Timeout = 240f;
        private float _until, _arrival;

        public override void Skip(IStage stage) => Arrive(stage);

        // El vehículo llega contigo, a tu lado: si se quedara atrás, nadie crea otro en destino.
        private void Arrive(IStage stage)
        {
            stage.Teleport(To);
            stage.Bring(Vehicle, To.Off(3.5f, 0f));
        }

        public override void Enter(IStage stage)
        {
            base.Enter(stage);
            _arrival = 0f;
            _until = stage.Now + Timeout;
            stage.Drive(Vehicle, To, Speed);
        }

        public override bool Update(IStage stage)
        {
            // Se frena antes de dar por hecho el viaje: la misión siguiente puede retirar al conductor.
            if (_arrival > 0f) return stage.Now >= _arrival;
            // Sin vehículo no hay viaje que esperar: directo al destino.
            if (stage.Exists(Vehicle))
            {
                if (stage.WhereIs(Vehicle).Flat(To) < 30f)
                {
                    stage.Drive(Vehicle, To, 0f);
                    _arrival = stage.Now + 2f;
                    return false;
                }
                if (stage.Now < _until && !stage.SkipRequested()) return false;
            }
            stage.Black(true, 0);
            Arrive(stage);
            stage.Black(false, 1500);
            return true;
        }
    }

    /// <summary>Seguir a un vehículo hasta su destino sin perderlo ni pegarse.</summary>
    internal sealed class Tail : Step
    {
        public string Vehicle;
        public Spot To;
        public float Lose = 220f, Speed = 14f, Timeout = 480f;
        private float _until;
        private bool _waiting;
        private readonly Absence _absence = new Absence();

        public override void Skip(IStage stage) => stage.Teleport(To);

        public override void Enter(IStage stage)
        {
            stage.Objective(Goal);
            _absence.Reset();
            _waiting = false;
            _until = stage.Now + Timeout;
            stage.Drive(Vehicle, To, Speed);
        }

        public override bool Update(IStage stage)
        {
            // Un convoy atascado no puede dejar la misión sin salida.
            if (stage.Now >= _until || _absence.GivenUp(stage, Vehicle))
            {
                stage.Teleport(To);
                return true;
            }
            var at = stage.WhereIs(Vehicle);
            stage.Marker(at);
            float gap = stage.Player.Flat(at);
            // Perderlo no corta la misión: el convoy se detiene y espera a que lo alcances.
            // Con margen: en el límite no puede estar parando y arrancando.
            _waiting = gap > (_waiting ? Lose - 60f : Lose);
            stage.Drive(Vehicle, To, _waiting ? 0f : Speed);
            return at.Flat(To) < 25f && gap < 90f;
        }
    }
}
