// The Buried page.

using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    void Buried() {
        // --- middle: verdict
        var b = Card(380, 366, "2.  This seed");
        lVerdict = L(b, "Restart to begin", 14, 40, 338, 58, 17, Pal.Tx, true);
        lVerdict.TextAlign = ContentAlignment.MiddleCenter;
        lVerdict.BackColor = Pal.Btn;
        lInfo = L(b, "", 14, 110, 338, 372, 10, Pal.Tx, false);
        L(b, "Keep the run only if Max Ammo is drop number", 14, 492, 338, 20, 9, Pal.Dim, false);
        ammoT = new Tog[4];
        for (int i = 0; i < 4; i++) {
            int q = i;
            ammoT[i] = T(b, (i + 1).ToString(), 14 + 86 * i, 514, 80, 30, delegate {
                ammoT[q].Set(!ammoT[q].Sel);
                Show2();
            });
            ammoT[i].Set(true);
        }
        L(b, "...and none of these signs is needed (click to avoid)", 14, 556, 338, 20, 9, Pal.Dim, false);
        signT = new Tog[5];
        int[] sx = { 14, 80, 180, 232, 298 }, sw = { 62, 96, 48, 62, 54 };
        for (int i = 0; i < 5; i++) {
            int q = i;
            signT[i] = T(b, Core.SignNames[i], sx[i], 578, sw[i], 30, delegate {
                signT[q].Set(!signT[q].Sel);
                Show2();
            });
            signT[i].Font = new Font("Segoe UI", 8.25f);
        }
        L(b, "The drop number counts every power-up since the start, including random ones.", 14, 618, 338, 34, 8.5f, Pal.Dim,
            false);
    }

    void Show2() {
        if (Timed) {
            ShowTimed();
            return;
        }
        if (Core.M > 1) {
            ShowNew();
            return;
        }
        if (cands.Count == 0) {
            lVerdict.Text = hasPress ? (Entered ? "No seed fits" : "Pick your spawn") : "Restart to begin";
            lVerdict.BackColor = Pal.Btn;
            if (Core.DR)
                ShowRise(null, "");
            else
                lInfo.Text = "";
            lSeed.Text = "";
            lFit.Text = hasPress && Entered ? NoFit : "";
            return;
        }
        double g = cands.Where(c => GoodSeed(c.S)).Sum(c => c.W);
        var s = cands[0].S;
        bool one = cands[0].W > 0.9;
        lFit.Text = FitText;
        lSeed.Text = one ? "Seed " + s.T + "   (uptime " + Up(s.T) + ")" : "";
        if (g > 0.95) {
            lVerdict.Text = Assuming ? "KEEP if your rule holds" : "KEEP THIS RUN";
            lVerdict.BackColor = Pal.Good;
        } else if (g < 0.05) {
            lVerdict.Text = "RESTART";
            lVerdict.BackColor = Pal.Bad;
        } else {
            lVerdict.Text = (100 * g).ToString("0") + "% good: enter more";
            lVerdict.BackColor = Pal.Warn;
        }
        if (Core.DR && Broken != "") {
            lVerdict.Text = "RESTART: YOUR RULE";
            lVerdict.BackColor = Pal.Bad;
        }
        if (Core.DR) {
            ShowRise(cands[0].W < 0.4 ? null : s, one || ruleFar ? Doubt : cands[0].W < 0.4
                ? "Too many seeds still fit. Enter more of what you see." : "BEST GUESS ONLY, " + (100 * cands[0].W).ToString("0")
                + "% sure. " + (Assuming && !(map.Any && chr >= 0) ? "Mark your spawn and character." : comp < 0 && !Assumed(1)
                ? "Look for the compressor." : saw.Parts.Any(x => x < 0) ? "Mark more parts on the right." : map.Any && chr >= 0
                ? "" : "Mark your spawn and character."));
            return;
        }
        if (cands[0].W < 0.4) {
            lInfo.Text =
                "Too many seeds still fit to show a useful guess.\n\nSet both your spawn and character. If that isn't enough, add the first drop.";
            return;
        }
        string head = one ? (Doubt == "" ? "" : Doubt + "\n\n") : "BEST GUESS ONLY, " + (100 * cands[0].W).ToString("0")
            + "% sure. Adding more runs makes it surer.\n\n";
        var dr = Extra1 ? new[] { Core.FirstDrops[saw.Drop] }.Concat(s.Drops).ToArray() : s.Drops;
        lInfo.Text = head + "Power-ups will drop in this order\n   "
            + string.Join("\n   ", dr.Select((x, i) => (i + 1) + ".  " + x + (x == "Max Ammo" ? "   <<" : "")).ToArray())
            + "\n\nSigns to punch (any order)\n   " + string.Join(",  ", s.Signs)
            + "\n\nMaze walls, in the order they come up\n   "
            + string.Join("\n   ", Enumerable.Range(1, 5).Select(i => i + ".  " + Core.MazeNames[s.Maze[i]]).ToArray())
            + "\n\nBox after a teddy\n   " + string.Join(", ", Next(s.Box));
    }

    static string[] Next(string[] all) {
        var b = all.Where(x => !x.StartsWith("Maze")).ToArray();
        int i = Array.IndexOf(b, "START");
        return b.Skip(i + 1).ToArray().Length > 0 ? b.Skip(i + 1).Take(3).ToArray() : new[] { "order is reshuffled first" };
    }

    // Buried's third column
    void FirstDrop(Panel p) {
        L(p, "The more you enter here, the better it can pin down your seed.", 14, 38, 338, 20, 8.5f, Pal.Dim, false);
        L(p, "First drop", 14, 76, 200, 20, 9.5f, Pal.Tx, false);
        var t = new Tog[7];
        for (int k = 0; k < 7; k++) {
            int v = k - 1;
            Action set = delegate {
                saw.Drop = v;
                ShowSaw();
                Solve();
            };
            t[k] = k == 0 ? T(p, "Not seen", 266, 76, 86, 19, set)
                : T(p, Core.FirstDrops[v], 14 + 114 * (v % 3), 100 + 32 * (v / 3), 110, 28, set);
            t[k].Font = new Font("Segoe UI", k == 0 ? 8f : 8.5f);
        }
        L(p, "The first normal power-up a zombie drops in the game. Carpenter needs 5 open windows, Fire Sale a moved box.", 14,
            168, 338, 34, 8.5f, Pal.Dim, false);
        dropT = t;
        Calibrate(p, 218);
    }
}
