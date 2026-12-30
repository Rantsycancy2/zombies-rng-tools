// Picks the moments with the best chance.

using System;
using System.Collections.Generic;
using System.Linq;

// where the seed lands when you aim: the restart delay as learned, blurred by how much your presses vary
public class Odds {
    // W[i]: the chance of the seed that is i - Aim ms after the target; Rest: what was cut off at the far ends
    public readonly int Delay, Aim;
    public readonly double[] W;
    public readonly double Rest, Exact;
    public readonly int Auto;

    public Odds(Timing t, double sd) {
        Delay = (int)Math.Round(t.Delay);
        int r = (int)Math.Ceiling(sd * 3.5), n = t.N + 2 * r;
        var b = new double[2 * r + 1];
        double sum = 0;
        for (int i = -r; i <= r; i++) sum += b[i + r] = Math.Exp(-i * i / (2 * sd * sd));
        var w = new double[n];
        for (int i = 0; i < t.N; i++)
            if (t.Next[i] > 1e-9)
                for (int j = 0; j <= 2 * r; j++) w[i + j] += t.Next[i] * b[j] / sum;
        int aim = Delay - Timing.Lo + r;
        double top = w.Max();
        int a = Math.Min(aim, Array.FindIndex(w, x => x > top * 0.002)),
            z = Math.Max(aim, Array.FindLastIndex(w, x => x > top * 0.002));
        W = w.Skip(a).Take(z - a + 1).ToArray();
        Aim = aim - a;
        Rest = Math.Max(0, 1 - W.Sum());
        Exact = W[Aim];
        // Auto: how far to each side of the target 68% of the seeds land. In simulations a window of that width finds nearly the
        // best moments there are
        double m = Exact;
        int h = 0;
        while (h < Plan.Widest && m < 0.683 * (1 - Rest)) {
            h++;
            m += (h <= Aim ? W[Aim - h] : 0) + (Aim + h < W.Length ? W[Aim + h] : 0);
        }
        Auto = Math.Max(1, h);
    }
}

// Share: how many of the seeds up to Within ms before or after this one are good
public class Spot {
    public uint Seed;
    public int Within;
    public double Share, Chance;
}

public static class Plan {
    public const int Widest = 150;
    public static readonly int[] Limits = { 60000, 300000, 900000 };

    // seeds needed before the first target and in all
    public static int Lead(Odds f) { return Math.Max(f.Aim, Widest); }
    public static int Need(Odds f, int targets) { return Lead(f) + targets + Math.Max(f.W.Length - f.Aim, Widest + 1); }

    // hit[i]: does the seed from + i give the goal. The array starts Lead before the first allowed target and is Need long
    public static bool[] Scan(Goal g, int ticks, uint from, int n) {
        if (g.New > 1) return MapDef.All[g.New].Scan(g, ticks, from, n);
        var q = new Quick(g.Rise, ticks);
        var h = new bool[n];
        for (int i = 0; i < n; i++) h[i] = g.Meets(q.Read(unchecked(from + (uint)i)));
        return h;
    }

    public static double Chance(bool[] hit, int at, Odds f, double rate) {
        double p = f.Rest * rate;
        for (int i = 0; i < f.W.Length; i++)
            if (hit[at - f.Aim + i]) p += f.W[i];
        return p;
    }

    // The target with the largest share of good seeds within w ms, for each time limit, soonest first. Equal shares: the higher
    // real chance, then the sooner one.
    // A target that is good itself wins if it gives up no more than 1% of the window. A later moment is only listed if its real
    // chance is really better (by a twentieth) and it isn't next to a listed one
    public static List<Spot> Find(bool[] hit, uint from, Odds f, double rate, int w, int[] limits) {
        var res = new List<Spot>();
        int lead = Lead(f), size = 2 * w + 1, bonus = 2 * (size / 100) + 1, n = 0, top = 0, at = -1, l = 0;
        double best = 0;
        for (int i = lead - w; i < lead + w; i++)
            if (hit[i]) n++;
        for (int c = 0; c < limits[limits.Length - 1]; c++) {
            int x = c + lead;
            if (hit[x + w]) n++;
            if (n > 0) {
                int k = 2 * n + (hit[x] ? bonus : 0);
                if (k >= top) {
                    double p = Chance(hit, x, f, rate);
                    if (k > top || p > best + 1e-12) {
                        top = k;
                        best = p;
                        at = x;
                    }
                }
            }
            if (hit[x - w]) n--;
            if (c + 1 < limits[l]) continue;
            l++;
            if (at < 0) continue;
            uint s = unchecked(from + (uint)at);
            if (res.Count > 0 && (best < 1.05 * res.Max(y => y.Chance)
                || res.Any(y => Math.Abs(unchecked((int)(s - y.Seed))) <= w)))
                continue;
            int good = 0;
            for (int i = at - w; i <= at + w; i++)
                if (hit[i]) good++;
            res.Add(new Spot { Seed = s, Within = w, Share = good / (double)size, Chance = best });
        }
        return res;
    }
}

// Press: the exact millisecond the key should go down. Cue: when GO comes, earlier or later by your habit
public class Aim {
    public uint Seed, Press;
    public double Cue, Chance, Share, Exact;
    public int Within, Err;
    public bool Practice;
}
