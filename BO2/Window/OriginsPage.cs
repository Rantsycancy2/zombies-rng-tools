// The Origins page.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    void OriginsPage() {
        var m = Def;
        places.Clear();
        var a = Card(12, 300, "1.  Restart", 120);
        MapKey(a, 142);
        lRestart.Width = 158;
        tBack2 = T(a, "Not a restart", 176, 71, 110, 26, NotOne);
        lKeys = L(a, "", 14, 100, 272, 47, 8.5f, Pal.Dim, false);
        tClear = T(a, "Clear marks", 152, 147, 134, 19, ClearAll);
        tClear.Font = new Font("Segoe UI", 8.25f);
        tClear.BringToFront();
        Who(a, 148, 134, 30);
        L(a, "Fill in after every restart", 14, 230, 272, 15, 8.25f, Pal.Dim, false);
        alwaysT = new Tog[5];
        int[] ax = { 14, 62, 121, 176, 240 }, aw = { 46, 57, 53, 62, 46 };
        for (int i = 0; i < 5; i++) {
            int q = i - 1;
            alwaysT[i] = T(a, i == 0 ? "Ask me" : m.People[q], ax[i], 246, aw[i], 20, delegate { SetAlways(q); });
            alwaysT[i].Font = new Font("Segoe UI", 7.5f);
        }
        L(a, "Where did you spawn?  (arrow = where you look)", 14, 280, 280, 18, 9, Pal.Dim, false);
        map = new SpawnMap();
        map.SetBounds(14, 300, 272, 190);
        map.Changed = Marked;
        a.Controls.Add(map);
        sideT = new Tog[4];
        for (int i = 0; i < 4; i++) {
            int q = i;
            sideT[i] = T(a, Sides[i], 14 + 138 * (i % 2), 495 + 27 * (i / 2), 134, 24, delegate {
                map.Marks = map.Marks == 3 << 2 * q ? 0 : 3 << 2 * q;
                map.Pick = -1;
                map.Invalidate();
                Marked();
            });
            sideT[i].Font = new Font("Segoe UI", 7.75f);
        }
        Expects(a, 14, 562, 272);
        lExp.Width = lPair.Width = 168;
        lPair.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        lOther.Height = 30;
        tYes.SetBounds(184, 566, 102, 28);
        tYes.Text = "Yes, I got that";
        tYes.BringToFront();
        key.BringToFront();
        lSeed = L(a, "", 14, 0, 0, 0, 8, Pal.Dim, false);
        MarkRows(Card(324, 500, "2.  Your marks", 130));
        var p = Card(836, 342, "3.  What you get", 145);
        Unproven(p, 166);
        lVerdict = L(p, "", 14, 38, 314, 36, 13, Pal.Tx, true);
        lVerdict.TextAlign = ContentAlignment.MiddleCenter;
        lVerdict.BackColor = Pal.Btn;
        lNote = L(p, "", 14, 78, 316, 32, 8.5f, orange, false);
        lFit = L(p, "", 14, 111, 316, 32, 8.5f, Pal.Tx, false);
        goalL = new Label[Goals.Length];
        for (int i = 0, y = 148; i < Goals.Length; i++) {
            int h = Goals[i].Two ? 37 : 22;
            L(p, Goals[i].Name, 14, y + 2, 98, h - 2, 8.75f, Pal.Dim, false);
            goalL[i] = L(p, "", 112, y, 226, h, 9.25f, Pal.Tx, true);
            y += h;
        }
        lWhat = L(p, "", 14, 304, 316, 64, 8.5f, Pal.Tx, false);
        T(p, "My restart rule", 12, 376, 157, 24, OpenRule).Font = new Font("Segoe UI", 8.5f);
        lRule = L(p, "", 14, 404, 316, 16, 8.5f, Pal.Dim, false);
        lRule.AutoEllipsis = true;
        RuleButtons(p, 12, 422, 157, 20);
        tAdd = T(p, "Add run to calibration", 12, 454, 190, 26, SaveCal);
        tAdd.BackColor = Pal.Good;
        tUndo = T(p, UndoText, 206, 454, 124, 26, Undo);
        lOne = L(p, "", 14, 485, 316, 46, 8.25f, Pal.Tx, false);
        lDelay = L(p, "", 14, 534, 316, 46, 8.25f, Pal.Tx, false);
        lCal = L(p, "", 14, 583, 316, 16, 8.25f, orange, false);
        lCal.AutoEllipsis = true;
        T(p, "Forget delay (all maps)", 12, 604, 150, 21, delegate {
            Forget();
            Tell("Forgot every added run, for all maps.");
        }).Font = new Font("Segoe UI", 8f);
        top = T(p, "Stay on top", 220, 634, 110, 24, delegate {
            top.Set(!top.Sel);
            TopMost = top.Sel;
        });
        RulePanel(p, 4, 36, 334, 624);
        Picker(p, 4, 36, 334, 624);
    }

    // what the page is for, on top of the third card. Two: may need a second line
    class Goal {
        public string Name;
        public string[] Keys;
        public bool Two;
    }

    static readonly Goal[] Goals = {
        new Goal { Name = "Master record", Keys = new[] { "master" } },
        new Goal { Name = "Fire torches\n(any order)", Keys = new[] { "torch1", "torch3", "torch4" }, Two = true },
        new Goal { Name = "Fire record", Keys = new[] { "fire" } },
        new Goal { Name = "Wind record", Keys = new[] { "wind" } },
        new Goal { Name = "Lightning record", Keys = new[] { "bolt" } },
        new Goal { Name = "Wind ring hits", Keys = new[] { "ring1", "ring2", "ring3", "ring4" } }
    };
    Label[] goalL;

    // the names in an answer, cut to "most" letters each
    static string GoalText(Goal g, Out o, int most = 99) {
        Func<string, string> cut = x => x.Length <= most ? x : x.Substring(0, most).TrimEnd() + "...";
        var v = g.Keys.Select(k => o.Val[Def.Find(k)]).ToArray();
        if (g.Keys.Length == 1) {
            string l = Def.Items[Def.Find(g.Keys[0])].Long[v[0]];
            return cut(char.ToUpper(l[0]) + l.Substring(1));
        }
        // the smallest ring first
        if (g.Keys.Length == 4) return string.Join(" - ", v.Select(x => "" + (3 - x)).ToArray()) + ", small to large";
        var t = g.Keys.Select((k, i) => {
            var it = Def.Items[Def.Find(k)];
            return cut(it.Renamed(v[i]) ? it.Short[v[i]] : it.Short[v[i]].Replace(",", "")).Replace(' ', '\u00a0');
        }).ToList();
        t.Insert(1, "4\u00a0middle");
        return string.Join(", ", t.ToArray());
    }

    // your own names can be longer than the line: then they are cut, so that the chance behind them still shows
    static string GoalFit(Label l, Goal g, Out o, string tail) {
        var f = Look.PlainFont(l);
        var room = Look.Plain(l).Size;
        for (int most = 40; ; most--) {
            string s = GoalText(g, o, most) + tail;
            var z = TextRenderer.MeasureText(s, f, new Size(room.Width - 6, 0), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
            if (most < 6 || z.Width <= room.Width - 6 && z.Height <= room.Height + 1) return s;
        }
    }

    // a sure answer is green, a guess orange with its chance, and under 60 % it says so
    void ShowGoals(bool known) {
        for (int i = 0; i < Goals.Length; i++) {
            var g = Goals[i];
            var a = known ? Answers(o => ValsOf(o, g.Keys)) : null;
            double p = known ? a[0].Value : 0;
            goalL[i].ForeColor = p > 0.9 ? Color.FromArgb(94, 200, 150) : p >= 0.6 ? orange : Pal.Dim;
            goalL[i].Text = !known ? "-" : p < 0.6 ? "Not sure yet, mark box or drop"
                : GoalFit(goalL[i], g, a[0].Key, p > 0.99 ? "" : "  " + Pc2(p));
            Hint(goalL[i], p < 0.6 ? "" : GoalText(g, a[0].Key));
        }
    }

    // who you are on every restart, -1 = ask
    void SetAlways(int who) {
        always = who;
        Save();
        ShowKeyBoxes();
        if (!hasPress || chr >= 0 || always < 0) return;
        chr = always;
        One(chT, chr);
        Marked();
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
        // a mark you have taken off the page since then
        foreach (var k in MarkKeys.Except(marks)) saw.Marks[Def.Find(k)] = 0;
        chr = w.Chr;
        map.Marks = w.Marks;
        map.Pick = One1(w.Marks);
        map.Invalidate();
        One(chT, chr);
        lRestart.Text = "Back to the one before";
        Solve();
    }

    void ShowBoard() {
        if (Core.M != 2 || lWhat == null) return;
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
        ShowGoals(known);
        if (!known)
            lWhat.Text = "Your drops and the way of the box show here after a restart.";
        else {
            var d = Answers(o => string.Join(", ",
                o.Deck.Where(x => m.May[x] != '-').Select(x => m.May[x] == '?' ? "(" + Brief(m.Deck[x]) + ")" : Brief(m.Deck[x]))
                .ToArray()));
            var r = Answers(o => string.Join(",", new[] { o.Val[m.BoxItem] }.Concat(m.After(o)).Select(x => "" + x).ToArray()));
            Func<double, string> pc = v => one && v > 0.99 ? "" : "  (" + Pc2(v) + ")";
            lWhat.Text = "Drops: " + string.Join(", ",
                d[0].Key.Deck.Where(x => m.May[x] != '-')
                .Select(x => m.May[x] == '?' ? "(" + Brief(m.Deck[x]) + ")" : Brief(m.Deck[x])).ToArray()) + pc(d[0].Value)
                + "\nBox: " + string.Join(", then ",
                new[] { r[0].Key.Val[m.BoxItem] }.Concat(m.After(r[0].Key)).Take(4).Select(x => m.Items[m.BoxItem].Short[x])
                .ToArray()) + pc(r[0].Value);
        }
        tBack2.Enabled = tClear.Enabled = hasPress;
        ShowKeys();
    }
}
