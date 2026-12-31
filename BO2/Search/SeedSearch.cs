// Finds the seeds that fit what was marked.

using System;
using System.Collections.Generic;
using System.Linq;

public partial class Helper {
    Cand Mk(uint t, int ticks, double w) {
        var s = Core.DR ? Rise.Load(t) : Core.Load(t);
        if (Core.DR)
            Rise.Begin(s, ticks);
        else
            Core.Begin(s, ticks);
        return new Cand { S = s, W = w };
    }

    void Solve() {
        if (!hasPress) return;
        if (Core.M > 1) {
            SolveNew();
            return;
        }
        cands = new List<Cand>();
        var tm = Learned(false);
        var saw1 = Saw();
        Near(tm, out from, out to);
        beyond = 0;
        // Die Rise with a restart rule: first the seeds that also meet the rule. If there are none, those that fit without it
        ruleMiss = ruleFar = false;
        bool rules = Assuming;
        var plain = saw1;
        CheckStart(plain);
        for (int go = rules ? 0 : 1; go < 4 && cands.Count == 0 && !startMiss; go += rules ? 1 : 2) {
            int tk = shift + go / 2;
            ruleMiss = rules && go % 2 == 1;
            if (go % 2 == 1) {
                saw1 = plain;
                if (!Entered && !startUsed) {
                    if (!rules) continue;
                    break;
                }
            } else {
                saw1 = plain.Copy();
                for (int i = 0; i < 7; i++)
                    if (rule[i] >= 0 && plain.Parts[RulePart[i]] < 0) saw1.Parts[RulePart[i]] = Needs(i);
            }
            saw1 = WithStart(saw1);
            foreach (int d in Search(saw1, tk, from, to, out beyond))
                cands.Add(Mk(unchecked(press + (uint)d), tk, tm != null ? tm.Next[d - Timing.Lo] + 1e-12 : 1));
            if (go % 2 == 0 && beyond > 0) ruleFar = Seeds(plain, tk, from, to).Length > 0;
        }
        double tot = cands.Sum(c => c.W);
        if (tot > 0)
            foreach (var c in cands) c.W /= tot;
        cands = cands.OrderByDescending(c => c.W).ToList();
        if (cands.Count == 0 && Entered) ruleMiss = false;
        if (Core.DR) {
            ShowSaw();
            ShowExpected();
        } else ShowStart();
        ShowOne();
        Show2();
    }

    static void Near(Timing t, out int lo, out int hi) {
        bool known = t != null && t.Sure >= 0.8;
        int mid = known ? t.Mid : First, half = known ? t.Half : First;
        lo = Math.Max(0, mid - half);
        hi = mid + half;
    }

    int[] Search(Seen s, int ticks, int lo, int hi, out int beyond) {
        beyond = 0;
        var r = Seeds(s, ticks, lo, hi);
        int far = Far(hi);
        while (r.Length == 0 && (lo - beyond > 0 || hi + beyond < far)) {
            beyond++;
            int a = lo - beyond, z = hi + beyond;
            r = (a >= 0 ? Seeds(s, ticks, a, a) : new int[0]).Concat(z <= far ? Seeds(s, ticks, z, z) : new int[0]).ToArray();
        }
        return r;
    }

    int[] Seeds(Seen s, int ticks, int lo, int hi) {
        Func<uint, bool> fits;
        if (s.Map > 1) {
            var m = MapDef.All[s.Map];
            var o = new Out(m);
            bool any = s.Marks.Any(x => x != 0);
            fits = x => m.Fits(x, s.Spawns, s.Char, s.Marks, any, o) != 0;
        } else if (s.Buried) {
            var b = new PeekB(ticks);
            fits = x => s.Fits(b.Read(x));
        } else {
            var p = new Peek(ticks);
            fits = x => s.Fits(p.Read(x));
        }
        return Enumerable.Range(lo, hi - lo + 1).Where(i => fits(unchecked(s.Press + (uint)i))).ToArray();
    }

    string FitText {
        get {
            if (Found)
                return beyond > 0 ? "Found outside your usual range: " + DelayOf(cands[0]) + " ms." : "Seed found: "
                    + DelayOf(cands[0]) + " ms after your press.";
            if (beyond > 0)
                return "Outside your usual range: "
                    + string.Join(" or ", cands.Select(DelayOf).OrderBy(x => x).Select(x => x + " ms").ToArray()) + ".";
            string of = " from " + from + " to " + to + " ms";
            return cands[0].W > 0.9 ? "Most likely seed: " + (100 * Math.Min(cands[0].W, 0.99)).ToString("0") + "% sure. "
                + cands.Count + " fit" + of + "." : cands.Count + " seeds fit" + of + ". Best one: "
                + (100 * cands[0].W).ToString("0") + "%.";
        }
    }

    string Missing {
        get {
            return string.Join(" and ", new[] { map.Any ? "" : "spawn", chr >= 0 ? "" : "character" }.Where(x => x != "")
                .ToArray());
        }
    }

    // what a found seed still rests on, in a few words
    string Doubt {
        get {
            if (ruleFar) {
                if (Core.M == 4) return "A usual delay fits if the panel isn't where you assume.";
                string b = Core.DR ? Blame(from, to) : "";
                return b == "" ? "A usual delay fits if your rule isn't true this game." : "A usual delay fits without " + b + ".";
            }
            if (!Found) return "";
            if (startUsed) return StartDoubt;
            string m = Missing;
            return Assuming && Core.M == 4 ? "Rests on the panel you assume." + (m == "" ? "" : " Your " + m + " would confirm it.") : Assuming ? "Rests on your rule. "
                + (m == "" ? "Press These are right to confirm." : "Your " + m + " would confirm it.") : m != ""
                ? "The only match. Your " + m + " would confirm it." : beyond > 0
                ? "That delay is unusual for you. Check your marks." : !Ready(Learned(false))
                ? "Restart delay not learned yet: this can be wrong." : "";
        }
    }

    bool GoodSeed(SeedInfo s) {
        if (Core.DR) return GoodRise(s);
        return (ammoT.All(x => x.Sel) || ammoT[s.MaxAmmo - 1].Sel)
            && !s.Signs.Any(q => signT[Array.IndexOf(Core.SignNames, q)].Sel);
    }
}
