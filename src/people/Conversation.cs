using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Native;
using UltimoRefugio.Menus;
using UltimoRefugio.Resources;
using UltimoRefugio.Survivors;

namespace UltimoRefugio.People
{
    /// <summary>Diálogo con un personaje: preguntas, encargo y despedida.</summary>
    internal sealed class Conversation
    {
        private const int LineLength = 62;

        private readonly HashSet<string> _done = new HashSet<string>();
        private readonly HashSet<string> _heard = new HashSet<string>();
        private readonly Panel _panel = new Panel();
        private readonly Inventory _inventory;
        private readonly Community _community;
        private Person _person;
        private Ped _ped;
        private string _reply;
        private int _rumor;
        private bool _asked;

        public Conversation(Inventory inventory, Community community)
        {
            _inventory = inventory;
            _community = community;
        }

        public bool IsOpen => _person != null;

        public string SaveLine => "favors=" + string.Join(",", _done);

        public void Restore(IEnumerable<string> done) => _done.UnionWith(done);

        /// <summary>Encargos que ya te han pedido, para el registro de misiones.</summary>
        public string HeardLine => "favors_heard=" + string.Join(",", _heard);

        public void RestoreHeard(IEnumerable<string> heard) => _heard.UnionWith(heard);

        public IEnumerable<Person> Pending => Cast.All.Where(p => p.Favor != null && _heard.Contains(p.Name) && !_done.Contains(p.Name));

        public IEnumerable<Person> Completed => Cast.All.Where(p => _done.Contains(p.Name));

        public void Open(Person person, Ped ped)
        {
            _person = person;
            _ped = ped;
            _asked = false;
            _panel.Reset();
            _reply = _done.Contains(person.Name) ? person.Friend : person.Greeting;
            ped.Task.ClearAll();
            Function.Call(Hash.TASK_TURN_PED_TO_FACE_ENTITY, ped, Game.Player.Character, 4000);
        }

        /// <summary>Verdadero si se ha entregado un encargo y hay que guardar.</summary>
        public bool Update()
        {
            Function.Call(Hash.DISABLE_ALL_CONTROL_ACTIONS, 0);
            if (!_ped.Exists() || _ped.IsDead)
            {
                Close();
                return false;
            }
            bool pending = !_done.Contains(_person.Name);
            var favor = _person.Favor;
            var rows = new[]
            {
                "¿Quién eres?", "¿Qué se cuenta por aquí?",
                !pending ? "¿Cómo va todo?" : _asked ? $"Entregar {favor.Amount} de {favor.Wants.ToString().ToLower()}" : "¿Necesitas algo?",
                "Adiós",
            };
            _panel.Navigate(rows.Length);
            _panel.Draw($"{_person.Name} - {_person.Role}", rows, Wrap(_reply));
            if (Panel.Cancelled) Close();
            if (!IsOpen || !Panel.Accepted) return false;
            switch (_panel.Selected)
            {
                case 0: _reply = _person.About; break;
                case 1: _reply = _person.Rumors[_rumor++ % _person.Rumors.Length]; break;
                case 2: return Deal(pending);
                default: Close(); break;
            }
            return false;
        }

        public void Close()
        {
            if (_person == null) return;
            _person = null;
            if (_ped.Exists() && !_ped.IsDead) NamedSurvivors.Relax(_ped);
        }

        private bool Deal(bool pending)
        {
            var favor = _person.Favor;
            if (!pending) _reply = _person.Friend;
            else if (!_asked)
            {
                _asked = true;
                _reply = favor.Ask;
                return _heard.Add(_person.Name);
            }
            else if (Stock(favor.Wants) < favor.Amount) _reply = "Con eso no llega. Vuelve cuando lo tengas todo.";
            // Se entrega y se recibe a la vez: si el regalo no cabe, no se pierde nada.
            else if (!Items.Exchange.Atomic(_inventory.Slots, () => Swap(favor)))
                _reply = "No te cabe lo que te doy a cambio. Haz sitio y vuelve.";
            else
            {
                if (favor.Weapon.HasValue) Game.Player.Character.Weapons.Give(favor.Weapon.Value, 120, false, true);
                _community.Cheer(favor.Morale);
                _done.Add(_person.Name);
                _reply = favor.Thanks;
                return true;
            }
            return false;
        }

        private bool Swap(Favor favor)
        {
            Add(favor.Wants, -favor.Amount);
            if (!favor.Gives.HasValue) return true;
            int before = Stock(favor.Gives.Value);
            Add(favor.Gives.Value, favor.GiftAmount);
            return Stock(favor.Gives.Value) == before + favor.GiftAmount;
        }

        private int Stock(Supply supply) =>
            supply == Supply.Comida ? _inventory.Food : supply == Supply.Agua ? _inventory.Water
            : supply == Supply.Medicinas ? _inventory.Medicine : supply == Supply.Materiales ? _inventory.Materials
            : _inventory.Fuel;

        private void Add(Supply supply, int amount)
        {
            switch (supply)
            {
                case Supply.Comida: _inventory.Food += amount; break;
                case Supply.Agua: _inventory.Water += amount; break;
                case Supply.Medicinas: _inventory.Medicine += amount; break;
                case Supply.Materiales: _inventory.Materials += amount; break;
                default: _inventory.Fuel += amount; break;
            }
        }

        private static List<string> Wrap(string text)
        {
            var lines = new List<string> { "" };
            foreach (var word in text.Split(' '))
            {
                if (lines[lines.Count - 1].Length + word.Length >= LineLength) lines.Add("");
                lines[lines.Count - 1] += word + " ";
            }
            return lines.Select(l => l.TrimEnd()).ToList();
        }
    }
}
