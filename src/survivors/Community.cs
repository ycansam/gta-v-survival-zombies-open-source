using System;
using System.Collections.Generic;
using System.Linq;

namespace UltimoRefugio.Survivors
{
    internal enum Skill { Medico, Saqueador, Soldado }

    internal sealed class Member
    {
        public Member(string name, Skill skill)
        {
            Name = name;
            Skill = skill;
        }

        public string Name { get; }
        public Skill Skill { get; }
    }

    /// <summary>Quién forma la comunidad y con qué moral. La muerte es definitiva.</summary>
    internal sealed class Community
    {
        private static readonly string[] Names =
            { "Lola", "Bruno", "Nadia", "Curro", "Irene", "Teo", "Sara", "Iker", "Vera", "Hugo", "Alma", "Dani" };
        private readonly Random _random = new Random();

        public List<Member> Members { get; } = new List<Member>();

        public int Morale { get; private set; } = 60;

        public void Cheer(int amount) => Morale = Math.Max(0, Math.Min(100, Morale + amount));

        public bool Has(Skill skill) => Members.Any(m => m.Skill == skill);

        public Member Join()
        {
            var free = Names.Where(n => Members.All(m => m.Name != n)).ToList();
            string name = free.Count > 0 ? free[_random.Next(free.Count)] : "Superviviente";
            var member = new Member(name, (Skill)_random.Next(3));
            Members.Add(member);
            Cheer(5);
            return member;
        }

        /// <summary>Un despido: sale de la comunidad sin la pérdida de moral de una muerte.</summary>
        public void Dismiss(Member member)
        {
            Members.Remove(member);
            Cheer(-3);
        }

        public void Lose(Member member)
        {
            Members.Remove(member);
            Cheer(-15);
        }
    }
}
