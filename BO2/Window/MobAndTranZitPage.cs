// The Mob of the Dead page, and what it shares with TranZit.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    // ---- what the seeds that are left say, with their chances
    List<KeyValuePair<Out, double>> pool = new List<KeyValuePair<Out, double>>();
    public static string Pc2(double p) { return p > 0.995 ? "99%" : p < 0.005 ? "<1%" : (100 * p).ToString("0") + "%"; }
    static readonly string[] Jet = { "wires", "engine", "gauges", "handles" }, Code = { "n1", "n2", "n3" };
    static string Nixie(Out o) { return string.Concat(Code.Select(k => "" + o.Val[Def.Find(k)]).ToArray()); }

    // what to look at next: the quick thing the seeds left disagree about most
    static readonly string[][] Quick1 = { null, null,
        new string[0], new[] { "box", "case", "fuse", "drop", "drop2", "n1" },
        new[] { "plow", "pbody", "drop", "dolly", "sdoor" } };

    // ---- Mob of the Dead and TranZit
    Tile[] tiles;
    void NewMap() {
        if (Core.M == 2)
            OriginsPage();
        else if (Core.M == 4)
            TranZitPage();
        else
            MobPage();
    }

    void MobPage() {
        var m = Def;
        markT = new Tog[m.Items.Count];
        var a = Card(12, 368, "1.  Restart", 150);
        MapKey(a, 210);
        int at = 363;
        var ask = L(a, "Where did you spawn?  (arrow = where you look)", 14, at, 280, 20, 9, Pal.Dim, false);
        tClear = T(a, "Clear", 302, at - 2, 52, 21, delegate {
            map.Set(-1);
            Marked();
        });
        tClear.Font = new Font("Segoe UI", 8f);
        map = new SpawnMap();
        map.SetBounds(14, at + 22, 340, 124);
        map.Changed = Marked;
        a.Controls.Add(map);
        Who(a, 104, 168, 32);
        DropRows(a, 14, 191, 340, 26);
        Expects(a, 14, 247, 340);
        lAsk = ask;
        lStart = L(a, "", 14, 303, 340, 28, 9, Pal.Guess, false);
        StartButton(a, 14, 332, 340, 26);
        pQuick = new Panel { BackColor = Pal.Card };
        pQuick.SetBounds(0, QuickTop, 368, 81);
        a.Controls.Add(pQuick);
        MarkGrid(pQuick, markT, i => m.Items[i].Has('q') && !IsDrop(i), 14, 0, 340, 2, 27, 0);
        map.Visible = tClear.Visible = ask.Visible = false;
        pDoor = new Panel { BackColor = Pal.Card };
        pDoor.SetBounds(0, 455, 368, 137);
        a.Controls.Add(pDoor);
        MobKeys(pDoor, 0);
        lDoor = L(pDoor, "", 14, 87, 340, 48, 8.5f, Pal.Dim, false);
        DoorLine();
        lSeed = L(a, "", 14, 594, 340, 17, 9, Pal.Dim, false);
        lFit = L(a, "", 14, 613, 226, 47, 9, Pal.Tx, false);
        OnTop(a, 244);
        var b = Card(392, 366, "2.  What you get", 150);
        Unproven(b, 166);
        lVerdict = L(b, "Restart to begin", 14, 38, 338, 40, 15, Pal.Tx, true);
        lVerdict.TextAlign = ContentAlignment.MiddleCenter;
        lVerdict.BackColor = Pal.Btn;
        lNote = L(b, "", 14, 81, 338, 32, 8.5f, orange, false);
        int[] h = { 171, 92, 105 };
        tiles = new Tile[h.Length];
        for (int i = 0, y = 116; i < h.Length; y += h[i] + 7, i++) {
            tiles[i] = new Tile { Head = new[] { "Drop cycle", "Master key", "Nixie code" }[i], Size2 = i == 2 ? 24 : 14 };
            tiles[i].SetBounds(14, y, 338, h[i]);
            b.Controls.Add(tiles[i]);
        }
        L(b, "I also restart unless these are right", 14, 598, 260, 17, 9, Pal.Dim, false);
        T(b, "Change", 280, 596, 72, 20, OpenRule);
        lRule = L(b, "", 14, 617, 338, 17, 9, Pal.Tx, false);
        lRule.AutoEllipsis = true;
        RuleButtons(b, 14, 637, 167, 22);
        RulePanel(b, 6, 116, 354, 474);
        CalibrateSmall(b, 505);
        Picker(b, 4, 36, 358, 624);
        ShowSaw();
    }

    void OpenRule() {
        pRule.Visible = !pRule.Visible;
        if (pRule.Visible)
            pRule.BringToFront();
        else
            pPick.Visible = false;
    }

    void RulePanel(Control b, int x, int y0, int w, int h) {
        pRule = new Panel { BackColor = Pal.Bg, Visible = false };
        pRule.SetBounds(x, y0, w, h);
        b.Controls.Add(pRule);
        L(pRule, "I restart unless", 12, 10, 200, 24, 11.5f, Pal.Tx, true);
        L(pRule,
            "After each restart the tool then takes these places as known, which narrows your seed at once. What you mark yourself always wins.",
            12, 36, w - 24, 50, 9, Pal.Dim, false);
        ruleB = new Tog[Def.Items.Count];
        int y = MarkGrid(pRule, ruleB, i => Def.Items[i].Has('r'), 12, 92, w - 24, 1, 30, 2);
        lOdds = L(pRule, "", 12, y + 6, w - 24, 20, 9, Pal.Tx, false);
        T(pRule, "Done", 12, y + 32, w - 24, 30, delegate {
            pRule.Visible = false;
            pPick.Visible = false;
        });
    }

    string Later2(Out o) {
        var m = Def;
        int k = Array.FindIndex(o.Deck, x => m.May[x] == '?');
        if (k < 0) return "";
        int n = o.Deck.Take(k).Count(x => m.May[x] == ' ');
        return m.Deck[o.Deck[k]] + (n == 0 ? " comes before all of them" : " comes after number " + n)
            + ", if the box has moved.";
    }

    void Fill(Tile t, List<KeyValuePair<Out, double>> a, Func<Out, string[]> big, Func<Out, string[]> small, Func<Out, Out,
        string> alt) {
        bool on = a.Count > 0 && (Entered || startUsed);
        t.Big = on ? big(a[0].Key) : new[] { "-" };
        t.Small = on ? small(a[0].Key) : new string[0];
        t.Chance = !on ? "" : a.Count == 1 ? Found ? "" : "sure" : Pc2(a[0].Value);
        if (on && a.Count == 1 && Found) t.Chance = "found";
        t.Ink = !on ? Pal.Dim : a[0].Value > 0.9 ? Color.FromArgb(120, 214, 160) : a[0].Value > 0.6 ? Pal.Tx : orange;
        t.Alt = !on ? "" : alt(a[0].Key, null)
            + (a.Count < 2 ? "" : (alt(a[0].Key, null) == "" ? "" : "\n") + "or "
            + string.Join(", or ", a.Skip(1).Take(2).Select(x => alt(a[0].Key, x.Key) + "  " + Pc2(x.Value)).ToArray()));
        t.Invalidate();
    }

    static readonly string[] Cases = { "not opened in time", "after your body", "before your body" };

    // the answer if the first door was opened at another moment than the tool takes for granted: from the same seed, or from the
    // likeliest one that fits that way. "" if it is the same answer or your marks rule it out
    string IfCase(int c, Out a, Func<Out, string> what) {
        string w = c == 1 ? "after body" : c == 2 ? "before body" : a.Spawn == 4 ? "shut" : "after 1 s";
        var q = pool.Where(x => Def.Case(x.Key) == c && !Def.Main(x.Key)).ToArray();
        var from = cands.FirstOrDefault(x => x.O.Contains(a));
        var same = from == null ? q : q.Where(x => from.O.Contains(x.Key)).ToArray();
        if (same.Length > 0) q = same;
        if (q.Length == 0) return "";
        var o = q.GroupBy(x => what(x.Key)).OrderByDescending(x => x.Sum(y => y.Value)).First().OrderByDescending(x => x.Value).First().Key;
        if (what(o) == what(a)) return "";
        return w + (o.Spawn == a.Spawn ? "" : " at spawn " + (o.Spawn + 1)) + ": " + what(o);
    }

    // the large answer belongs to the door as the "main" line of the map data takes it, whatever the odds say
    void FillDoor(Tile t, Func<Out, string> key, Func<Out, string[]> big, Func<Out, string[]> small, Func<Out, string> name) {
        var a = MainAnswers(key);
        Fill(t, a, big, small, (x, o) => o == null ? "" : name(o));
        t.Mild = "";
        if (t.Chance == "") return;
        var top = a[0].Key;
        if (a.Count == 1 && a[0].Value < 0.995) t.Chance = Pc2(a[0].Value);
        t.Plain = Def.Main(top);
        if (!t.Plain)
            t.Mild = "spawn " + (top.Spawn + 1) + ", door " + Cases[Def.Case(top)];
        else if (Def.Early(top.Spawn)) {
            t.Mild = "spawn " + (top.Spawn + 1) + ", door " + Cases[Def.Case(top)];
            string s = string.Join(", ", new[] { 1, 0, 2 }.Where(c => c != Def.Case(top)).Select(c => IfCase(c, top, name))
                .Where(x => x != "").ToArray());
            if (s != "") t.Alt = (t.Alt == "" ? "" : t.Alt + "\n") + "Door " + s;
        }
    }

    // when to open the first door, for the spawn if it is clear
    void DoorLine() {
        if (lDoor == null) return;
        var q = Entered || map.Any ? pool.Select(x => x.Key.Spawn).Distinct().ToArray() : new int[0];
        int s = q.Length == 1 ? q[0] : -1;
        lDoor.Text = s == 3
            ? "Spawn 4: jump as you get control and open the first door at 0.3 to 0.35 seconds, before your body appears. Otherwise a small line under the code counts."
            : s == 7 ? "Spawn 8: hold use as you get control, so the first door opens by 0.1 seconds, before your body appears. Otherwise a small line under the code counts."
            : s == 6 ? "Spawn 7: open the first door 0.5 to 0.95 seconds after you get control. Later than that, the small line under the code counts. Before your body appears isn't measured there."
            : s == 4 ? "Spawn 5: the code is for a first door opened in the first second. If it stayed shut, the small line \"Door shut\" under the code counts."
            : "First door: at 4 and 8 before your body appears (4: jump, at 0.3 s, 8: hold use, by 0.1 s). At 5 and 7 it is 0.5 to 0.95 s after you get control.";
    }

    void ShowTiles() {
        if (tiles == null) return;
        var m = Def;
        if (Core.M == 4) {
            ShowBusTiles();
            return;
        }
        DoorLine();
        Fill(tiles[0], Answers(Cycle),
            o => o.Deck.Where(x => m.May[x] == ' ').Select((x, i) => (i + 1) + ".  " + m.Deck[x]).ToArray(), o => new string[0],
            (a, o) => o == null ? Later2(a) : Cycle(o));
        int k = m.Find("key");
        FillDoor(tiles[1], o => ValsOf(o, "key"),
            o => new[] { char.ToUpper(m.Items[k].Short[o.Val[k]][0]) + m.Items[k].Short[o.Val[k]].Substring(1) },
            o => new[] { m.Items[k].Long[o.Val[k]] }, o => m.Items[k].Short[o.Val[k]]);
        FillDoor(tiles[2], Nixie, o => new[] { string.Join(" ", Nixie(o).Select(c => "" + c).ToArray()) },
            o => new string[0], Nixie);
        // spawns that no checked load started at
        bool guess = pool.Count > 0 && Entered && (m.Unsure >> pool.OrderByDescending(x => x.Value).First().Key.Spawn & 1) == 1;
        if (guess) {
            tiles[1].Mild = tiles[2].Mild = "less certain at spawn 10";
            tiles[1].Plain = tiles[2].Plain = false;
        }
        if (TakenAt(k) && tiles[1].Chance != "") {
            tiles[1].Chance = "assumed";
            tiles[1].Ink = Pal.Guess;
            if (tiles[1].Plain) tiles[1].Mild = "";
        }
        tiles[1].Invalidate();
        tiles[2].Invalidate();
    }

    // ---- Origins
    readonly List<Place> places = new List<Place>();
    Label lWhat, lKeys;
    Tog[] sideT;
    Tog[] alwaysT;
    Tog tBack2;
    // spawns 2i + 1 and 2i + 2. The first of the two is always the one nearer to the box
    static readonly string[] Sides = { "Box side (1, 2)", "Quick Revive side (3, 4)", "M14 side (5, 6)",
        "Wunderfizz side (7, 8)" };

    // ---- the marking keys: option 1 to 4 of whatever comes next in this order, without leaving the game
    // done: the steps the keys have set and what was there before. "spawn2" = which spot of the chosen side
    int always = -1;
    int[] markVk = (int[])FirstKeys.Clone();
    readonly List<KeyValuePair<string, int>> done = new List<KeyValuePair<string, int>>();
    readonly List<string> skipped = new List<string>();
    readonly Hold hold = new Hold();
    readonly Func<int, bool> isDown = k => k != 0 && (GetAsyncKeyState(k) & 0x8000) != 0;

    // ---- called by the shared parts
    void ResetPages() {
        tiles = null;
        depotT = keepT = assumeP = null;
        clueT = null;
        lNoGroup = null;
        tOff = tRight = null;
        lRule = null;
        lStart = null;
        lAsk = null;
        tStart = null;
        pQuick = pDoor = null;
        lDoor = null;
        places.Clear();
        lWhat = null;
        lKeys = null;
        sideT = null;
        markB = null;
        dropB = drop2B = null;
        alwaysT = null;
        pMarks = null;
        goalL = null;
        markRows.Clear();
        pickMarks.Clear();
        tBack2 = null;
        pool.Clear();
        startUsed = startMiss = false;
    }

    void Restarted() {
        startOff = startUsed = startMiss = false;
        done.Clear();
        skipped.Clear();
        if (Core.M == 2 && always >= 0) {
            chr = always;
            One(chT, chr);
        }
    }
}
