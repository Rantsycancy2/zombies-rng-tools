// The countdown to the key press.

using System;
using System.Globalization;
using System.Linq;
using System.Threading;

public partial class Helper {
    // the best moment a countdown can still reach within 10 seconds
    void Quickly() {
        var t = Model();
        if (aim != null || !Ready(t)) return;
        var f = new Odds(t, PressSd);
        uint from = unchecked((uint)(long)(Uptime.Now() + Bias) + 3000 + (uint)f.Delay - (uint)Plan.Lead(f));
        var h = Plan.Scan(Want, Tk, from, Plan.Need(f, 7000));
        double share = rate >= 0 ? rate : h.Count(x => x) / (double)h.Length;
        var r = Plan.Find(h, from, f, share, within[Mi] > 0 ? within[Mi] : f.Auto, new[] { 7000 });
        if (r.Count == 0) {
            lSay.Text = "No good moment in the next 10 seconds. Press it again to look further, or ask for less.";
            return;
        }
        Arm(r[0]);
    }

    void Practice() {
        if (aim != null) return;
        var t = Model();
        Arm(new Spot { Seed = unchecked((uint)(long)(Uptime.Now() + Bias) + 10000 + (uint)DelayNow), Within = 0, Chance = -1 });
    }

    // ---- the countdown
    void Arm(Spot p) {
        if (aim != null || vk == 0) return;
        Uptime.Sync();
        var t = Model();
        var x = new Aim { Seed = p.Seed, Press = unchecked(p.Seed - (uint)DelayNow), Within = p.Within, Share = p.Share,
            Chance = p.Chance, Practice = p.Within == 0, Exact = t == null ? 0 : new Odds(t, PressSd).Exact };
        double now = Uptime.Now();
        x.Cue = now + unchecked((int)(x.Press - (uint)(long)now)) - (now - Math.Floor(now)) + 0.5 - Bias;
        if (x.Cue < now + 1500) {
            Replan();
            return;
        }
        aim = x;
        shot = null;
        early = "";
        clock.Went = 0;
        beat.Interval = 15;
        Tab(0);
        Beeps();
        new Thread(() => Marks(x)) { IsBackground = true, Priority = ThreadPriority.Highest }.Start();
        Expect(x);
        Show2();
        ShowPlans();
        Beat();
    }

    void Beeps() {
        Hush();
        if (sound) beep = new Beeper(Uptime.Qpc(aim.Cue));
    }

    void Hush() {
        if (beep != null) beep.Off = true;
        beep = null;
    }

    void Disarm() {
        aim = null;
        Hush();
        if (beat != null) beat.Interval = 33;
        if (clock == null || clock.IsDisposed) return;
        clock.Set("Ready", "", 0, false);
    }

    // wakes the page exactly at every lamp and at GO, however busy the page's own timer is
    void Marks(Aim x) {
        for (int i = 4; i >= 0; i--) {
            double at = x.Cue - 1000 * i, left;
            while ((left = at - Uptime.Now()) > 0) {
                if (aim != x || stop) return;
                if (left > 2.5)
                    Thread.Sleep(left > 60 ? 40 : 1);
                else
                    Thread.SpinWait(50);
            }
            if (left < -500) continue;
            try {
                BeginInvoke((Action)(() => {
                    if (aim == x) {
                        Beat();
                        clock.Update();
                    }
                }));
            } catch {
                return;
            }
        }
    }

    void Beat() {
        if (!Timed) return;
        double now = Uptime.Now();
        if (aim == null) {
            if (plans.Count > 0 || rate == 0) {
                if (now - planned > 30000 && !planning || plans.Count > 0 && !planning && Until(plans[0], now) < 3500)
                    Replan();
                else
                    ShowPlans();
            }
            return;
        }
        double left = aim.Cue - now;
        if (left < -1500) {
            shot = null;
            bool p = aim.Practice;
            Disarm();
            lVerdict.Text = "No press caught";
            lSay.Text = "No " + key.Text + " press near GO. Pick another moment.";
            Soon();
            return;
        }
        int lamps = left > 4000 ? 0 : left > 3000 ? 1 : left > 2000 ? 2 : left > 1000 ? 3 : left > 0 ? 4 : 5;
        clock.Set(left <= 0 ? "GO" : Ms(left, false), beep != null && beep.Error != null ? "No sound device. Follow the lamps."
            : "Press " + key.Text + (sound ? " on the long beep" : " on GO"), lamps, left <= 0);
    }

    // a caught restart key while a target is running
    void Caught(uint t) {
        shot = null;
        if (!Timed) return;
        if (aim == null) {
            clock.Set("Ready", "", 0, false);
            Tab(1);
            return;
        }
        var x = aim;
        int late = unchecked((int)(t - x.Press));
        double off = late + Bias;
        if (off < -250) {
            early = "The press " + (-off / 1000).ToString("0.0", CultureInfo.InvariantCulture)
                + " s before GO wasn't counted. The countdown goes on.";
            return;
        }
        x.Err = late;
        shot = x;
        aim = null;
        beat.Interval = 33;
        bool fits = off <= 250;
        if (fits) {
            habit.Add((int)Math.Round(off));
            if (habit.Count > 20) habit.RemoveAt(0);
            SaveTimer();
            ShowHabit();
        }
        early = fits ? "" : "That's too far off to count towards your timing. ";
        clock.Set(late == 0 ? "0 ms" : (late > 0 ? "+" : "-") + Math.Abs(late) + " ms", late == 0 ? "exactly on the target"
            : late > 0 ? "late" : "early", 0, false);
        Tab(1);
        Soon();
    }
}
