// Reading and writing buried_rng_delay.txt, next to the program.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

public partial class Helper {
    // bare numbers are seeds typed on Buried's page in older versions
    void LoadD() {
        loading = true;
        rule = new[] { -1, -1, -1, -1 };
        ClearRules();
        ClearPages();
        try {
            if (File.Exists(DataFile))
                foreach (var l in File.ReadAllLines(DataFile)) {
                    double v;
                    if (l.StartsWith("key ")) {
                        int q = Keys2.FindIndex(k => k.Item1 == l.Substring(4));
                        if (q >= 0) key.SelectedIndex = q;
                    } else if (l.StartsWith("limit ")) {
                        int q;
                        if (int.TryParse(l.Substring(6), out q) && q > 0 && q < 4) limit = q;
                    } else if (ReadPage(l)) {
                    } else if (l.StartsWith("rule "))
                        ReadRule(l.Substring(5));
                    else if (l.StartsWith("rule_"))
                        ReadRuleNew(l.Substring(5));
                    else if (l.StartsWith("shift "))
                        int.TryParse(l.Substring(6), out shift);
                    else if (l.StartsWith("cal ") || l.StartsWith("calb ") || l.StartsWith("calm ")) {
                        var c = Seen.Parse(l);
                        if (c != null) cals.Add(c);
                    } else if (double.TryParse(l.StartsWith("typed_buried ") ? l.Substring(13) : l, NumberStyles.Float,
                        CultureInfo.InvariantCulture, out v) && v >= 0)
                        delays.Add(v);
                }
        } catch {
        }
        foreach (var c in cals.Where(x => x.Buried && x.Exact == -1000)) {
            var f = Seeds(c, shift, 0, 40);
            if (f.Length == 1) c.Exact = f[0];
        }
        loading = false;
        PagesRead();
    }

    bool loading;

    void Save() {
        if (loading) return;
        try {
            File.WriteAllLines(DataFile, new[] { vk == 0 ? "key" : "key " + key.Text, "shift " + shift, "limit " + limit, "map "
                + Files[Core.M] }.Concat(rule.Any(x => x >= 0)
                ? new[] { "rule " + string.Concat(rule.Take(rule[3] < 0 ? 3 : 4).Select(x => x < 0 ? "-" : x.ToString())
                .ToArray()) } : new string[0]).Concat(RuleLines()).Concat(PageLines())
                .Concat(delays.Select(x => x.ToString(CultureInfo.InvariantCulture))).Concat(cals.Select(x => x.ToString()))
                .ToArray());
        } catch {
        }
    }

    void Forget() {
        delays.Clear();
        cals.Clear();
        Save();
        ShowDelay();
        Solve();
    }

    IEnumerable<string> PageLines() {
        for (int k = 2; k < assume.Length; k++)
            if (assume[k] != 0) yield return "spawn_" + Files[k] + " " + assume[k];
        if (!markVk.SequenceEqual(new[] { 0x71, 0x72, 0x73, 0x74 }))
            yield return "marks " + string.Join(",", markVk.Select(KeyName).ToArray());
        if (always >= 0) yield return "always_origins " + always;
        if (!steps.SequenceEqual(Normal)) yield return "order_origins " + string.Join(",", steps);
    }

    void ClearPages() {
        assume = new int[Files.Length];
        markVk = new[] { 0x71, 0x72, 0x73, 0x74 };
        always = -1;
        steps = Normal;
    }

    bool ReadPage(string l) {
        int v;
        int sp = l.IndexOf(' ');
        if (sp < 0) return false;
        string w = l.Substring(0, sp), r = l.Substring(sp + 1);
        if (w == "marks") {
            var q = r.Split(',');
            if (q.Length == 4)
                markVk = q.Select(x => {
                    var k = Keys2.Find(y => y.Item1 == x);
                    return k == null ? 0 : k.Item2;
                }).ToArray();
            return true;
        }
        if (w == "always_origins") {
            if (int.TryParse(r, out v) && v >= 0 && v < 4) always = v;
            return true;
        }
        if (w == "order_origins") {
            var q = r.Split(',');
            if (q.OrderBy(x => x).SequenceEqual(Normal.OrderBy(x => x))) steps = q;
            return true;
        }
        if (w.StartsWith("spawn_")) {
            int k = Array.IndexOf(Files, w.Substring(6));
            if (k > 1 && int.TryParse(r, out v) && v > 0 && v < 1 << MapDef.All[k].Spawns.Length) assume[k] = v;
            return true;
        }
        return false;
    }

    void PagesRead() {
        FreeKeys();
        if (Core.M > 1) {
            ShowAssume();
            ShowBoard();
            ShowTiles();
        }
    }
}
