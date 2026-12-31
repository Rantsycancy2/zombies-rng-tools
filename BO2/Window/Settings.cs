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
        rule = new[] { -1, -1, -1, -1, -1, -1, -1 };
        ClearRules();
        unused.Clear();
        ClearPages();
        try {
            if (File.Exists(DataFile))
                foreach (var l in File.ReadAllLines(DataFile)) {
                    double v;
                    if (l.StartsWith("key ")) {
                        int q = ReadKey(l.Substring(4));
                        if (q > 0) vk = q;
                    } else if (l.StartsWith("limit ")) {
                        int q;
                        if (int.TryParse(l.Substring(6), out q) && q > 0 && q < 4) limit = q;
                    } else if (ReadPage(l)) {
                    } else if (l.StartsWith("rule "))
                        ReadRule(l.Substring(5));
                    else if (l.StartsWith("rule2 "))
                        unused.Add(l);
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
            File.WriteAllLines(DataFile, new[] { vk == 0 ? "key" : "key " + KeyLine(vk), "shift " + shift, "limit " + limit, "map "
                + Files[Core.M] }.Concat(rule.Take(4).Any(x => x >= 0)
                ? new[] { "rule " + Marks3(rule.Take(rule[3] < 0 ? 3 : 4)) } : new string[0]).Concat(RuleLines()).Concat(PageLines())
                .Concat(delays.Select(x => x.ToString(CultureInfo.InvariantCulture))).Concat(cals.Select(x => x.ToString()))
                .ToArray());
        } catch {
        }
    }

    static string Marks3(IEnumerable<int> r) { return string.Concat(r.Select(x => x < 0 ? "-" : x.ToString()).ToArray()); }

    void Forget() {
        delays.Clear();
        cals.Clear();
        Save();
        ShowDelay();
        Solve();
    }

    IEnumerable<string> PageLines() {
        if (whole) yield return "map_buried full";
        for (int k = 2; k < assume.Length; k++)
            if (assume[k] != 0) yield return "spawn_" + Files[k] + " " + assume[k];
        // the fifth on a line of its own, so that older versions still read the first four
        if (!markVk.Take(4).SequenceEqual(FirstKeys.Take(4)))
            yield return "marks " + string.Join(",", markVk.Take(4).Select(KeyLine).ToArray());
        if (markVk[4] != FirstKeys[4]) yield return "mark5 " + KeyLine(markVk[4]);
        if (always >= 0) yield return "always_origins " + always;
        if (!marks.SequenceEqual(FirstMarks)) yield return "marks_origins " + string.Join(",", marks);
        if (!clues.SequenceEqual(FirstClues)) yield return "order_rise " + string.Join(",", clues.Select(x => "" + x).ToArray());
        foreach (int k in new[] { 1, 4 })
            foreach (var g in groupSets[k]) yield return ("group_" + Files[k] + " " + g.Set + " " + g.Name).TrimEnd();
        int p = Array.FindIndex(rules[4], x => x != 0);
        if (p >= 0) yield return "always_tranzit " + One1(rules[4][p]);
        if (!keep.All(x => x)) yield return "keep_tranzit " + string.Concat(keep.Select(x => x ? "1" : "0").ToArray());
        foreach (var l in NameLines()) yield return l;
    }

    void ClearPages() {
        whole = false;
        assume = new int[Files.Length];
        markVk = (int[])FirstKeys.Clone();
        always = -1;
        marks = FirstMarks;
        clues = FirstClues;
        for (int k = 0; k < groupSets.Length; k++) groupSets[k] = new List<SpawnGroup>();
        keep = new[] { true, true, true, true };
        FirstNames();
    }

    bool ReadPage(string l) {
        int v;
        int sp = l.IndexOf(' ');
        if (sp < 0) return false;
        string w = l.Substring(0, sp), r = l.Substring(sp + 1);
        if (w == "map_buried") {
            whole = r == "full";
            return true;
        }
        if (w == "marks") {
            var q = r.Split(',');
            if (q.Length == 4)
                markVk = q.Select(ReadKey).Concat(markVk.Skip(4)).ToArray();
            return true;
        }
        if (w == "mark5") {
            markVk = markVk.Take(4).Concat(new[] { ReadKey(r) }).ToArray();
            return true;
        }
        if (w == "always_origins") {
            if (int.TryParse(r, out v) && v >= 0 && v < 4) always = v;
            return true;
        }
        // the second comes from older versions, with who and spawn in it and without the first drop
        if (w == "marks_origins" || w == "order_origins") {
            marks = ReadMarks(r) ?? marks;
            return true;
        }
        if (w == "order_rise") {
            var q = r.Split(',').Select(x => int.TryParse(x, out v) ? v : -1).ToArray();
            if (q.OrderBy(x => x).SequenceEqual(FirstClues)) clues = q;
            return true;
        }
        if (w == "group_rise" || w == "group_tranzit") {
            int k = w == "group_rise" ? 1 : 4;
            var g = SpawnGroup.Read(r, groupSets[k], k == 1 ? 19 : MapDef.All[k].Spawns.Length);
            if (g != null) groupSets[k].Add(g);
            return true;
        }
        if (w == "always_tranzit") {
            int i = MapDef.All[4].Find("pbody");
            if (int.TryParse(r, out v) && v >= 0 && v < MapDef.All[4].Items[i].Short.Length) rules[4][i] = 1 << v;
            return true;
        }
        if (w == "keep_tranzit") {
            if (r.Length == 4 && r.All(c => c == '0' || c == '1')) keep = r.Select(c => c == '1').ToArray();
            return true;
        }
        if (w == "name_tranzit" || w == "name_origins") {
            ReadName(w == "name_origins" ? 2 : 4, r);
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
        if (Core.M == 0) ShowStart();
        if (Core.DR) {
            Arrange(clues);
            LayGroups();
        }
        if (Core.M == 4) LayGroups();
        LayMarks();
        if (Core.M > 1) {
            ShowStart();
            ShowBoard();
            ShowTiles();
        }
    }
}
