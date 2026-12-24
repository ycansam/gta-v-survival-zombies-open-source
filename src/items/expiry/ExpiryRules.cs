using System.Linq;
using UltimoRefugio.Stories;

namespace UltimoRefugio.Items
{
    /// <summary>Qué caduca en el suelo: todo menos lo que no se puede volver a conseguir.</summary>
    internal static class ExpiryRules
    {
        private static readonly string[] Kept = { "key_site", "keycard", "mil_case" };

        public static bool Expires(ItemDef def) => !Kept.Contains(def.Id) && !StoryLedger.Uniques.Contains(def.Id);
    }
}
