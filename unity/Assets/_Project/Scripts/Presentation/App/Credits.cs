#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace DaoTriThuc.Presentation.App
{
    [Serializable]
    public sealed class Credit
    {
        public string title, author, url, license;
        public bool modified;

#if UNITY_EDITOR
        public static Credit[] Read(IEnumerable<string> lines)
        {
            var credits = new List<Credit>();
            foreach (string line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("id,")) continue;
                var row = new List<string>();
                var field = new StringBuilder();
                bool quoted = false;
                for (int i = 0; i < line.Length; i++)
                {
                    char c = line[i];
                    if (c == '"' && quoted && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        field.Append(c);
                        i++;
                    }
                    else if (c == '"') quoted = !quoted;
                    else if (c == ',' && !quoted)
                    {
                        row.Add(field.ToString().Trim());
                        field.Clear();
                    }
                    else field.Append(c);
                }
                row.Add(field.ToString().Trim());
                // Legacy Blender rows contain unquoted commas before the two flags.
                int flags = 10;
                while (flags + 1 < row.Count &&
                    (!(row[flags] is "yes" or "no") || !(row[flags + 1] is "yes" or "no"))) flags++;
                if (quoted || flags + 1 >= row.Count) throw new InvalidDataException(row[0]);
                if (row[flags + 1] != "yes" && !row[4].Contains("OFL")) continue;
                credits.Add(new Credit
                {
                    title = row[1], author = row[2], url = row[3], license = row[4], modified = row[flags] == "yes"
                });
            }
            return credits.ToArray();
        }
#endif
    }

    public sealed partial class GameApp
    {
        [HideInInspector] public Credit[] Attribution;

        void Credits()
        {
            var dialog = Open("OVL-CREDITS");
            var close = Bind(dialog, "btn-close", Settings);
            dialog.schedule.Execute(close.Focus);
            var list = Empty(dialog, "list-credits");
            foreach (var entry in Attribution)
            {
                var row = Component(list, "CreditRow");
                row.style.flexShrink = 0;
                Set(row, "lbl-credit-title", entry.title);
                Set(row, "lbl-credit-author", entry.author);
                Set(row, "lbl-credit-license", entry.license);
                Set(row, "lbl-credit-url", entry.url);
                Need<Label>(row, "lbl-credit-url").style.whiteSpace = WhiteSpace.Normal;
                Need<Label>(row, "lbl-credit-modified").EnableInClassList("u-hidden", !entry.modified);
            }
        }
    }
}
#endif
