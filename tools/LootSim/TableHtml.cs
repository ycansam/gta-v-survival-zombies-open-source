using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;

namespace LootSim
{
    /// <summary>Pinta las tablas de probabilidad en una página suelta, con color por valor y buscador.</summary>
    internal static class TableHtml
    {
        public sealed class Table
        {
            public string Title, Note;
            public List<string> Columns;
            public List<(string[] Labels, double[] Values)> Rows;
        }

        public static string Page(IEnumerable<Table> tables)
        {
            var html = new StringBuilder("<!DOCTYPE html><html lang=\"es\"><meta charset=\"utf-8\"><title>Probabilidades del botín</title><style>"
                + "body{font:13px system-ui,sans-serif;margin:0;padding:16px;background:#14161a;color:#e6e6e6}h2{margin:24px 0 4px}p{margin:4px 0;color:#aaa}"
                + "input{font:inherit;padding:6px 10px;width:320px;position:sticky;top:8px;z-index:9;background:#22262d;color:#fff;border:1px solid #444}"
                + ".box{overflow:auto;max-height:80vh;border:1px solid #333}table{border-collapse:collapse}td,th{padding:3px 7px;border:1px solid #2c3038;text-align:right;white-space:nowrap}"
                + "thead th{position:sticky;top:0;background:#22262d;writing-mode:vertical-rl;transform:rotate(180deg);text-align:left;vertical-align:middle}"
                + "td.l,thead th.l{text-align:left;writing-mode:horizontal-tb;transform:none}td.n{position:sticky;left:0;background:#1b1e24;text-align:left}"
                + "</style><input id=\"q\" placeholder=\"Filtrar por objeto, grupo o rareza\">");
            foreach (var table in tables)
            {
                html.Append($"<h2>{table.Title}</h2><p>{table.Note}</p><div class=\"box\"><table><thead><tr><th class=\"l\">Objeto</th><th class=\"l\">Grupo</th><th class=\"l\">Rareza</th>");
                foreach (var column in table.Columns) html.Append("<th>" + WebUtility.HtmlEncode(column) + "</th>");
                html.Append("</tr></thead><tbody>");
                foreach (var row in table.Rows)
                {
                    html.Append($"<tr><td class=\"n\">{row.Labels[0]}</td><td class=\"l\">{row.Labels[1]}</td><td class=\"l\">{row.Labels[2]}</td>");
                    foreach (var v in row.Values)
                    {
                        if (v <= 0) { html.Append("<td></td>"); continue; }
                        double alpha = System.Math.Min(0.85, 0.08 + System.Math.Sqrt(v) * 0.9);
                        string text = v < 0.001 ? "&lt;0,1" : (100 * v).ToString("0.#").Replace('.', ',');
                        html.Append($"<td style=\"background:rgba(60,150,90,{alpha.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)})\">{text}</td>");
                    }
                    html.Append("</tr>");
                }
                html.Append("</tbody></table></div>");
            }
            return html.Append("<script>q.oninput=()=>{const t=q.value.toLowerCase();document.querySelectorAll('tbody tr').forEach(r=>"
                + "r.hidden=![0,1,2].some(i=>r.cells[i].textContent.toLowerCase().includes(t)))}</script></html>").ToString();
        }
    }
}
