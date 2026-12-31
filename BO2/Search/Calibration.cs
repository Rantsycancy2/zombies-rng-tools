// Saving a restart as a calibration run, and which runs count for which map.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    Seen Saw() {
        var s = saw.Copy();
        s.Press = press;
        s.Char = chr;
        s.Map = Core.M;
        s.Spawns = Core.M > 0 ? map.Marks : map.Pick < 0 ? 0 : 1 << map.Pick;
        return s;
    }

    // what you enter by hand doesn't turn the map away from the spawns
    void Marked() {
        FixDrops();
        marking = true;
        Solve();
        marking = false;
    }

    void ShowSaw() {
        if (Core.M > 1) {
            ShowMarks();
            return;
        }
        if (dropT != null) One(dropT, saw.Drop);
        if (partT == null) return;
        for (int i = 0; i < 7; i++) {
            int part = RulePart[i], need = Needs(i);
            bool a = Assumed(i);
            One(partT[part], saw.Parts[part]);
            for (int k = 0; k < 2; k++) partT[part][k].Frame(a && k == need);
            takenL[part].Visible = a;
        }
        bool on = Assuming;
        if (tOff != null) tOff.Visible = on || hasPress && Broken != "";
        if (tRight != null) tRight.Visible = on;
        ShowKeys();
    }

    void Calibrate(Panel p, int y) {
        tAdd = T(p, "Add run to calibration", 14, y, 204, 30, SaveCal);
        tAdd.BackColor = Pal.Good;
        tUndo = T(p, UndoText, 224, y, 128, 30, Undo);
        lDelay = L(p, "", 14, y + 38, 338, 54, 9, Pal.Tx, false);
        lCal = L(p, "", 14, y + 96, 338, 82, 9, orange, false);
        T(p, "Forget delay (all maps)", 14, 634, 170, 24, delegate {
            Forget();
            Tell("Forgot every added run, for all maps.");
        });
        ShowSaw();
    }

    // the other maps have no third part, or no room there: three buttons, one line and the delay under the answers. A message takes the
    // place of the line
    void CalibrateSmall(Panel p, int y, int w = 338) {
        tAdd = T(p, "Add run to calibration", 14, y, 142, 26, SaveCal);
        tAdd.BackColor = Pal.Good;
        tUndo = T(p, UndoText, 160, y, 104, 26, Undo);
        // it takes every run of every map, so it asks first
        Tog f = null;
        f = T(p, "Forget delay", 268, y, 84, 26, delegate {
            if (f.Text != "Sure?") {
                f.Text = "Sure?";
                f.BackColor = Pal.Bad;
                Tell("This forgets every added run, for all maps. Click again to do it, or move the mouse away.");
                return;
            }
            f.Text = "Forget delay";
            f.BackColor = Pal.Btn;
            Forget();
            Tell("Forgot every added run, for all maps.");
        });
        f.MouseLeave += delegate {
            if (f.Text != "Sure?") return;
            f.Text = "Forget delay";
            f.BackColor = Pal.Btn;
            Tell("");
        };
        foreach (var t in new[] { tAdd, tUndo, f }) t.Font = new Font("Segoe UI", 8.25f);
        lFrom = L(p, "", 14, y + 73, w, 16, 8.25f, Pal.Dim, false);
        var one = lOne = L(p, "", 14, y + 28, w, 45, 8.25f, Pal.Tx, false);
        var cal = lCal = L(p, "", 14, y + 28, w, 45, 8.25f, orange, false);
        cal.Visible = false;
        cal.TextChanged += delegate {
            cal.Visible = cal.Text != "";
            one.Visible = cal.Text == "";
        };
    }

    // Only the 20 newest of them count; older ones stay in the file and come back after an undo. A map's own runs go before
    // borrowed ones. "all": with this restart, if it was added
    List<Seen> Used(bool all = true) {
        bool alone = Alone;
        var c = cals.Where(x => all || !hasPress || x.Press != press);
        var own = c.Where(x => x.Map == Core.M && (!alone || Core.DR || x.Exact > -1000)).ToList();
        own = own.Skip(own.Count - Newest).ToList();
        if (alone) return own;
        var lent = c.Where(Lends).ToList();
        return lent.Skip(lent.Count + own.Count - Newest).Concat(own).ToList();
    }

    // the oldest of all: seeds typed on Buried's page in older versions
    List<double> Typed(bool all = true) {
        return Alone && Core.M > 0 ? new List<double>() : delays.Skip(delays.Count + Used(all).Count - Newest).ToList();
    }

    // the delay as learned so far; without this restart unless "all", so that a saved restart isn't used to find its own seed.
    // null = nothing learned yet
    Timing Learned(bool all) {
        var c = Used(all);
        var ty = Typed(all);
        if (c.Count + ty.Count == 0) return null;
        string k = shift + "|" + string.Join("|",
            ty.Select(x => x.ToString(CultureInfo.InvariantCulture)).Concat(c.Select(x => x.ToString())).ToArray());
        Timing t;
        if (!learned.TryGetValue(k, out t)) {
            if (learned.Count > 5) learned.Clear();
            learned[k] = t = new Timing(ty.Concat(c.Where(x => x.Exact > -1000).Select(x => (double)x.Exact)).ToList(),
                c.Where(x => x.Exact == -1000).ToList(), shift);
        }
        return t;
    }

    // ---- Buried only adds a run when a single delay in the whole range fits it. The range starts at 0 until Buried has 5 runs,
    // so that a borrowed delay can't confirm itself.
    // Until 3 runs of either map agree on a delay it is wide: on another PC the delay can be over 40 ms, and then a narrow range
    // would find single seeds that are all wrong
    void Range(out int lo, out int hi) {
        lo = 0;
        hi = 40;
        var t = Learned(false);
        if (!Alone) {
            hi = Settled(t) ? Math.Max(40, (int)Math.Round(t.Delay) + Math.Max(12, (int)Math.Ceiling(3 * t.Spread))) : Wide;
            return;
        }
        if (t == null || t.Sure < 0.8) return;
        int h = Math.Max(Math.Max(12, t.Half), (int)Math.Ceiling(3 * t.Spread)), m = (int)Math.Round(t.Delay);
        lo = Math.Max(0, m - h);
        hi = m + h;
    }

    void ShowOne() {
        if (lOne == null) return;
        int lo, hi;
        Range(out lo, out hi);
        string r = "from " + lo + " to " + hi + " ms", t;
        bool ok = false;
        if (!hasPress)
            t = "To add a run, restart with your key, then enter what you see.";
        else if (!Entered)
            t = (TakeStart && Core.M > 1 ? "Enter your character and two or three marks." : Core.M > 1 ? "Enter your spawn, character and a few marks." : hi > 60
                ? "Enter your spawn, character and first drop." : "Enter your spawn and first drop.")
                + " A run counts once 1 seed is left " + r + ".";
        else {
            var s = Saw();
            int n = Seeds(s, shift, lo, hi).Length;
            ok = n == 1;
            var more = new[] { s.Spawns == 0 && !(TakeStart && Core.M > 1) ? "spawn" : "", s.Char < 0 ? "character" : "", Core.M > 1
                ? ((Core.M == 4 ? Depot < 0 || BusClues.Any(k => s.Marks[Def.Find(k)] == 0) : s.Marks.Where((x, i) => x == 0 && Def.Items[i].Has('q')).Any()) ? "another mark" : "") : s.Drop < 0
                ? "first drop" : "" }.Where(x => x != "").ToArray();
            string add = more.Length == 0 ? (Core.M > 2 ? "Nothing left to mark here." : Core.M > 1 ? "Mark more on the right." : "Nothing left to enter.")
                : ("Add your " + string.Join(" or ", more) + ".").Replace("your another", "another");
            t = ok ? "1 of 1: only one seed fits with a delay " + r + "." : Found && n > 1 ? "Can't be added yet: " + n
                + " seeds fit " + r + ". " + "Runs are judged over that wider range, so a wrong delay can't confirm itself. " + add : Found && n == 0
                ? "Can't be added: a run must have a delay " + r + ", and this one took " + DelayOf(cands[0]) + " ms." : n == 0
                ? "No seed fits with a delay " + r + ". Check your entries."
                + (Settled(Learned(false)) ? "" : " If they are right, add runs on Die Rise first.") : n
                + " seeds still fit with a delay " + r + ". "
                + (more.Length == 0 && Core.M < 2 ? "Nothing left to enter, so this restart can't be added." : add);
        }
        lOne.Text = t;
        tAdd.Enabled = ok;
        tAdd.BackColor = ok ? Pal.Good : Pal.Btn;
    }

    // true = this restart was in there already
    bool Keep(Seen s) {
        bool again = cals.RemoveAll(x => x.Press == s.Press) > 0;
        cals.Add(s);
        if (cals.Count(x => x.Map == s.Map) > 500) cals.Remove(cals.First(x => x.Map == s.Map));
        Save();
        ShowDelay();
        Solve();
        return again;
    }

    void SaveCal() {
        if (!hasPress) {
            Tell("Restart with your key first, then enter what you see.");
            return;
        }
        var s = Saw();
        if (!s.Any) {
            Tell(Assuming ? "Assumed parts don't count as seen. If they are right, press These are right first." : Core.DR
                ? "Nothing entered yet. Mark some parts first." : Core.M > 1
                ? "Nothing entered yet. Mark your spawn, character and some of the places."
                : "Nothing entered yet. Mark your spawn, character or first drop.");
            return;
        }
        if (!Core.DR) {
            int lo, hi;
            Range(out lo, out hi);
            var f = Seeds(s, shift, lo, hi);
            if (f.Length != 1) {
                ShowOne();
                return;
            }
            s.Exact = f[0];
            bool had = Keep(s);
            Tell((had ? "Updated this run: " : "Added. ") + "This restart took " + f[0] + " ms."
                + (Own == 5 && !had ? " From now on " + Names[Core.M] + " uses only its own runs." : ""));
            return;
        }
        var before = Learned(false);
        var h = Timing.Hits(s, shift, before == null ? Timing.Hi - Timing.Lo + 1 : before.N);
        int n = h.Count(x => x);
        if (n == 0) {
            Tell("Not added: no seed fits all of this. Something is entered wrong. "
                + (Core.DR ? "Check the parts, spawns and character." : "Check the spawn, character and first drop."));
            return;
        }
        if (n > h.Length / 10) {
            Tell((Found ? "Seed found, but not added: about 1 in " + Math.Round(h.Length / (double)n)
                + " of all seeds fits this, so a wrong delay could confirm itself. "
                : "Not added: this adds too little, because about 1 in " + Math.Round(h.Length / (double)n) + " seeds fits it. ")
                + (Core.DR ? "Enter more parts, your character or fewer spawns." : "Enter your spawn and character too."));
            return;
        }
        bool again = Keep(s);
        Tell(before != null && before.Odd(h) > 0.5
            ? "Added, but no seed near the learned delay fits. One entry is probably wrong, so it counts for very little. Fix it and add it again, or press Undo last."
            : (again ? "Updated this run. " : "Added. ")
            + (n == 1 ? "One seed fits it." : n + " seeds fit it. All of them were weighed by their delay.")
            + (Assuming ? " Assumed parts weren't counted." : ""));
    }

    void Undo() {
        int i = cals.FindLastIndex(x => x.Map == Core.M);
        if (i < 0) return;
        var c = cals[i];
        cals.RemoveAt(i);
        Save();
        ShowDelay();
        Solve();
        Tell("Removed the last " + Names[c.Map] + " run (restart at uptime " + Up(c.Press) + "). "
            + cals.Count(x => x.Map == c.Map) + " left.");
    }
}
