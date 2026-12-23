using System;
using System.Collections.Generic;
using System.Linq;
using UltimoRefugio.Containers;
using UltimoRefugio.Items;

namespace LootSim
{
    /// <summary>Muebles: clasificación, contenido estable, guardado sin duplicar y límites.</summary>
    internal static class ContainerChecks
    {
        public static void Run(IList<string> failures)
        {
            void Check(bool ok, string what) { if (!ok) failures.Add("mueble: " + what); }

            Check(ContainerClassifier.Of("v_res_tt_fridge") == ContainerKind.Fridge, "nevera");
            Check(ContainerClassifier.Of("v_ind_rc_locker") == ContainerKind.Locker, "taquilla");
            foreach (string no in new[] { "prop_elecbox_23", "v_corp_cd_desklamp", "id2_21_a_shadowblocker01", "prop_phonebox_03" })
                Check(ContainerClassifier.Of(no) == null, "no registrable " + no);

            var many = Enumerable.Range(0, 200).Select(i => ("prop_box_wood01a", i * 2f, 0f, 0f)).ToList();
            Check(ContainerPicker.Pick(many).Count == 5, "tope de cajas");

            var store = new ContainerStore(() => 7);
            var other = new ContainerStore(() => 7);
            int full = 0, total = 500;
            for (int i = 0; i < total; i++)
            {
                var kind = (ContainerKind)(i % Enum.GetValues(typeof(ContainerKind)).Length);
                var a = store.Get("k#" + i, 0, kind, LootPlace.Home, 0.3f);
                var b = other.Get("k#" + i, 0, kind, LootPlace.Home, 0.3f);
                Check(string.Join(",", ItemSerializer.WriteAll(a)) == string.Join(",", ItemSerializer.WriteAll(b)), "misma semilla " + i);
                Check(a.Weight <= a.MaxWeight + 1e-3f, "peso " + i);
                if (a.Weight > 0f) full++;
            }
            Check(full > total * 0.25 && full < total * 0.75, $"proporción con algo: {full}/{total}");

            // Vaciar, guardar y cargar: sigue vacío.
            string key = Enumerable.Range(0, total).Select(i => "k#" + i).First(k => !store.IsEmpty(k, 0));
            var box = store.Get(key, 0, ContainerKind.Box, LootPlace.Home, 0.3f);
            box.Clear();
            store.MarkModified(key);
            var saved = store.SaveLines.Select(l => l.Split(new[] { '=' }, 2)).ToDictionary(p => p[0], p => p[1]);
            var loaded = new ContainerStore(() => 7);
            loaded.Load(saved);
            Check(loaded.IsEmpty(key, 0), "vacío tras cargar");
            Check(loaded.Get(key, 0, ContainerKind.Box, LootPlace.Home, 0.3f).Weight <= 0f, "no se regenera en el mismo ciclo");
            Check(!loaded.Visited(key, 1), "el ciclo siguiente se repone");
        }
    }
}
