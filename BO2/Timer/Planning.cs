// The list of moments to pick from.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

public partial class Helper {
    void Replan() {
        int no = ++planNo;
        planned = Uptime.Now();
        if (aim != null) return;
        var t = Model();
        if (!Ready(t) || Clash || Want.Empty) {
            plans = new List<Spot>();
            rate = -1;
            planning = false;
            ShowPlans();
            return;
        }
        planning = true;
        var g = Goal.Parse(Want.ToString());
        int tk = Tk;
        int w = within[Mi];
        double sd = PressSd, now = planned;
        ShowPlans();
        ThreadPool.QueueUserWorkItem(delegate {
            List<Spot> r = null;
            double share = 0;
            Odds f = null;
            try {
                f = new Odds(t, sd);
                uint from = unchecked((uint)(long)now + 8000 + (uint)f.Delay - (uint)Plan.Lead(f));
                int n = Plan.Need(f, Plan.Limits[2]);
                lock (scanLock) {
                    if (no != planNo) return;
                    var h = Hits(g, tk, from, n);
                    share = h.Count(x => x) / (double)n;
                    r = Plan.Find(h, from, f, share, w > 0 ? w : f.Auto, Plan.Limits);
                }
            } catch {
                r = new List<Spot>();
            }
            try {
                BeginInvoke((Action)(() => {
                    if (no != planNo || aim != null) return;
                    plans = r;
                    rate = share;
                    planning = false;
                    exact = f == null ? 0 : f.Exact;
                    if (f != null) autoW = f.Auto;
                    ShowAuto();
                    ShowPlans();
                }));
            } catch {
            }
        });
    }

    // seeds looked at before are kept, so that only the newest minute or so has to be worked out
    bool[] Hits(Goal g, int tk, uint from, int n) {
        string k = g + "|" + tk;
        var h = new bool[n];
        int have = 0;
        if (k == scanKey && scan != null) {
            int skip = unchecked((int)(from - scanFrom));
            if (skip >= 0 && skip < scan.Length) {
                have = Math.Min(n, scan.Length - skip);
                Array.Copy(scan, skip, h, 0, have);
            }
        }
        if (have < n) Plan.Scan(g, tk, unchecked(from + (uint)have), n - have).CopyTo(h, have);
        scanKey = k;
        scanFrom = from;
        scan = h;
        return h;
    }

    // always with milliseconds: 1:23.456, and 4.217 below a minute unless "full"
    static string Ms(double left, bool full) {
        int t = (int)Math.Max(0, Math.Floor(left));
        return t < 60000 && !full ? t / 1000 + "." + (t % 1000).ToString("000") : t / 60000 + ":" + (t / 1000 % 60).ToString("00")
            + "." + (t % 1000).ToString("000");
    }

    void ShowPlans() {
        bool on = aim != null, ready = Ready(Model());
        tStop.Visible = on;
        tTry.Visible = !on;
        tQuick.Visible = !on && ready && !Clash && !Want.Empty;
        double now = Uptime.Now();
        for (int i = 0; i < 3; i++) {
            bool v = !on && i < plans.Count;
            if (v) {
                var p = plans[i];
                string w = "in " + Ms(Until(p, now), true) + "    " + Pc(p.Share) + " of seeds within " + p.Within
                    + " ms    your chance " + Pc(p.Chance).Replace("under ", "<");
                if (planT[i].Text != w) planT[i].Text = w;
            }
            if (planT[i].Visible != v) planT[i].Visible = v;
        }
        string t = on ? "" : !ready ?
            "The timer needs your restart delay first. Add a few runs under What you got, or do practice countdowns and add those."
            : Clash ? "Your restart rule and a part spot you picked don't agree. Change one of them, or untick the rule."
            : Want.Empty ? "Choose something under What you want. Practice teaches the tool how early or late you press."
            : planning && plans.Count == 0 ? "Looking through the next 15 minutes..." : plans.Count == 0
            ? "Nothing in the next 15 minutes gives all of this. Ask for less." : "A random restart gives this " + Pc(rate)
            + " of the time. The exact millisecond is a " + Pc(exact) + " shot at any moment.";
        if (lNext.Text != t) lNext.Text = t;
    }

    int DelayNow {
        get {
            var t = Model();
            return t == null ? 0 : (int)Math.Round(t.Delay);
        }
    }
}
