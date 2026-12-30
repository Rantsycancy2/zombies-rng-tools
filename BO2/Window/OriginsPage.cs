// The Origins page.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    Place Put(Control p, int item, int v, string t, int x, int y, int w, int h) {
        var s = new Place { Item = item, V = v, Text = t, Soft = Def.Items[item].Has('u') };
        s.SetBounds(x, y, w, h);
        p.Controls.Add(s);
        s.MouseDown += (o, e) => ClickPlace(s, e.Button == MouseButtons.Right);
        places.Add(s);
        return s;
    }

    static string PlaceText(Item it, int v) {
        string l = Nice(it.Long[v]);
        return char.ToUpper(l[0]) + l.Substring(1);
    }

    void OriginsPage() {
        var m = Def;
        places.Clear();
        var a = Card(12, 300, "1.  Restart", 120);
        MapKey(a, 142);
        TimerSwitch(a, 176);
        lKeys = L(a, "", 14, 100, 272, 47, 8.5f, Pal.Dim, false);
        tBack2 = T(a, "Not a restart", 14, 149, 134, 22, NotOne);
        tClear = T(a, "Clear marks", 152, 149, 134, 22, ClearAll);
        Who(a, 178, 134, 30);
        sameC = C(a, new[] { "Ask every time" }.Concat(m.People.Select(x => "Always " + x)).ToArray(), 152, 173, 134);
        sameC.Font = new Font("Segoe UI", 8.25f);
        sameC.BringToFront();
        sameC.SelectedIndexChanged += delegate {
            if (filling || loading) return;
            always = sameC.SelectedIndex - 1;
            Save();
            if (hasPress && chr < 0 && always >= 0) {
                chr = always;
                One(chT, chr);
                Marked();
            }
        };
        L(a, "Where did you spawn?  (arrow = where you look)", 14, 264, 280, 18, 9, Pal.Dim, false);
        map = new SpawnMap();
        map.SetBounds(14, 283, 272, 150);
        map.Changed = Marked;
        a.Controls.Add(map);
        sideT = new Tog[4];
        for (int i = 0; i < 4; i++) {
            int q = i;
            sideT[i] = T(a, Sides[i], 14 + 138 * (i % 2), 437 + 25 * (i / 2), 134, 22, delegate {
                map.Marks = map.Marks == 3 << 2 * q ? 0 : 3 << 2 * q;
                map.Pick = -1;
                map.Invalidate();
                Marked();
            });
            sideT[i].Font = new Font("Segoe UI", 7.75f);
        }
        lVerdict = L(a, "", 14, 492, 272, 36, 13, Pal.Tx, true);
        lVerdict.TextAlign = ContentAlignment.MiddleCenter;
        lVerdict.BackColor = Pal.Btn;
        lNote = L(a, "", 14, 531, 272, 32, 8.5f, orange, false);
        lFit = L(a, "", 14, 564, 272, 32, 8.5f, Pal.Tx, false);
        Expects(a, 14, 594, 272, true);
        lExp.Width = lPair.Width = 168;
        lPair.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        lOther.Height = 30;
        tYes.SetBounds(184, 598, 102, 28);
        tYes.Text = "Yes, I got that";
        tYes.BringToFront();
        key.BringToFront();
        lSeed = L(a, "", 14, 0, 0, 0, 8, Pal.Dim, false);
        var b = Card(324, 650, "2.  Where is everything?", 210);
        var hint = L(b, "Click: here.   Right-click: not here.   Orange: less certain.", 228, 15, 408, 18, 8.5f, Pal.Dim, false);
        hint.TextAlign = ContentAlignment.TopRight;
        L(b, "SEEN EARLY: MARK THESE", 14, 36, 300, 15, 8, orange, true);
        L(b, "THE REST: THE TOOL TELLS YOU, OR MARK WHAT YOU SEE", 14, 153, 420, 15, 8, orange, true);
        for (int r = 0; r < Rows15.Length; r++) {
            int id = m.Find(Rows15[r]), y = (r < 3 ? 53 : 74) + 32 * r, all = m.Allowed(id);
            var it = m.Items[id];
            L(b, it.Label, 14, y + 6, 95, 18, 8.75f, Pal.Tx, false);
            var on = Enumerable.Range(0, it.Short.Length).Where(v => (all >> v & 1) == 1).ToArray();
            int w = on.Length == 3 ? 174 : 263;
            for (int k = 0; k < on.Length; k++) Put(b, id, on[k], PlaceText(it, on[k]), 110 + (w + 3) * k, y, w, 29);
        }
        L(b, "Fire torches", 14, 560, 92, 18, 8.75f, Pal.Tx, false);
        var tor = new[] { "torch1", "torch3", "torch4" };
        for (int i = 0; i < 3; i++)
            for (int v = 0; v < 2; v++) {
                int id = m.Find(tor[i]);
                var s = Put(b, id, v, (i == 0 ? "1: " : i == 1 ? "3: " : "4: ")
                    + m.Items[id].Short[v].Replace("W of the 1500 door", "W of 1500"), 110 + 177 * i + 88 * v, 555, 85, 27);
                s.Slim = true;
                s.Font = new Font("Segoe UI", 7.75f);
            }
        L(b, "Weather", 14, 600, 92, 18, 8.75f, Pal.Tx, false);
        L(b, "First snow", 110, 584, 126, 14, 7.5f, Pal.Dim, false);
        int sn = m.Find("snow");
        for (int k = 0; k < 2; k++) Put(b, sn, 1 - k, "Round " + (3 + k), 110 + 64 * k, 599, 61, 20).Slim = true;
        for (int r = 5; r < 10; r++) {
            int x = 246 + 79 * (r - 5), id = m.Find("r" + r);
            L(b, "Round " + r, x, 584, 74, 14, 7.5f, Pal.Dim, false);
            for (int v = 0; v < 2; v++) {
                var s = Put(b, id, v, v == 0 ? "Rain" : "Clear", x + 37 * v, 599, 35, 20);
                s.Slim = true;
                s.Font = new Font("Segoe UI", 7.5f);
            }
        }
        L(b, "Marking keys", 14, 635, 92, 18, 8.75f, Pal.Tx, false);
        markBox = new ComboBox[4];
        filling = true;
        for (int i = 0; i < 4; i++) {
            int q = i;
            markBox[i] = C(b, KeyNames, 110 + 74 * i, 631, 70);
            markBox[i].Font = new Font("Segoe UI", 8.25f);
            markBox[i].DropDownHeight = 420;
            markBox[i].DropDownWidth = 90;
            markBox[i].SelectedIndexChanged += delegate {
                if (!filling && !loading)
                    SetMark(q, markBox[q].SelectedIndex == 0 ? 0 : Keys2[markBox[q].SelectedIndex - 1].Item2);
            };
        }
        filling = false;
        // otherwise a marking key pressed on this window would change the list used last
        foreach (var c in markBox.Concat(new[] { key, sameC }))
            c.DropDownClosed += delegate { try { BeginInvoke((Action)(() => ActiveControl = null)); } catch { } };
        T(b, "Order", 408, 631, 62, 24, delegate {
            using (var f = new OrderBox(Normal, steps, StepName, x => { steps = x; Save(); ShowKeys(); })) {
                f.TopMost = TopMost;
                f.ShowDialog(this);
            }
        });
        top = T(b, "Stay on top", 526, 631, 110, 24, delegate {
            top.Set(!top.Sel);
            TopMost = top.Sel;
        });
        var p = Card(986, 342, "3.  What you get", 145);
        Unproven(p, 166);
        lSnow = L(p, "", 12, 38, 318, 34, 13, Pal.Tx, true);
        lSnow.TextAlign = ContentAlignment.MiddleCenter;
        lSnow.BackColor = Pal.Btn;
        board = new BoardMap { Sure = i => One1(saw.Marks[i]), Best = Best1, Open = i => saw.Marks[i] == 0 ? Def.Allowed(i)
            : saw.Marks[i] };
        board.SetBounds(12, 78, 318, 250);
        p.Controls.Add(board);
        lWhat = L(p, "", 14, 334, 316, 92, 8.75f, Pal.Tx, false);
        tDrop = T(p, "", 12, 430, 157, 24, delegate { OpenPick(Def.DropItem, 0); });
        tDrop.Font = new Font("Segoe UI", 8.5f);
        T(p, "My restart rule", 173, 430, 157, 24, OpenRule).Font = new Font("Segoe UI", 8.5f);
        lRule = L(p, "", 14, 457, 316, 16, 8.5f, Pal.Dim, false);
        lRule.AutoEllipsis = true;
        RuleButtons(p, 12, 474, 157, 20);
        tAdd = T(p, "Add run to calibration", 12, 499, 190, 26, SaveCal);
        tAdd.BackColor = Pal.Good;
        tUndo = T(p, UndoText, 206, 499, 124, 26, Undo);
        lOne = L(p, "", 14, 528, 316, 46, 8.25f, Pal.Tx, false);
        lDelay = L(p, "", 14, 575, 316, 46, 8.25f, Pal.Tx, false);
        lCal = L(p, "", 14, 622, 316, 16, 8.25f, orange, false);
        lCal.AutoEllipsis = true;
        T(p, "Forget delay (all maps)", 12, 639, 150, 21, delegate {
            Forget();
            Tell("Forgot every added run, for all maps.");
        }).Font = new Font("Segoe UI", 8f);
        RulePanel(p, 4, 36, 334, 624);
        Picker(p, 4, 36, 334, 624);
    }

    static int One1(int mask) {
        for (int i = 0; i < 31; i++)
            if (mask == 1 << i) return i;
        return -1;
    }

    int Best1(int i) {
        if (pool.Count == 0 || !hasPress) return -1;
        var o = Odds2(i);
        int b = Array.IndexOf(o, o.Max());
        return o[b] >= 0.6 || Found ? b : -1;
    }

    void ClickPlace(Place s, bool no) {
        if (!hasPress) return;
        int all = Def.Allowed(s.Item), bit = 1 << s.V, was = saw.Marks[s.Item] == 0 ? all : saw.Marks[s.Item], v = no ? was ^ bit
            : was == bit ? all : bit;
        saw.Marks[s.Item] = v == all ? 0 : v;
        Marked();
    }

    void ClearAll() {
        if (!hasPress) return;
        saw = Blank();
        map.Set(-1);
        chr = always;
        One(chT, chr);
        ruleOff = ruleMiss = false;
        done.Clear();
        skipped.Clear();
        Marked();
    }

    // the restart before the one just caught, for a key press that wasn't a restart
    class Was {
        public uint Press;
        public bool Has;
        public int Chr, Marks;
        public Seen Saw;
    }

    Was before;

    void Remember() {
        before = Core.M != 2 ? null : new Was { Press = press, Has = hasPress, Chr = chr, Marks = map.Marks, Saw = saw };
    }

    void NotOne() {
        if (!hasPress) return;
        var w = before;
        before = null;
        restarts = Math.Max(0, restarts - 1);
        done.Clear();
        skipped.Clear();
        if (w == null || !w.Has) {
            hasPress = false;
            saw = Blank();
            map.Set(-1);
            chr = -1;
            One(chT, -1);
            cands = new List<Cand>();
            pool.Clear();
            lRestart.Text = Idle;
            ShowMarks();
            ExpectedNew();
            ShowOne();
            ShowNew();
            lVerdict.Text = "Restart to begin";
            ShowBoard();
            return;
        }
        press = w.Press;
        saw = w.Saw;
        chr = w.Chr;
        map.Marks = w.Marks;
        map.Pick = One1(w.Marks);
        map.Invalidate();
        One(chT, chr);
        lRestart.Text = "Back to the one before";
        Solve();
    }

    void ShowBoard() {
        if (Core.M != 2 || Timed || lSnow == null) return;
        var m = Def;
        bool known = hasPress && pool.Count > 0, one = Found;
        var odds = new Dictionary<int, double[]>();
        foreach (var s in places) {
            var old = new { s.Mark, s.Known, s.P, s.Pick };
            double[] o;
            if (!odds.TryGetValue(s.Item, out o)) odds[s.Item] = o = Odds2(s.Item);
            int k = saw.Marks[s.Item];
            s.Mark = !hasPress || k == 0 ? 0 : (k >> s.V & 1) == 0 ? -1 : One1(k) >= 0 ? 1 : 0;
            s.Known = known;
            s.P = known ? o[s.V] : 0;
            s.Pick = known && one && o[s.V] >= 0.5 && o[s.V] == o.Max();
            if (!old.Equals(new { s.Mark, s.Known, s.P, s.Pick })) s.Invalidate();
        }
        int sn = m.Find("snow");
        var w = Odds2(sn);
        int mine = One1(saw.Marks[sn]);
        double p3 = mine == 1 ? 1 : mine == 0 ? 0 : w[1], best = Math.Max(p3, 1 - p3);
        lSnow.Text = !hasPress || pool.Count == 0 && mine < 0 ? "Snow: round 3 or 4" : best < 0.6
            ? "Snow: round 3 or 4, not sure yet" : "Snow: round " + (p3 > 0.5 ? 3 : 4)
            + (mine >= 0 ? "" : "   (" + Pc2(best) + ")");
        lSnow.BackColor = hasPress && best > 0.85 && (pool.Count > 0 || mine >= 0) ? Pal.Good : Pal.Btn;
        if (!known)
            lWhat.Text = "Green dots will show the likeliest places, blue dots what you marked.";
        else {
            var d = Answers(o => string.Join(", ",
                o.Deck.Where(x => m.May[x] != '-').Select(x => m.May[x] == '?' ? "(" + Brief(m.Deck[x]) + ")" : Brief(m.Deck[x]))
                .ToArray()));
            var r = Answers(o => string.Join(",", new[] { o.Val[m.BoxItem] }.Concat(m.After(o)).Select(x => "" + x).ToArray()));
            var g = Answers(o => ValsOf(o, "ring1", "ring2", "ring3", "ring4"));
            Func<double, string> pc = v => one && v > 0.99 ? "" : "  (" + Pc2(v) + ")";
            lWhat.Text = "Drops: " + string.Join(", ",
                d[0].Key.Deck.Where(x => m.May[x] != '-')
                .Select(x => m.May[x] == '?' ? "(" + Brief(m.Deck[x]) + ")" : Brief(m.Deck[x])).ToArray()) + pc(d[0].Value)
                + "\nBox: " + string.Join(", then ",
                new[] { r[0].Key.Val[m.BoxItem] }.Concat(m.After(r[0].Key)).Take(4).Select(x => m.Items[m.BoxItem].Short[x])
                .ToArray()) + pc(r[0].Value) + "\nWind Staff rings, hits needed from the smallest: "
                + string.Join(", ", new[] { "ring1", "ring2", "ring3", "ring4" }.Select(k => "" + (3 - g[0].Key.Val[m.Find(k)]))
                .ToArray()) + pc(g[0].Value);
        }
        int dr = saw.Marks[m.DropItem];
        tDrop.Text = Cut(tDrop, "First drop: "
            + (dr == 0 ? "not seen" : MaskText(m.Items[m.DropItem], dr, m.Allowed(m.DropItem))));
        tDrop.Set(dr != 0);
        tBack2.Enabled = tClear.Enabled = hasPress;
        board.Invalidate();
        ShowKeys();
    }
}
