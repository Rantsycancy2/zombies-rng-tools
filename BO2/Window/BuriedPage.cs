// The Buried page.

using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    // the buttons of the first drop, by their place in Core.FirstDrops. They are also marking keys 1 to 4.
    // Click the marked one again to take it back
    static readonly int[] DropKeys = { 2, 1, 0, 3 };
    const int HalfTop = 122, HalfHigh = 258;
    Panel pKeys;
    // the whole map with all ten spawns and nothing assumed, or the half with the five you wait for
    static bool whole;

    // part 1: the half map with the keys next to it, the character and the first drop
    void BuriedStart(Panel a) {
        MapKey(a, 198);
        lRestart.Width = 214;
        T(a, "Full map", 232, 71, 110, 26, FullMap).Set(whole);
        L(a, "Where did you spawn?  (arrow = where you look)", 14, 102, 328, 18, 9, Pal.Dim, false);
        map = new MapPanel();
        map.Changed = Marked;
        a.Controls.Add(map);
        map.SetBounds(14, HalfTop, whole ? 328 : 180, HalfHigh);
        if (whole) {
            L(a, "Keys", 14, HalfTop + HalfHigh + 7, 34, 18, 9, Pal.Dim, false);
            markB = new KeyButton[4];
            for (int i = 0; i < 4; i++) {
                markB[i] = KeyB(a, i + 1, 50 + 74 * i, HalfTop + HalfHigh + 3, 70, 24);
                markB[i].Font = new Font("Segoe UI", 8.25f);
            }
            lKeys = L(a, "", 14, HalfTop + HalfHigh + 29, 328, 28, 8.25f, Pal.Dim, false);
        } else {
            pKeys = new Panel { BackColor = Pal.Card };
            pKeys.SetBounds(200, HalfTop, 142, HalfHigh);
            a.Controls.Add(pKeys);
            L(pKeys, "Marking keys, while the game is in front", 0, 0, 142, 34, 9, Pal.Dim, false);
            markB = new KeyButton[5];
            for (int i = 0; i < 5; i++) {
                L(pKeys, (i + 1) + ".", 0, 42 + 29 * i, 18, 18, 9, Pal.Dim, false);
                markB[i] = KeyB(pKeys, i + 1, 20, 38 + 29 * i, 122, 25);
                markB[i].Font = new Font("Segoe UI", 8.25f);
            }
            lKeys = L(pKeys, "", 0, 188, 142, 70, 8.5f, Pal.Dim, false);
        }
        ShowKeyBoxes();
        if (!whole) {
            lStart = L(a, "", 14, 384, 328, 18, 9, Pal.Guess, false);
            StartButton(a, 14, 404, 328, 24);
        }
        Who(a, 438, 162, 32);
        BuriedDrops(a, 14, 530, 328, 28);
        lFit = L(a, "", 14, 572, 328, 32, 9, Pal.Tx, false);
        lSeed = L(a, "", 14, 608, 328, 18, 9, Pal.Dim, false);
        OnTop(a, 232);
    }

    // what was marked stays, but the half map has no place for a spawn outside the five
    void FullMap() {
        whole = !whole;
        startOff = false;
        if (!whole && map.Pick >= 0 && (Core.Take >> map.Pick & 1) == 0) map.Set(-1);
        Save();
        SwitchPage();
    }

    void BuriedDrops(Panel p, int x, int y, int w, int h) {
        L(p, "First drop", x, y + h / 2 - 9, 76, 18, 9, Pal.Dim, false);
        dropT = new Tog[4];
        int[] part = { 58, 60, 58, 72 };
        int left = x + 78, room = w - 78 - 12;
        for (int k = 0; k < 4; k++) {
            int v = DropKeys[k], bw = room * part[k] / part.Sum();
            dropT[v] = T(p, Brief(Core.FirstDrops[v]), left, y, bw, h, delegate {
                saw.Drop = saw.Drop == v ? -1 : v;
                ShowSaw();
                Marked();
            });
            dropT[v].Font = new Font("Segoe UI", 8.25f);
            left += bw + 4;
        }
    }

    // the map, the assumed spawns and the names of the marking keys
    void ShowHalf() {
        if (map == null || chT == null || dropT == null) return;
        bool all = whole || startOff && hasPress;
        string s = NextStep();
        Look.Put(map, new Rectangle(14, HalfTop, all ? 328 : 180, HalfHigh));
        if (pKeys != null) pKeys.Visible = !all;
        map.Half = !all;
        map.Ask = s == "spawn";
        map.Keys = all ? null : Enumerable.Range(0, 10).Select(i => {
            int k = Array.IndexOf(Core.KeySpawns, i);
            return k < 0 || markVk[k] == 0 ? null : KeyName(markVk[k]);
        }).ToArray();
        map.Invalidate();
        for (int i = 0; i < 4; i++) {
            string t = (s == "who" ? Short3(markVk[i]) : "") + People[i];
            if (chT[i].Text != t) chT[i].Text = t;
            var d = dropT[DropKeys[i]];
            t = Cut(d, (s == "drop" ? Short3(markVk[i]).Replace(":", "") : "") + Brief(Core.FirstDrops[DropKeys[i]]));
            if (d.Text != t) d.Text = t;
        }
        if (lKeys == null) return;
        string back = done.Count > 0 && markVk[3] != 0 ? "\nHold " + KeyName(markVk[3]) + " to take the last one back." : "";
        lKeys.Text = !hasPress ? whole ? "Click your spawn on the map. The keys mark your character, then the first drop."
            : "After a restart: your spawn, your character, then the first drop." : s == ""
            ? (whole && !map.Any ? "Click your spawn on the map." : "All marked.") + back : "Next: " + (s == "spawn" ? "your spawn." : s == "who" ? "who you are." : "the first drop.") + back;
    }

    void Buried() {
        // --- middle: verdict
        var b = Card(380, 366, "2.  This seed");
        lVerdict = L(b, "Restart to begin", 14, 40, 338, 58, 17, Pal.Tx, true);
        lVerdict.TextAlign = ContentAlignment.MiddleCenter;
        lVerdict.BackColor = Pal.Btn;
        lInfo = L(b, "", 14, 106, 338, 312, 10, Pal.Tx, false);
        L(b, "Keep the run only if Max Ammo is drop number", 14, 424, 338, 20, 9, Pal.Dim, false);
        ammoT = new Tog[4];
        for (int i = 0; i < 4; i++) {
            int q = i;
            ammoT[i] = T(b, (i + 1).ToString(), 14 + 86 * i, 445, 80, 28, delegate {
                ammoT[q].Set(!ammoT[q].Sel);
                Show2();
            });
            ammoT[i].Set(true);
        }
        L(b, "...and Richtofen needs none of these signs (click to avoid)", 14, 480, 338, 20, 9, Pal.Dim, false);
        signT = new Tog[5];
        int[] sx = { 14, 80, 180, 232, 298 }, sw = { 62, 96, 48, 62, 54 };
        for (int i = 0; i < 5; i++) {
            int q = i;
            signT[i] = T(b, Core.SignNames[i], sx[i], 501, sw[i], 28, delegate {
                signT[q].Set(!signT[q].Sel);
                Show2();
            });
            signT[i].Font = new Font("Segoe UI", 8.25f);
        }
        L(b, "The drop number counts every power-up since the start, random ones too, but not Carpenter or Fire Sale.", 14, 535, 338, 32, 8.5f, Pal.Dim,
            false);
        CalibrateSmall(b, 569);
    }

    void Show2() {
        if (Core.M > 1) {
            ShowNew();
            return;
        }
        if (cands.Count == 0) {
            lVerdict.Text = startMiss ? "RESTART: NOT YOUR START" : hasPress ? (Entered || startUsed ? "No seed fits" : "Pick your spawn")
                : "Restart to begin";
            lVerdict.BackColor = startMiss ? Pal.Bad : Pal.Btn;
            if (Core.DR)
                ShowRise(null, "");
            else
                lInfo.Text = startMiss ? StartGone : "";
            lSeed.Text = "";
            lFit.Text = hasPress && !startMiss && (Entered || startUsed) ? NoFit : "";
            return;
        }
        // a restart alone says little: the assumed spawns fit half of all seeds
        if (Core.M == 0 && !Entered && !Found) {
            lVerdict.Text = "Pick your spawn";
            lVerdict.BackColor = Pal.Btn;
            lInfo.Text = "";
            lSeed.Text = "";
            lFit.Text = FitText;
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
                + "% sure. " + (Assuming && !(map.Any && chr >= 0) ? "Mark your spawn and character." : saw.Parts[2] < 0 && !Assumed(1)
                ? "Look for the compressor." : saw.Parts.Any(x => x < 0) ? "Mark more parts in the middle." : map.Any && chr >= 0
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
        int no = 0;
        lInfo.Text = head + "Power-ups will drop in this order\n   "
            + string.Join("\n   ", s.Shown.Select(x => (x[0] == '"' ? "     " : ++no + ".  ") + x + (x == "Max Ammo" ? "   <<" : "")).ToArray())
            + "\n\nSigns to punch (any order)\n   Richtofen:  " + string.Join(", ", s.Signs)
            + "\n   Maxis:  " + string.Join(", ", s.Maxis)
            + "\n\nBox after a teddy\n   " + string.Join(", ", Next(s.Box));
    }

    static string[] Next(string[] all) {
        var b = all.Where(x => !x.StartsWith("Maze")).ToArray();
        int i = Array.IndexOf(b, "START");
        return b.Skip(i + 1).ToArray().Length > 0 ? b.Skip(i + 1).Take(3).ToArray() : new[] { "order is reshuffled first" };
    }
}
