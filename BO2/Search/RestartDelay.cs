// Learns the restart delay (key press to new seed) from the saved runs.

using System;
using System.Collections.Generic;
using System.Linq;

// Runs with a delay known exactly (one seed fitted) count as that delay. For the others, every delay is weighed by whether its
// seed (key press + delay) fits what was entered, for several amounts of scatter.
public class Timing {
    // the chance that an entry is wrong or the restart was odd
    public const int Lo = 0, Hi = 4000;
    const double Mistake = 0.04;
    static readonly double[] Sds = { 3, 4.5, 6.5, 9, 13, 19, 28, 42 }, Prior = { 0.1, 0.15, 0.2, 0.2, 0.15, 0.1, 0.06, 0.04 };
    // Next[i]: the chance that the next restart takes Lo + i ms
    public readonly int N;
    public readonly double[] Next;
    // the likeliest delay, how much single restarts vary, and the chance that the delay really is about there
    public double Delay, Spread, Sure;
    // where the tool looks first: Mid - Half to Mid + Half ms, which holds 95% of the next restarts, never less than 5 or more
    // than 20 to each side
    public int Mid, Half;

    static double[] Bell(double sd) {
        int r = (int)Math.Ceiling(sd * 3.5);
        var w = new double[2 * r + 1];
        double sum = 0;
        for (int i = -r; i <= r; i++) sum += w[i + r] = Math.Exp(-i * i / (2 * sd * sd));
        for (int i = 0; i < w.Length; i++) w[i] /= sum;
        return w;
    }

    // the delays whose seeds fit one restart
    public static bool[] Hits(Seen s, int ticks, int n) {
        var h = new bool[n];
        if (s.Buried) {
            var b = new PeekB(ticks);
            for (int i = 0; i < n; i++) h[i] = s.Fits(b.Read(unchecked(s.Press + (uint)(Lo + i))));
            return h;
        }
        var p = new Peek(ticks);
        for (int i = 0; i < n; i++) h[i] = s.Fits(p.Read(unchecked(s.Press + (uint)(Lo + i))));
        return h;
    }

    // typed: delays known exactly
    public Timing(IList<double> typed, IList<Seen> seen, int ticks) {
        N = Math.Max(Hi, typed.Count > 0 ? (int)typed.Max() + 300 : 0) - Lo + 1;
        int K = Sds.Length;
        var log = new double[K][];
        for (int k = 0; k < K; k++) log[k] = Enumerable.Repeat(Math.Log(Prior[k]), N).ToArray();
        var bell = Sds.Select(Bell).ToArray();
        foreach (var d in typed) Add(log, bell, new[] { (int)Math.Round(d) - Lo }, 1.0 / N);
        foreach (var s in seen) {
            var h = Hits(s, ticks, N);
            var at = Enumerable.Range(0, N).Where(i => h[i]).ToArray();
            Add(log, bell, at, Math.Max(at.Length / (double)N, 1 / 4000.0));
        }
        double top = log.Max(r => r.Max()), sum = 0;
        foreach (var r in log)
            for (int i = 0; i < N; i++) sum += r[i] = Math.Exp(r[i] - top);
        // no delay is below 0
        var mid = new double[N];
        Next = new double[N];
        for (int k = 0; k < K; k++) {
            int R = bell[k].Length / 2;
            for (int i = 0; i < N; i++) {
                double w = log[k][i] /= sum;
                mid[i] += w;
                if (w < 1e-9) continue;
                for (int j = Math.Max(-R, -i); j <= R && i + j < N; j++) Next[i + j] += w * bell[k][j + R];
            }
        }
        double all = Next.Sum();
        for (int i = 0; i < N; i++) Next[i] /= all;
        // the best 41 ms stretch
        int best = 0;
        double run = 0, most = -1;
        for (int i = 0; i < N; i++) {
            run += mid[i];
            if (i > 40) run -= mid[i - 41];
            if (run > most + 1e-12) {
                most = run;
                best = i;
            }
        }
        Sure = most;
        double m = 0, sp = 0;
        for (int i = Math.Max(0, best - 40); i <= best; i++) {
            m += mid[i] * (Lo + i);
            for (int k = 0; k < K; k++) sp += log[k][i] * Sds[k];
        }
        Delay = m / most;
        Spread = sp / most;
        Mid = (int)Math.Round(Delay);
        double inside = Next[Mid - Lo];
        while (Half < 5 || Half < 20 && inside < 0.95) {
            Half++;
            inside += (Mid - Half >= Lo ? Next[Mid - Half - Lo] : 0) + Next[Mid + Half - Lo];
        }
    }

    static void Add(double[][] log, double[][] bell, int[] at, double chance) {
        int n = log[0].Length;
        for (int k = 0; k < log.Length; k++) {
            var p = new double[n];
            var b = bell[k];
            int R = b.Length / 2;
            foreach (int i in at)
                for (int j = Math.Max(-R, -i); j <= R && i + j < n; j++) p[i + j] += b[j + R];
            for (int i = 0; i < n; i++) log[k][i] += Math.Log((1 - Mistake) * p[i] + Mistake * chance);
        }
    }

    // the chance that these entries contain a mistake, given what was learned before
    public double Odd(bool[] hits) {
        double p = 0;
        int c = 0;
        for (int i = 0; i < N && i < hits.Length; i++)
            if (hits[i]) {
                p += Next[i];
                c++;
            }
        double b = Mistake * Math.Max(c / (double)hits.Length, 1 / 4000.0);
        return b / (b + (1 - Mistake) * p);
    }
}
