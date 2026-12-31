// The TranZit page.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    // what the marking keys go through, in the order of the page. The last two only while more than one seed is left
    static readonly string[] BusSteps = { "group", "who", "depot", "pbody", "drop", "dolly", "sdoor" };
    static readonly string[] Bus = { "plow", "hatch", "ladder" }, BusNames = { "Plow", "Hatch", "Ladder", "None" };
    // the parts that have a row to mark them
    static readonly string[] BusClues = { "pbody", "drop", "dolly", "sdoor" };

    Tog[] depotT, keepT, assumeP;
    Dictionary<string, Tog[]> clueT;
    Dictionary<string, Label> clueL;
    readonly Dictionary<string, Tog> clueMap = new Dictionary<string, Tog>();
    Label lNoGroup;
    // "Keep the run only if Max Ammo is drop number" 1 to 4
    bool[] keep = { true, true, true, true };

    static int Panel1 { get { return Def.Find("pbody"); } }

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
        set {
            for (int j = 0; j < 3; j++) {
                int i = Def.Find(Bus[j]), a = 1 << Def.Items[i].AskAt;
                saw.Marks[i] = value < 0 ? 0 : j == value ? a : value == 3 ? Def.Items[i].All & ~a : 0;
            }
        }
    }

    static int DepotOf(Out o) {
        int at = Array.FindIndex(Bus, k => o.Val[Def.Find(k)] == Def.Items[Def.Find(k)].AskAt);
        return at < 0 ? 3 : at;
    }

    void TranZitPage() {
        var a = Card(12, 440, "1.  Restart", 150);
        MapKey(a, 282);
        L(a, "Where did you spawn?", 14, 104, 132, 18, 9, Pal.Dim, false);
        tGroups = T(a, "Groups", 148, 101, 52, 21, Regroup);
        tClear = T(a, "Clear", 202, 101, 48, 21, delegate {
            map.Set(-1);
            Marked();
        });
        tGroups.Font = tClear.Font = new Font("Segoe UI", 8f);
        map = new SpawnMap();
        map.SetBounds(14, 126, 236, 224);
        map.Changed = Marked;
        a.Controls.Add(map);
        Who(a, 104, 164, 27, 262, 1);
        lNoGroup = L(a, "Groups: put spawns together, then one click or key marks them. The arrow is where you look.", 262, 240, 164, 64, 8.25f, Pal.Dim, false);
        GroupKeys(a);
        Expects(a, 14, 356, 412);
        clueT = new Dictionary<string, Tog[]>();
        clueL = new Dictionary<string, Label>();
        clueMap.Clear();
        depotT = new Tog[4];
        L(a, "At the depot", 14, 422, 84, 18, 9, Pal.Dim, false);
        for (int i = 0; i < 4; i++) {
            int q = i;
            depotT[i] = T(a, BusNames[i], 100 + 82 * i, 418, 78, 26, delegate {
                Depot = Depot == q ? -2 : q;
                Marked();
            });
            depotT[i].Font = new Font("Segoe UI", 8.25f);
        }
        for (int k = 0; k < 4; k++) ClueRow1(a, BusClues[k], 447 + 29 * k);
        lSeed = L(a, "", 14, 572, 412, 17, 9, Pal.Dim, false);
        lFit = L(a, "", 14, 591, 294, 64, 9, Pal.Tx, false);
        OnTop(a, 316);

        var b = Card(464, 560, "2.  What you get", 150);
        Unproven(b, 166);
        lVerdict = L(b, "Restart to begin", 14, 38, 532, 40, 15, Pal.Tx, true);
        lVerdict.TextAlign = ContentAlignment.MiddleCenter;
        lVerdict.BackColor = Pal.Btn;
        lNote = L(b, "", 14, 81, 532, 17, 8.5f, orange, false);
        L(b, "This counts after a restart. The first load from the menu gives something else.", 14, 99, 532, 17, 8.5f, Pal.Dim, false);
        tiles = new Tile[2];
        for (int i = 0; i < 2; i++) {
            tiles[i] = new Tile { Head = i == 0 ? "Jet Gun parts" : "Drop cycle", Size2 = i == 0 ? 11 : 14 };
            tiles[i].SetBounds(14 + 270 * i, 120, 262, 222);
            b.Controls.Add(tiles[i]);
        }
        L(b, "Keep the run only if Max Ammo is drop number", 14, 350, 270, 18, 9, Pal.Dim, false);
        keepT = new Tog[4];
        for (int i = 0; i < 4; i++) {
            int q = i;
            keepT[i] = T(b, (i + 1).ToString(), 14 + 66 * i, 370, 62, 28, delegate {
                keep[q] = !keep[q];
                Save();
                ShowBus();
                Show2();
            });
        }
        L(b, "Counts every power-up, random ones too, but not Carpenter. Fire Sale can't drop on TranZit.", 288, 365,
            260, 40, 8.25f, Pal.Dim, false);
        L(b, "After every restart, assume the switch panel is at", 14, 409, 296, 18, 9, Pal.Dim, false);
        tOff = T(b, "Not true this game", 312, 406, 116, 21, delegate {
            ruleOff = true;
            Marked();
        });
        tOff.Visible = false;
        var names = T(b, "Rename places", 432, 406, 114, 21, Rename);
        tOff.Font = names.Font = new Font("Segoe UI", 8.25f);
        assumeP = new Tog[4];
        for (int i = 0; i < 4; i++) {
            int v = i == 0 ? 0 : 1 << i - 1;
            assumeP[i] = T(b, "Ask me", i == 0 ? 14 : 156 * i - 58, 429, i == 0 ? 80 : 136 + (i == 3 ? 0 : 16), 26, delegate {
                Rule[Panel1] = v;
                ruleOff = false;
                Save();
                Marked();
            });
            assumeP[i].Font = new Font("Segoe UI", 8.25f);
        }
        L(b, "Marking keys, while the game is in front", 14, 465, 338, 18, 9, Pal.Dim, false);
        markB = new KeyButton[5];
        for (int i = 0; i < 5; i++) {
            markB[i] = KeyB(b, i + 1, 14 + 86 * i, 484, 82, 26);
            markB[i].Font = new Font("Segoe UI", 8.25f);
        }
        lKeys = L(b, "", 14, 513, 532, 34, 8.5f, Pal.Dim, false);
        ShowKeyBoxes();
        CalibrateSmall(b, 556, 532);
        Picker(b, 4, 36, 552, 624);
        ShowSaw();
    }

    // one part: a button for each place, and one that shows the places on the map. A second click takes a mark back
    void ClueRow1(Panel p, string key, int y) {
        int i = Def.Find(key), n = Def.Items[i].Short.Length;
        bool where = Def.Items[i].At != null;
        clueL[key] = L(p, Def.Items[i].Label, 14, y + 4, 86, 18, 8.25f, Pal.Dim, false);
        int w = (326 - (where ? 48 : 0) - 4 * (n - 1)) / n;
        clueT[key] = Enumerable.Range(0, n).Select(k => {
            var t = T(p, "", 100 + (w + 4) * k, y, w, 26, delegate {
                if (!hasPress) return;
                saw.Marks[i] = saw.Marks[i] == 1 << k ? 0 : 1 << k;
                Marked();
            });
            t.Font = new Font("Segoe UI", 8.25f);
            return t;
        }).ToArray();
        if (!where) return;
        var m = clueMap[key] = T(p, "Map", 382, y, 44, 26, delegate { OpenPick(i, 0); });
        m.Font = new Font("Segoe UI", 8.25f);
    }

    // the two shield parts are at the diner. They only matter while more than one seed is left
    bool AtDiner {
        get {
            return hasPress && (cands.Count > 1 && Depot > -2 && map.Any && chr >= 0 || saw.Marks[Def.Find("dolly")] != 0
                || saw.Marks[Def.Find("sdoor")] != 0);
        }
    }

    string NextBus() {
        foreach (var s in BusSteps) {
            if (skipped.Contains(s)) continue;
            if (s == "group" ? groups.Count > 0 && map.Marks == 0 : s == "who" ? chr < 0 : s == "depot" ? Depot < 0
                : saw.Marks[Def.Find(s)] == 0 && !AssumedNew(Def.Find(s)) && (s == "pbody" || s == "drop" || AtDiner)) return s;
        }
        return "";
    }

    int CountBus(string s) { return s == "group" ? groups.Count : s == "who" || s == "depot" ? 4 : Def.Items[Def.Find(s)].Short.Length; }

    void ChooseBus(string s, int o) {
        int n = CountBus(s);
        if (o >= n && o != 3) return;
        bool skip = o >= n;
        done.Add(new KeyValuePair<string, int>(s, skip ? -1 : s == "group" ? map.Marks : s == "who" ? chr : s == "depot" ? Depot
            : saw.Marks[Def.Find(s)]));
        if (skip) {
            skipped.Add(s);
            Marked();
        } else PutBus(s, s == "group" ? groups[o].Set : s == "who" || s == "depot" ? o : 1 << o);
    }

    void PutBus(string s, int v) {
        if (s == "group")
            PutSpawns(v);
        else if (s == "who") {
            chr = v;
            One(chT, chr);
        } else if (s == "depot")
            Depot = v;
        else
            saw.Marks[Def.Find(s)] = v;
        Marked();
    }

    // every button of the page that a mark, a key, a name or a setting can change
    void ShowBus() {
        if (Core.M != 4 || clueT == null || assumeP == null || groupT == null) return;
        string s = markVk.All(k => k == 0) ? "" : NextStep();
        if (rowTip == null) rowTip = new ToolTip();
        // the full name shows when the mouse is on a button that is too small for it
        Action<Tog, string, int, bool> put = (t, x, k, on) => {
            string full = (on && markVk[k] != 0 ? Short3(markVk[k]) : "") + x, cut = Cut(t, full);
            if (t.Text != cut) t.Text = cut;
            string tip1 = cut == full ? "" : x;
            if (rowTip.GetToolTip(t) != tip1) rowTip.SetToolTip(t, tip1);
        };
        for (int i = 0; i < 4; i++) put(chT[i], People[i], i, s == "who");
        for (int i = 0; i < groups.Count; i++) {
            put(groupT[i], groups[i].Title(i), i, s == "group");
            groupT[i].Set(map.Marks == groups[i].Set);
        }
        int dp = Depot;
        for (int i = 0; i < 4; i++) {
            put(depotT[i], BusNames[i], i, s == "depot");
            depotT[i].Set(dp == i);
            depotT[i].Frame(dp < 0 && Entered && pool.Where(x => DepotOf(x.Key) == i).Sum(x => x.Value) > 0.6);
        }
        foreach (var key in BusClues) {
            int i = Def.Find(key), v = saw.Marks[i];
            bool a = AssumedNew(i), show = key == "pbody" || key == "drop" || AtDiner;
            int b = v != 0 || a || !Entered ? -1 : Best1(i);
            clueL[key].Visible = show;
            clueL[key].Text = a ? "Assumed" : Def.Items[i].Label;
            clueL[key].ForeColor = a ? Pal.Guess : Pal.Dim;
            if (clueMap.ContainsKey(key)) clueMap[key].Visible = show;
            for (int k = 0; k < clueT[key].Length; k++) {
                var t = clueT[key][k];
                t.Visible = show;
                put(t, key == "drop" ? Brief(Def.Items[i].Short[k]) : Def.Items[i].Short[k].TrimEnd('?'), k, s == key);
                t.Set((v >> k & 1) == 1);
                t.Frame(k == b || a && (Rule[i] >> k & 1) == 1);
            }
        }
        for (int i = 0; i < 4; i++) {
            put(assumeP[i], i == 0 ? "Ask me" : "Always " + Def.Items[Panel1].Short[i - 1].TrimEnd('?'), i, false);
            assumeP[i].Set(Rule[Panel1] == (i == 0 ? 0 : 1 << i - 1));
            keepT[i].Set(keep[i]);
        }
        if (tOff != null) tOff.Visible = Assuming;
        if (lKeys == null) return;
        string four = markVk[3] == 0 ? "" : KeyName(markVk[3]);
        string back = done.Count > 0 && four != "" ? " Hold " + four + " to go back." : "";
        string mean = s != "dolly" && s != "sdoor" && s != "pbody" && s != "depot" ? "" : "  " + string.Join("   ", Enumerable.Range(0, CountBus(s))
            .Where(k => markVk[k] != 0).Select(k => Short3(markVk[k]) + (s == "depot" ? BusNames[k] : Def.Items[Def.Find(s)].Short[k].TrimEnd('?'))).ToArray());
        lKeys.Text = !hasPress ? "After a restart they mark " + (groups.Count > 0 ? "your spawn group, " : "")
            + "who you are, the bus part at the depot, the switch panel and your first drop."
            + (groups.Count > 0 ? "" : " For your spawn, make groups first.") : s == "" ? (markVk.All(k => k == 0) ? ""
            : "Every row is marked, skipped or assumed." + back) : "Next with your keys: " + StepName(s).Replace("Who", "who").Replace("First", "first") + "."
            + (CountBus(s) < 4 && four != "" ? " " + four + " skips it." : "") + back + (mean == "" ? "" : "\n" + mean.Trim());
    }

    // Carpenter stands where it comes, in quotes and without a number: the game skips it unless 5 windows are open
    static string[] CycleLines(Out o) {
        int n = 0;
        return o.Deck.Where(x => Def.May[x] != '-').Select(x => Def.May[x] == '?' ? "     \"" + Def.Deck[x] + "\""
            : ++n + ".  " + Def.Deck[x] + (Def.Deck[x] == "Max Ammo" ? "   <<" : "")).ToArray();
    }

    // which drop Max Ammo is, 1 to 4
    static int MaxAt(Out o) { return 1 + o.Deck.Where(x => Def.May[x] == ' ').TakeWhile(x => Def.Deck[x] != "Max Ammo").Count(); }

    void ShowBusTiles() {
        var m = Def;
        var it = Jet.Select(k => m.Find(k)).ToArray();
        Fill(tiles[0], Answers(o => ValsOf(o, Jet)),
            o => it.Select(i => char.ToUpper(m.Items[i].Key[0]) + m.Items[i].Key.Substring(1)).ToArray(),
            o => it.Select(i => Nice(m.Items[i].Long[o.Val[i]])).ToArray(), (a, o) => o == null ? ""
            : string.Join(", ", it.Where(i => o.Val[i] != a.Val[i])
            .Select(i => m.Items[i].Key + ": " + m.Items[i].Short[o.Val[i]].TrimEnd('?')).ToArray()));
        Fill(tiles[1], Answers(Cycle), CycleLines, o => new string[0], (a, o) => o == null ? "Carpenter only if 5 windows are open." : Cycle(o));
        ShowBus();
    }

    // the same verdict as on Buried, once at least one drop number is switched off
    void KeepVerdict() {
        if (cands.Count == 0 || keep.All(x => x)) return;
        if (!Entered && !Found) {
            lVerdict.Text = "Pick your spawn";
            lVerdict.BackColor = Pal.Btn;
            return;
        }
        double g = pool.Where(x => keep[MaxAt(x.Key) - 1]).Sum(x => x.Value);
        lVerdict.Text = g > 0.95 ? (Assuming ? "KEEP if the panel is as assumed" : "KEEP THIS RUN") : g < 0.05 ? "RESTART"
            : (100 * g).ToString("0") + "% good: enter more";
        lVerdict.BackColor = g > 0.95 ? Pal.Good : g < 0.05 ? Pal.Bad : Pal.Warn;
    }
}
