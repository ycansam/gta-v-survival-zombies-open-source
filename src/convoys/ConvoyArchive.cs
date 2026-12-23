using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using UltimoRefugio.Config;
using UltimoRefugio.Saves.Roster;

namespace UltimoRefugio.Convoys
{
    /// <summary>Cómo estaba un transporte al guardar.</summary>
    internal sealed class ConvoySave
    {
        public Vector3 At, Forward;
        public bool Body, Wrecked;
        public int EscortLost;
        public float Engine, Hull;
    }

    internal sealed partial class Convoy
    {
        /// <summary>Con cuerpo al guardar: falta volver a ponerlo justo ahí.</summary>
        public ConvoySave Restored { get; set; }

        public GroupRecord Capture()
        {
            var body = Body;
            var saved = body == null ? Restored : null;
            var forward = body != null ? body.Forward : saved?.Forward ?? Heading ?? Onward ?? Vector3.Zero;
            var at = body != null ? body.Position : At;
            return new GroupRecord(Name, RouteIndex.ToString(), Array.IndexOf(ConvoySettings.Cargos, Cargo).ToString(),
                _next.ToString(), _step.ToString(), ((int)Stop).ToString(), StopLeftMs.ToString(), Stock.ToString(),
                Dockless ? "1" : "0", Wrecked ? "1" : "0", Field.F(at.X), Field.F(at.Y), Field.F(at.Z),
                Field.F(forward.X), Field.F(forward.Y), body != null || saved != null ? "1" : "0",
                (body?.EscortLost ?? saved?.EscortLost ?? 0).ToString(),
                Field.F(body?.Engine ?? saved?.Engine ?? 1000f), Field.F(body?.Hull ?? saved?.Hull ?? 1000f));
        }

        public static Convoy From(GroupRecord record)
        {
            var h = record.Head;
            if (h.Length != 19) return null;
            int route = Field.Int(h[1]), cargo = Field.Int(h[2]), next = Field.Int(h[3]);
            if (route < 0 || route >= ConvoySettings.Routes.Length || cargo < 0 || cargo >= ConvoySettings.Cargos.Length
                || next < 0 || next >= ConvoySettings.Routes[route].Length) return null;
            var convoy = new Convoy(ConvoySettings.Routes[route], ConvoySettings.Cargos[cargo])
            {
                Name = h[0], _next = next, _step = Field.Int(h[4]) < 0 ? -1 : 1, Stop = (Phase)Field.Int(h[5]),
                Stock = Field.Int(h[7]), Dockless = h[8] == "1", Wrecked = h[9] == "1",
                At = new Vector3(Field.Float(h[10]), Field.Float(h[11]), Field.Float(h[12])),
            };
            convoy._stopEnds = Game.GameTime + Field.Int(h[6]);
            var forward = new Vector3(Field.Float(h[13]), Field.Float(h[14]), 0f);
            if (forward.Length() > 0.1f)
            {
                // Que la ruta nueva siga de frente y no empiece dando la vuelta.
                if (convoy.Stopped) convoy.Onward = forward.Normalized;
                else convoy.Heading = forward.Normalized;
            }
            if (h[15] == "1")
                convoy.Restored = new ConvoySave
                {
                    At = convoy.At, Forward = forward, Body = true, Wrecked = convoy.Wrecked,
                    EscortLost = Field.Int(h[16]), Engine = Field.Float(h[17]), Hull = Field.Float(h[18]),
                };
            return convoy;
        }
    }

    internal sealed partial class Traffic
    {
        public string SaveLine => GroupRecord.Line("convoys", _convoys.Select(c => c.Capture()));

        public string DueLine => "convoydue=" + string.Join(",", _replace.Select(t => Math.Max(0, t - Game.GameTime)));

        /// <summary>Partidas sin transportes guardados conservan el reparto al azar.</summary>
        public void Restore(IEnumerable<string> entries, IEnumerable<string> due)
        {
            var saved = GroupRecord.List(entries).Select(Convoy.From).Where(c => c != null).ToList();
            var waits = due.Select(Field.Int).ToList();
            if (saved.Count == 0 && waits.Count == 0) return;
            _convoys.Clear();
            _convoys.AddRange(saved);
            _replace.Clear();
            _replace.AddRange(waits.Select(ms => Game.GameTime + ms));
            Diagnostics.StuckLog.Trace($"transportes: repuestos {saved.Count} ({saved.Count(c => c.Restored != null)} con cuerpo), {waits.Count} por salir");
        }

        // Donde estaba: sin mirar si está a la vista ni buscarle otro hueco.
        private void PutBack(Convoy convoy, Ped player, RelationshipGroup group)
        {
            var saved = convoy.Restored;
            if (saved.At.DistanceTo2D(player.Position) > ConvoySettings.HideAt)
            {
                convoy.Restored = null;
                if (convoy.Wrecked) _convoys.Remove(convoy);
                return;
            }
            if (!saved.Wrecked && convoy.Plan == null) return;
            float heading = (float)(Math.Atan2(-saved.Forward.X, saved.Forward.Y) * 180.0 / Math.PI);
            var body = ConvoyBody.Create(convoy.Cargo, saved.At, heading, group, _corridors, _occupancy);
            if (body == null) return;
            convoy.Body = body;
            convoy.Restored = null;
            body.Tag = convoy.Tag;
            if (saved.Wrecked) body.Wreck();
            else
            {
                body.Damage(saved.Engine, saved.Hull, saved.EscortLost);
                convoy.Seat(saved.At, convoy.Progress);
                if (!convoy.Stopped) body.Drive(convoy.Aim);
            }
            Diagnostics.StuckLog.Trace($"transportes: {convoy.Tag} vuelve a ({saved.At.X:0},{saved.At.Y:0}){(saved.Wrecked ? " destruido" : "")}");
        }
    }
}
