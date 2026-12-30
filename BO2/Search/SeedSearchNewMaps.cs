// The same search for Origins, Mob of the Dead and TranZit, and the odds of each answer.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    // a map that isn't confirmed never teaches another one; Buried and Die Rise only learn from each other
    static bool Lends(Seen x) {
        return x.Map != Core.M && (x.Map < 2 || Core.M > 1 && MapDef.All[x.Map].Checked && x.Exact > -1000);
    }

    // ---- the two possible join timings. Both count when a seed is looked for. Your own runs show which one your game uses:
    // after five that agree the other one is no longer planned for
    double[] JoinOdds() {
        var m = Def;
        var n = Enumerable.Repeat(1.0, m.Joins).ToArray();
        var o = new Out(m);
        foreach (var x in cals.Where(q => q.Map == Core.M && q.Exact > -1000)) {
            int f = m.Fits(unchecked(x.Press + (uint)x.Exact), x.Spawns, x.Char, x.Marks, x.Marks.Any(q => q != 0), o);
            for (int j = 0; j < n.Length; j++)
                if (f == 1 << j) n[j]++;
        }
        double t = n.Sum();
        return n.Select(x => x / t).ToArray();
    }

    int Usual {
        get {
            var p = JoinOdds();
            return Enumerable.Range(0, p.Length).Where(j => p[j] > 0.15).Sum(j => 1 << j);
        }
    }

    Cand MkNew(uint T, int joins, double w) {
        var o = Def.Read(T).Where(x => (joins >> x.Join & 1) == 1).ToArray();
        return new Cand { S = new SeedInfo { T = T, Spawn = o[0].Spawn, Char = o[0].Char }, O = o, W = w };
    }

    // the same search as on the other maps: the usual delays first, then 1 ms more to each side at a time. A seed fits if it does
    // with either join timing
    void SolveNew() {
        cands = new List<Cand>();
        var m = Def;
        var tm = Learned(false);
        var plain = Saw();
        Near(tm, out from, out to);
        plain = WithSpawn(plain);
        beyond = 0;
        ruleMiss = ruleFar = false;
        bool rules = Assuming;
        var odds = JoinOdds();
        var o = new Out(m);
        for (int go = rules ? 0 : 1; go < 2 && cands.Count == 0; go++) {
            ruleMiss = rules && go == 1;
            var s = plain;
            if (go == 0) {
                s = plain.Copy();
                for (int i = 0; i < s.Marks.Length; i++)
                    if (AssumedNew(i)) s.Marks[i] = Rule[i];
            } else if (!Entered && !spawnUsed && !Timed) break;
            bool any = s.Marks.Any(x => x != 0);
            foreach (int d in Search(s, 0, from, to, out beyond)) {
                uint T = unchecked(press + (uint)d);
                int fit = m.Fits(T, s.Spawns, s.Char, s.Marks, any, o);
                cands.Add(MkNew(T, fit, (tm != null ? tm.Next[d - Timing.Lo] + 1e-12 : 1)
                    * odds.Where((x, j) => (fit >> j & 1) == 1).Sum()));
            }
            if (go == 0 && beyond > 0) ruleFar = Seeds(plain, 0, from, to).Length > 0;
        }
        double tot = cands.Sum(c => c.W);
        if (tot > 0)
            foreach (var c in cands) c.W /= tot;
        cands = cands.OrderByDescending(c => c.W).ToList();
        if (cands.Count == 0 && (Entered || Timed)) ruleMiss = false;
        Pool();
        ShowAssume();
        ShowMarks();
        ExpectedNew();
        ShowOne();
        Show2();
    }

    // how much of a seed's join timings gives what you want
    double Share(Cand c, Goal want) {
        var p = JoinOdds();
        return c.O.Where(o => Def.Meets(want, o)).Sum(o => p[o.Join]) / c.O.Sum(o => p[o.Join]);
    }

    // the seeds that fit, one entry for each join timing. Before the first mark: all seeds of the usual delays
    void Pool() {
        pool.Clear();
        var odds = JoinOdds();
        var t = Learned(false);
        if (cands.Count > 0)
            foreach (var c in cands) {
                double s = c.O.Sum(o => odds[o.Join]);
                foreach (var o in c.O) pool.Add(new KeyValuePair<Out, double>(o, c.W * odds[o.Join] / s));
            }
        else if (hasPress && !Entered && Ready(t)) {
            double s = 0;
            for (int d = from; d <= to; d++) s += t.Next[d - Timing.Lo] + 1e-12;
            for (int d = from; d <= to; d++)
                foreach (var o in Def.Read(unchecked(press + (uint)d)))
                    pool.Add(new KeyValuePair<Out, double>(o, (t.Next[d - Timing.Lo] + 1e-12) * odds[o.Join] / s));
        }
    }

    double[] Odds2(int i) {
        var r = new double[Def.Items[i].Short.Length];
        foreach (var x in pool) r[x.Key.Val[i]] += x.Value;
        return r;
    }

    // seeds that give the same answer count together. The seed of an answer is the likeliest one that gives it
    List<KeyValuePair<Out, double>> Answers(Func<Out, string> what) {
        return pool.GroupBy(x => what(x.Key))
            .Select(q => new KeyValuePair<Out, double>(q.OrderByDescending(x => x.Value).First().Key, q.Sum(x => x.Value)))
            .OrderByDescending(x => x.Value).ToList();
    }

    static string Cycle(Out o) {
        return string.Join(", ", o.Deck.Where(x => Def.May[x] == ' ').Select(x => Brief(Def.Deck[x])).ToArray());
    }

    static string ValsOf(Out o, params string[] keys) {
        return string.Join(",", keys.Select(k => "" + o.Val[Def.Find(k)]).ToArray());
    }

    string AskNew() {
        if (pool.Count == 0 || Found) return "";
        if (chr < 0) return "Next: mark who you are.";
        if (!map.Any && !spawnUsed) return "Next: mark where you spawned.";
        string name = "";
        double best = 0.1;
        if (Core.M == 4 && Depot < -1) return "Next: mark which bus part is at the depot.";
        foreach (var k in Quick1[Core.M]) {
            int i = Def.Find(k);
            if (k == "plow" || saw.Marks[i] != 0 && (saw.Marks[i] & saw.Marks[i] - 1) == 0) continue;
            double h = Odds2(i).Where(x => x > 0).Sum(x => -x * Math.Log(x, 2));
            if (h > best + 0.02) {
                best = h;
                name = Def.Items[i].Label;
            }
        }
        return name == "" ? "" : "Helps most next: " + name.ToLower() + ".";
    }
}
