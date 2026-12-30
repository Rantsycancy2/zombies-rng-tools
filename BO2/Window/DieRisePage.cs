// The Die Rise page.

using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    void Views(Control a) {
        viewT = new Tog[2];
        for (int i = 0; i < 2; i++) {
            int q = i;
            viewT[i] = T(a, i == 0 ? "Spawns" : "Parts", 228 + 64 * i, 103, 62, 21, delegate {
                pinned = q == 0;
                View(q == 1);
            });
            viewT[i].Font = new Font("Segoe UI", 8f);
        }
        tClear = T(map, "Clear", map.Width - 58, 6, 52, 22, delegate {
            map.Set(-1);
            Marked();
        });
        tClear.Font = new Font("Segoe UI", 8f);
        View(false);
    }

    void View(bool parts) {
        if (viewT == null) return;
        var m = (RiseMap)map;
        m.ShowParts = parts;
        tClear.Visible = !parts;
        One(viewT, parts ? 1 : 0);
        m.Invalidate();
    }

    // only what a Richtofen run needs from the first rolls: the part spots and the tower order
    void ThisSeed(Panel b) {
        lVerdict = L(b, "Restart to begin", 14, 0, 338, 58, 17, Pal.Tx, true);
        lVerdict.TextAlign = ContentAlignment.MiddleCenter;
        lVerdict.BackColor = Pal.Btn;
        lNote = L(b, "", 14, 62, 338, 18, 8.5f, orange, false);
        lComp = L(b, "Compressor in the spawn room?", 14, 90, 186, 18, 9, Pal.Dim, false);
        compT = new Tog[2];
        for (int i = 0; i < 2; i++) {
            int q = i;
            compT[i] = T(b, i == 0 ? "Yes" : "No", 206 + 74 * i, 86, 72, 26, delegate {
                comp = comp == 1 - q ? -1 : 1 - q;
                Solve();
            });
        }
        lPower = L(b, "", 14, 118, 338, 24, 11, Pal.Tx, true);
        tower = new TowerPanel();
        tower.SetBounds(14, 146, 142, 120);
        b.Controls.Add(tower);
        L(b, "Punch the tower", 172, 146, 180, 20, 9, Pal.Dim, false);
        lTower = L(b, "", 172, 166, 180, 100, 13, Pal.Tx, true);
        lSpot = new Label[8];
        int[] row = { 4, 5, 6, 7, 0, 1, 2, 3 };
        L(b, "Sliquifier", 14, 272, 338, 20, 9, Pal.Dim, false);
        L(b, "Trample Steam  (also marked on the map: press Parts)", 14, 386, 338, 20, 9, Pal.Dim, false);
        for (int k = 0; k < 8; k++) {
            int i = row[k], y = k < 4 ? 292 + 22 * k : 406 + 22 * (k - 4);
            bool pedal = i == 7;
            L(b, pedal ? "Foot pedal" : Rise.PartNames[i], 14, y, 100, 22, 10.5f, pedal ? Pal.Dim : Pal.Tx, false);
            lSpot[i] = L(b, pedal ? "power floor, always" : "", 118, y, 234, 22, 10.5f, pedal ? Pal.Dim : Pal.Tx, !pedal);
        }
        L(b, "Restart if this many moving parts are on the power floor", 14, 502, 338, 18, 9, Pal.Dim, false);
        limT = new Tog[3];
        for (int i = 0; i < 3; i++) {
            int q = i;
            limT[i] = T(b, i == 0 ? "1 or more" : i == 1 ? "2 or more" : "all 3", 14 + 114 * i, 521, 110, 26, delegate {
                limit = q + 1;
                One(limT, q);
                Save();
                Show2();
            });
        }
        One(limT, limit - 1);
        RuleRows(b);
    }

    void ShowRise(SeedInfo s, string note) {
        lNote.Text = note;
        tower.Order = s == null ? null : s.Tower;
        tower.Invalidate();
        var m = (RiseMap)map;
        m.Parts = s == null ? null : s.Parts;
        m.Invalidate();
        for (int i = 0; i < 7; i++) {
            lSpot[i].Text = s == null ? "" : Rise.Spots[i][s.Parts[i]];
            lSpot[i].ForeColor = lSpot[i].Text == "power floor" ? orange : Pal.Tx;
        }
        for (int i = 0; i < 4; i++) {
            var l = lSpot[RulePart[i]];
            bool a = Assumed(i);
            if (a) {
                l.Text = Rise.Spots[RulePart[i]][Needs(i)] + " (assumed)";
                l.ForeColor = Pal.Guess;
            }
            float z = a ? 9f : 10.5f;
            if (l.Font.Size != z) l.Font = new Font("Segoe UI", z, FontStyle.Bold);
        }
        if (Broken != "")
            lNote.Text = "Your rule says restart: "
                + (Broken.Split(',').Length > 1 ? Broken.Split(',').Length + " parts break it" : Broken) + ".";
        else if (ruleMiss) lNote.Text = "Your restart rule fits no seed here, so it isn't used.";
        if (s == null) {
            lTower.Text = lPower.Text = "";
            return;
        }
        var up = Rise.OnPower(s);
        lTower.Text = string.Join("\n", s.Tower.Select((x, i) => (i + 1) + ".  " + x).ToArray());
        lPower.ForeColor = GoodRise(s) ? Pal.Tx : orange;
        lPower.Text = up.Length == 0 ? "Nothing extra on the power floor" : "On the power floor:  " + string.Join(", ", up);
        if (cands[0].W > 0.9 && map.Any && !m.ShowParts && !pinned && !marking && Entered) View(true);
    }

    // what you see on every restart, what the seed holds, and more that you can enter
    void Rises() {
        var a = Card(12, 368, "1.  Restart", 150);
        MapKey(a, 210);
        TimerSwitch(a, 244);
        L(a, "Where did you spawn?", 14, 106, 200, 20, 9, Pal.Dim, false);
        map = new RiseMap();
        map.SetBounds(14, 128, 340, 340);
        map.Changed = Marked;
        a.Controls.Add(map);
        Views(a);
        Who(a, 474, 168, 32);
        Expects(a, 14, 558, 340, true);
        lSeed = L(a, "", 14, 613, 340, 17, 9, Pal.Dim, false);
        lFit = L(a, "", 14, 631, 226, 32, 9, Pal.Tx, false);
        OnTop(a, 244);
        var b = new Panel { BackColor = Pal.Card };
        b.SetBounds(0, 40, 366, 620);
        Card(392, 366, "2.  This seed").Controls.Add(b);
        ThisSeed(b);
        More(Card(770, 366, "3.  Additional information"));
    }

    // the compressor question: 1 = in the spawn room
    int comp {
        get { return saw.Parts[2] < 0 ? -1 : 1 - saw.Parts[2]; }
        set {
            saw.Parts[2] = value < 0 ? -1 : 1 - value;
            ShowSaw();
        }
    }

    bool Entered {
        get {
            return map.Any || chr >= 0 || saw.Drop >= 0 || saw.Parts.Any(x => x >= 0) || saw.Marks != null
                && saw.Marks.Any(x => x != 0);
        }
    }
}
