using System;
using GTA;
using GTA.Native;
using GTA.UI;
using UltimoRefugio.Resources;

namespace UltimoRefugio.Rivals.Settlement
{
    internal sealed class LeaderProfile
    {
        public string Name, Model, Fallback, Activity, GiftLine, WaitLine, GiftText;
        public string[] Lines;
        public Action<Inventory> Give;

        public static LeaderProfile For(bool army) => army
            ? new LeaderProfile
            {
                Name = "el coronel Abel Montero", Model = "s_m_m_marine_01", Fallback = "s_m_y_marine_01",
                Activity = "WORLD_HUMAN_CLIPBOARD",
                Lines = new[]
                {
                    "Soy el coronel Montero. Aquí dentro mando yo, y aquí dentro se vive.",
                    "Orden, turnos y raciones. Así se mantiene en pie una ciudad.",
                    "Los del Aeródromo creen que la libertad da de comer. Que se lo pregunten a sus estómagos.",
                    "Si traes problemas, se quedan en la puerta. Si traes manos, siempre hay trabajo.",
                },
                GiftLine = "Toma, ración de intendencia. No la malgastes.",
                WaitLine = "Ya tienes tu parte. Vuelve cuando cambie el turno.",
                GiftText = "Intendencia: +2 comida, +2 agua, +1 medicina.",
                Give = i => { i.Food += 2; i.Water += 2; i.Medicine += 1; },
            }
            : new LeaderProfile
            {
                Name = "Rufo Cardona, el Alcalde", Model = "a_m_m_og_boss_01", Fallback = "a_m_m_hillbilly_02",
                Activity = "WORLD_HUMAN_SMOKING",
                Lines = new[]
                {
                    "Me llaman el Alcalde. Nadie me votó, pero nadie quiere el puesto.",
                    "Aquí nadie lleva uniforme. Cada cual arrima el hombro como puede.",
                    "Los de la Plaza tienen fusiles y normas. Nosotros tenemos huerto y música.",
                    "Si vienes en paz, la hoguera también es tuya.",
                },
                GiftLine = "Llévate esto. Es lo que sobra del huerto y del desguace.",
                WaitLine = "Hoy ya te tocó. Mañana habrá más, si la cosecha aguanta.",
                GiftText = "El Alcalde te da: +1 comida, +1 agua, +3 materiales.",
                Give = i => { i.Food += 1; i.Water += 1; i.Materials += 3; },
            };
    }

    /// <summary>Quien manda en la ciudad: habla y reparte suministros de tarde en tarde.</summary>
    internal sealed class Leader
    {
        private const int WaitMs = 1200000, LineMs = 6000;
        private const float Reach = 2.5f;

        private readonly LeaderProfile _profile;
        private readonly Inventory _inventory;
        private int _readyAt, _said;

        public Leader(LeaderProfile profile, Inventory inventory)
        {
            _profile = profile;
            _inventory = inventory;
        }

        public Ped Ped { get; set; }
        public string Model => new Model(_profile.Model).IsValid ? _profile.Model : _profile.Fallback;
        public string Activity => _profile.Activity;
        public string Prompt => $"Pulsa ~INPUT_CONTEXT~ para hablar con {_profile.Name}";

        public bool InReach(Ped player) => Ped != null && Ped.Exists() && !Ped.IsDead && !Ped.IsInCombat
            && !player.IsInVehicle() && Ped.Position.DistanceTo(player.Position) < Reach
            && Ped.GetRelationshipWithPed(player) != Relationship.Hate;

        public void Talk(Ped player)
        {
            string line;
            if (Game.GameTime >= _readyAt)
            {
                _profile.Give(_inventory);
                _readyAt = Game.GameTime + WaitMs;
                UltimoRefugio.Ui.Notices.Info(_profile.GiftText);
                line = _profile.GiftLine;
            }
            else
            {
                int turn = _said++ % (_profile.Lines.Length + 1);
                line = turn == 0 ? _profile.WaitLine : _profile.Lines[turn - 1];
            }
            Screen.ShowSubtitle($"~b~{_profile.Name}:~s~ {line}", LineMs);
            Function.Call(Hash.TASK_LOOK_AT_ENTITY, Ped, player, LineMs, 2048, 3);
        }
    }
}
