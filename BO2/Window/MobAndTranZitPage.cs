// The Mob of the Dead and TranZit pages.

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
        new[] { "top", "ice", "box", "bracket", "sdoor", "wunder", "body", "engine" }, new[] { "fuse", "case", "box", "drop" },
        new[] { "plow", "dolly", "sdoor", "drop" } };
    bool spawnOff, spawnUsed, spawnMiss;
    ComboBox assumeC;
    Tog tSpawnOff;
    Label lAssume;

    // ---- Mob of the Dead and TranZit
    Tile[] tiles;
    Panel pMore, pList;
    Tog tMore;
    Tog[] depotT;
    Label lNext2;
    static readonly string[] Bus = { "plow", "hatch", "ladder" };

    // which bus part is at the depot: 0 to 2, 3 = none, -1 = no single answer but something is known, -2 = not marked
    int Depot {
        get {
            int no = 0, any = 0;
            for (int k = 0; k < 3; k++) {
                int i = Def.Find(Bus[k]), a = 1 << Def.Items[i].AskAt, v = saw.Marks[i];
                if (v == a) return k;
                if (v != 0) {
                    any++;
                    if ((v & a) == 0) no++;
                }
            }
            return no == 3 ? 3 : any > 0 ? -1 : -2;
        }
    }

    void SetDepot(int k) {
        bool off = Depot == k;
        for (int j = 0; j < 3; j++) {
            int i = Def.Find(Bus[j]), a = 1 << Def.Items[i].AskAt;
            saw.Marks[i] = off ? 0 : j == k ? a : k == 3 ? Def.Items[i].All & ~a : 0;
        }
        Marked();
    }

    void NewMap() {
        if (Core.M == 2)
            OriginsPage();
        else
            SimplePage();
    }

    void SimplePage() {
        var m = Def;
        bool mob = Core.M == 3;
        markT = new Tog[m.Items.Count];
        var a = Card(12, 368, "1.  Restart", 150);
        MapKey(a, 210);
        TimerSwitch(a, 244);
        L(a, "Where did you spawn?  (arrow = where you look)", 14, 106, 280, 20, 9, Pal.Dim, false);
        tClear = T(a, "Clear", 302, 104, 52, 21, delegate {
            map.Set(-1);
            Marked();
        });
        tClear.Font = new Font("Segoe UI", 8f);
        map = new SpawnMap();
        map.SetBounds(14, 128, 340, 196);
        map.Changed = Marked;
        a.Controls.Add(map);
        Who(a, 328, 168, 32);
        Expects(a, 14, 414, 340, true);
        if (mob) {
            L(a, "Assume my spawn", 14, 484, 110, 20, 9, Pal.Dim, false);
            assumeC = C(a, new[] { "No, I mark it" }.Concat(Choices.Skip(1)
                .Select(x => char.ToUpper(SpotName(x)[0]) + SpotName(x).Substring(1))).ToArray(), 128, 480, 226);
            assumeC.DropDownHeight = 320;
            assumeC.SelectedIndexChanged += delegate {
                if (filling || loading) return;
                assume[Mi] = Choices[assumeC.SelectedIndex];
                spawnOff = false;
                Save();
                Marked();
                ShowAssume();
            };
            lAssume = L(a, "", 14, 508, 340, 18, 8.5f, Pal.Dim, false);
            tSpawnOff = T(a, "Not there this game", 14, 530, 340, 26, delegate {
                spawnOff = true;
                Marked();
            });
            tSpawnOff.Visible = false;
        } else {
            L(a, "Which bus part is at the depot?", 14, 474, 340, 18, 9, Pal.Dim, false);
            depotT = new Tog[4];
            for (int i = 0; i < 4; i++) {
                int q = i;
                depotT[i] = T(a, i == 3 ? "None" : new[] { "Plow", "Hatch", "Ladder" }[i], 14 + 86 * i, 493, 82, 29, delegate {
                    SetDepot(q);
                });
            }
            lNext2 = L(a, "More than one seed left. Next at the diner:", 14, 532, 340, 18, 9, Pal.Dim, false);
            MarkGrid(a, markT, i => m.Items[i].Key == "dolly" || m.Items[i].Key == "sdoor", 14, 551, 340, 2, 31, 0);
        }
        lSeed = L(a, "", 14, 594, 340, 17, 9, Pal.Dim, false);
        lFit = L(a, "", 14, 613, 226, 47, 9, Pal.Tx, false);
        OnTop(a, 244);
        var b = Card(392, 366, "2.  What you get", 150);
        Unproven(b, 166);
        lVerdict = L(b, "Restart to begin", 14, 38, 338, 40, 15, Pal.Tx, true);
        lVerdict.TextAlign = ContentAlignment.MiddleCenter;
        lVerdict.BackColor = Pal.Btn;
        lNote = L(b, "", 14, 81, 338, 32, 8.5f, orange, false);
        int[] h = mob ? new[] { 196, 118, 104 } : new[] { 258, 196 };
        tiles = new Tile[h.Length];
        for (int i = 0, y = 116; i < h.Length; y += h[i] + 7, i++) {
            tiles[i] = new Tile { Head = mob ? new[] { "Drop cycle", "Master key", "Nixie code" }[i]
                : new[] { "Jet Gun parts", "Drop cycle" }[i], Mild = mob && i == 0 || !mob && i == 1 ? "" : "less certain",
                Size2 = mob ? i == 2 ? 24 : 14 : i == 0 ? 11 : 14 };
            tiles[i].SetBounds(14, y, 338, h[i]);
            b.Controls.Add(tiles[i]);
        }
        L(b, "I also restart unless these are right", 14, 598, 260, 17, 9, Pal.Dim, false);
        T(b, "Change", 280, 596, 72, 20, OpenRule);
        lRule = L(b, "", 14, 617, 338, 17, 9, Pal.Tx, false);
        lRule.AutoEllipsis = true;
        RuleButtons(b, 14, 637, 167, 22);
        RulePanel(b, 6, 116, 354, 474);
        var p = Card(770, 366, "3.  More", 100);
        tMore = T(p, "", 14, 38, 166, 28, delegate {
            pMore.Visible = !pMore.Visible;
            ShowMore();
        });
        T(p, "Everything in this seed", 184, 38, 168, 28, delegate {
            pList.Visible = true;
            pList.BringToFront();
        });
        pMore = new Panel { BackColor = Pal.Card, Visible = false };
        pMore.SetBounds(0, 72, 366, 320);
        p.Controls.Add(pMore);
        MarkGrid(pMore, markT, i => m.Items[i].Has('m') && markT[i] == null, 14, 0, 338, 2, mob ? 30 : 26, 0);
        Calibrate(p, 402);
        pList = new Panel { BackColor = Pal.Card, Visible = false };
        pList.SetBounds(2, 36, 362, 626);
        p.Controls.Add(pList);
        list = new ListPanel();
        list.SetBounds(12, 34, 340, 566);
        list.Open = i => OpenPick(i, 0);
        pList.Controls.Add(list);
        T(pList, "Close", 288, 2, 64, 24, delegate { pList.Visible = false; });
        L(pList, "Grey: less certain. (?): name not checked.", 12, 606, 340, 16, 8f, Pal.Dim, false);
        Picker(p, 4, 36, 358, 624);
        ShowMore();
    }

    void ShowMore() {
        tMore.Text = (pMore.Visible ? "-  " : "+  ") + "More to mark";
        tMore.Set(pMore.Visible);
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
            + (m.File == "mob" ? ", if the box has moved." : ", if enough windows are open.");
    }

    void Fill(Tile t, List<KeyValuePair<Out, double>> a, Func<Out, string[]> big, Func<Out, string[]> small, Func<Out, Out,
        string> alt) {
        bool on = a.Count > 0 && (Entered || spawnUsed);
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

    void ShowTiles() {
        if (tiles == null) return;
        var m = Def;
        bool mob = Core.M == 3;
        Fill(tiles[mob ? 0 : 1], Answers(Cycle),
            o => o.Deck.Where(x => m.May[x] == ' ').Select((x, i) => (i + 1) + ".  " + m.Deck[x]).ToArray(), o => new string[0],
            (a, o) => o == null ? Later2(a) : Cycle(o));
        if (mob) {
            int k = m.Find("key");
            Fill(tiles[1], Answers(o => ValsOf(o, "key")),
                o => new[] { char.ToUpper(m.Items[k].Short[o.Val[k]][0]) + m.Items[k].Short[o.Val[k]].Substring(1) },
                o => new[] { m.Items[k].Long[o.Val[k]] }, (a, o) => o == null ? "" : m.Items[k].Short[o.Val[k]]);
            Fill(tiles[2], Answers(Nixie), o => new[] { string.Join(" ", Nixie(o).Select(c => "" + c).ToArray()) },
                o => new string[0], (a, o) => o == null ? "" : Nixie(o));
            return;
        }
        var it = Jet.Select(k => m.Find(k)).ToArray();
        Fill(tiles[0], Answers(o => ValsOf(o, Jet)),
            o => it.Select(i => char.ToUpper(m.Items[i].Key[0]) + m.Items[i].Key.Substring(1)).ToArray(),
            o => it.Select(i => Nice(m.Items[i].Long[o.Val[i]])).ToArray(), (a, o) => o == null ? ""
            : string.Join(", ", it.Where(i => o.Val[i] != a.Val[i])
            .Select(i => m.Items[i].Key + ": " + m.Items[i].Short[o.Val[i]]).ToArray()));
        int dp = Depot;
        for (int i = 0; i < 4; i++) {
            depotT[i].Set(dp == i);
            int q = i;
            double p = pool.Sum(x => {
                int at = Array.FindIndex(Bus, k => x.Key.Val[m.Find(k)] == m.Items[m.Find(k)].AskAt);
                return (at < 0 ? 3 : at) == q ? x.Value : 0;
            });
            depotT[i].Frame(dp < 0 && (Entered || spawnUsed) && p > 0.6);
        }
        bool next = hasPress && (cands.Count > 1 && dp > -2 && map.Any && chr >= 0 || saw.Marks[m.Find("dolly")] != 0
            || saw.Marks[m.Find("sdoor")] != 0);
        lNext2.Visible = markT[m.Find("dolly")].Visible = markT[m.Find("sdoor")].Visible = next;
        lNext2.Text = cands.Count > 1 ? "More than one seed left. Next at the diner:" : "At the diner:";
    }

    // ---- Origins: the board
    readonly List<Place> places = new List<Place>();
    BoardMap board;
    Label lSnow, lWhat, lKeys;
    Tog[] sideT;
    ComboBox[] markBox;
    ComboBox sameC;
    Tog tDrop, tBack2;
    // spawns 2i + 1 and 2i + 2. The first of the two is always the one nearer to the box
    static readonly string[] Sides = { "Box side (1, 2)", "Quick Revive side (3, 4)", "M14 side (5, 6)",
        "Wunderfizz side (7, 8)" };
    static readonly string[] Rows15 = { "top", "ice", "box", "bracket", "sdoor", "body", "engine", "wind", "bolt", "fire",
        "master", "player", "shovelf", "shovelc", "wunder" };

    // ---- the marking keys: option 1 to 4 of whatever comes next in this order, without leaving the game
    // done: the steps the keys have set and what was there before. "spawn2" = which spot of the chosen side
    static readonly string[] Normal = { "who", "spawn", "box", "top", "ice" };
    string[] steps = Normal;
    int always = -1;
    int[] markVk = { 0x71, 0x72, 0x73, 0x74 };
    readonly List<KeyValuePair<string, int>> done = new List<KeyValuePair<string, int>>();
    readonly List<string> skipped = new List<string>();
    static string[] KeyNames { get { return new[] { "Off" }.Concat(Keys2.Select(k => k.Item1)).ToArray(); } }
    readonly Hold hold = new Hold();
    readonly Func<int, bool> isDown = k => k != 0 && (GetAsyncKeyState(k) & 0x8000) != 0;

    // ---- called by the shared parts
    void ResetPages() {
        tiles = null;
        pMore = null;
        pList = null;
        tMore = null;
        depotT = null;
        assumeC = null;
        tSpawnOff = null;
        lAssume = null;
        lNext2 = null;
        places.Clear();
        board = null;
        lSnow = null;
        lWhat = null;
        lKeys = null;
        sideT = null;
        markBox = null;
        sameC = null;
        tDrop = null;
        tBack2 = null;
        pool.Clear();
        spawnUsed = spawnMiss = false;
    }

    void Restarted() {
        spawnOff = spawnUsed = spawnMiss = false;
        done.Clear();
        skipped.Clear();
        if (Core.M == 2 && always >= 0) {
            chr = always;
            One(chT, chr);
        }
    }
}
