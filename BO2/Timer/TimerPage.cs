// The restart timer page.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

public partial class Helper {
    [StructLayout(LayoutKind.Sequential)] struct Throttle { public uint Version, Control, State; }
    [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr h, int what, ref Throttle t, int size);
    [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();

    // Windows 11 makes a program's clock coarser (about 16 ms) when its window is covered, which is always the case during a
    // game. This asks it not to
    static void KeepClock() {
        try {
            var t = new Throttle { Version = 1, Control = 5, State = 0 };
            SetProcessInformation(GetCurrentProcess(), 4, ref t, 12);
        } catch {
        }
    }

    // within: 0 = Auto
    bool[] open = new bool[Files.Length];
    Goal[] goals = Enumerable.Range(0, Files.Length).Select(Goal.For).ToArray();
    List<int> habit = new List<int>();
    bool sound = true, timerRead;
    int[] within = new int[Files.Length];
    int autoW;
    Label lAuto;
    ComboBox withinC;
    static readonly int[] Widths = { 5, 10, 15, 20, 30, 40, 50, 60, 75, 90, 120, 150 };
    Aim aim, shot;
    List<Spot> plans = new List<Spot>();
    double rate = -1, planned;
    int planNo;
    bool planning;
    Beeper beep;
    ClockPanel clock;
    StripPanel strip;
    TwinPanel twin;
    MapPanel wantMap, hitMap;
    Panel pWant, pGot;
    Label lSay, lHabit, lSeedT, lNext, lFrom;
    Tog[] tabT, planT, wantChr, maxT, signW;
    Tog tQuick, tTry, tStop, tRule;
    Label lRuled;
    Tog[][] wantPart;
    ComboBox[] orderC;
    ComboBox mazeC, boxC;
    bool filling;
    System.Windows.Forms.Timer beat;
    int Mi { get { return Core.M; } }
    bool Timed { get { return open[Mi]; } }
    Goal G { get { return goals[Mi]; } }

    // what you want plus, if ticked, your restart rule. Clash: the two ask for different spots of the same part
    bool Ruled { get { return Core.M > 0 && withRule && HasRule; } }
    bool ClashAt(int i) { return Ruled && rule[i] >= 0 && G.Parts[RulePart[i]] >= 0 && G.Parts[RulePart[i]] != Needs(i); }
    bool Clash { get { return Core.M > 1 ? ClashNew != "" : RuleRow.Any(ClashAt); } }

    Goal Want {
        get {
            if (!Ruled) return G;
            if (Core.M > 1) return WantNew;
            var g = Goal.Parse(G.ToString());
            for (int i = 0; i < 4; i++)
                if (rule[i] >= 0 && g.Parts[RulePart[i]] < 0) g.Parts[RulePart[i]] = Needs(i);
            return g;
        }
    }

    // this map's delay; null = not learned well enough to aim
    Timing Model() { return Learned(true); }
    bool Ready(Timing t) { return t != null && t.Sure >= 0.8 && Used().Count() + Typed().Count > 1; }

    // ---- the page
    void TimerSwitch(Panel a, int x) {
        lRestart.Width = x - 18;
        var t = T(a, "Restart timer", x, 71, 110, 26, delegate {
            open[Mi] = !open[Mi];
            SaveTimer();
            SwitchPage();
        });
        t.Set(Timed);
    }

    // both pages describe the same restart, so what was entered goes along
    void SwitchPage() {
        int marks = Core.M > 0 ? map.Marks : 0, pick = map.Pick, c = chr;
        var s = saw;
        Build();
        saw = s;
        chr = c;
        if (Core.M > 0) {
            map.Marks = marks;
            map.Pick = pick;
        } else map.Set(pick);
        map.Invalidate();
        One(chT, chr);
        ShowSaw();
        Solve();
    }

    void LeaveTimer() {
        Disarm();
        shot = null;
        plans = new List<Spot>();
        rate = -1;
        planNo++;
        planning = false;
        if (beat != null) beat.Stop();
    }

    static string Pc(double x) {
        return x > 0.995 && x < 1 ? "99%" : x <= 0 ? "0%" : x < 0.001 ? "under 0.1%" : x < 0.1
            ? (100 * x).ToString("0.0", CultureInfo.InvariantCulture) + "%" : (100 * x).ToString("0") + "%";
    }

    void TimerPage() {
        var a = Card(12, 520, "1.  Restart", 200);
        MapKey(a, 362);
        TimerSwitch(a, 396);
        tabT = new Tog[2];
        for (int i = 0; i < 2; i++) {
            int q = i;
            tabT[i] = T(a, i == 0 ? "What you want" : "What you got", 14 + 248 * i, 104, 244, 28, delegate { Tab(q); });
        }
        pWant = new Panel { BackColor = Pal.Card };
        pWant.SetBounds(0, 140, 520, 520);
        a.Controls.Add(pWant);
        pGot = new Panel { BackColor = Pal.Card };
        pGot.SetBounds(0, 140, 520, 520);
        a.Controls.Add(pGot);
        if (Core.M > 1) {
            WantMap(pWant);
            GotNew(pGot);
        } else if (Core.DR) {
            WantRise(pWant);
            GotRise(pGot);
        } else {
            WantBuried(pWant);
            GotBuried(pGot);
        }
        ShowGoal();
        ShowSaw();
        Tab(0);
        var b = Card(544, 372, "2.  Countdown", 122);
        lFrom = L(b, "", 134, 14, 226, 18, 8.5f, Pal.Dim, false);
        lFrom.TextAlign = ContentAlignment.TopRight;
        clock = new ClockPanel();
        clock.SetBounds(14, 38, 344, 150);
        b.Controls.Add(clock);
        lVerdict = L(b, "", 14, 194, 344, 38, 13, Pal.Tx, true);
        lVerdict.TextAlign = ContentAlignment.MiddleCenter;
        lVerdict.BackColor = Pal.Btn;
        lSay = L(b, "", 14, 238, 344, 72, 9, Pal.Tx, false);
        lNext = L(b, "", 14, 314, 344, 34, 9, Pal.Dim, false);
        tQuick = T(b, "Try within 10 seconds", 14, 350, 170, 30, Quickly);
        tTry = T(b, "Practice, 10 seconds", 188, 350, 170, 30, Practice);
        planT = new Tog[3];
        for (int i = 0; i < 3; i++) {
            int q = i;
            planT[i] = T(b, "", 14, 386 + 32 * i, 344, 28, delegate { if (q < plans.Count) Arm(plans[q]); });
            planT[i].Visible = false;
        }
        tStop = T(b, "Stop", 14, 350, 344, 40, delegate {
            Disarm();
            Soon();
            Show2();
        });
        tStop.BackColor = Pal.Bad;
        tStop.Visible = false;
        L(b, "Look within +/-", 14, 487, 92, 20, 9, Pal.Tx, false);
        withinC = C(b, new[] { "Auto" }.Concat(Widths.Select(x => x + " ms")).ToArray(), 108, 484, 82);
        withinC.SelectedIndex = Array.IndexOf(Widths, within[Mi]) + 1;
        withinC.SelectedIndexChanged += delegate {
            int i = withinC.SelectedIndex;
            within[Mi] = i < 1 ? 0 : Widths[i - 1];
            SaveTimer();
            plans = new List<Spot>();
            Soon();
            ShowAuto();
        };
        lAuto = L(b, "", 198, 487, 160, 20, 9, Pal.Dim, false);
        L(b, "Seeds around the target. Tall = good, lines = the window.", 14, 518, 344, 18, 8.5f, Pal.Dim, false);
        strip = new StripPanel();
        strip.SetBounds(14, 540, 344, 36);
        b.Controls.Add(strip);
        lHabit = L(b, "", 14, 582, 344, 48, 8.5f, Pal.Dim, false);
        T(b, "Reset habit", 14, 634, 110, 24, delegate {
            habit.Clear();
            SaveTimer();
            ShowHabit();
            Soon();
        });
        Tog so = null;
        so = T(b, "Sound", 131, 634, 110, 24, delegate {
            sound = !sound;
            so.Set(sound);
            SaveTimer();
            if (!sound)
                Hush();
            else if (aim != null) Beeps();
        });
        so.Set(sound);
        OnTop(b, 248);
        var d = Card(928, 400, "3.  If you hit it exactly", 205);
        lSeedT = L(d, "", 14, 38, 372, 18, 8.5f, Pal.Dim, false);
        hitMap = Core.M > 1 ? new SpawnMap() : Core.DR ? new RiseMap { Hint = "" } : new MapPanel();
        hitMap.Fixed = true;
        hitMap.Cursor = Cursors.Default;
        hitMap.SetBounds(14, 60, 372, Core.M > 1 ? 150 : 260);
        d.Controls.Add(hitMap);
        twin = new TwinPanel();
        twin.SetBounds(14, Core.M > 1 ? 216 : 330, 376, Core.M > 1 ? 440 : 320);
        if (Core.M > 1) {
            twin.Step = 16;
            twin.Side = 92;
            Unproven(d, 220);
        }
        d.Controls.Add(twin);
        if (beat == null) {
            beat = new System.Windows.Forms.Timer { Interval = 33 };
            beat.Tick += delegate { Beat(); };
            FormClosing += delegate {
                beat.Stop();
                Hush();
            };
        }
        Uptime.Sync();
        ShowHabit();
    }

    void ShowAuto() {
        if (lAuto == null || lAuto.IsDisposed) return;
        lAuto.Text = within[Mi] > 0 || autoW == 0 ? "" : "of the target: now " + autoW + " ms";
    }

    void Tab(int i) {
        One(tabT, i);
        pWant.Visible = i == 0;
        pGot.Visible = i == 1;
    }

    // three buttons for each movable part, used for both the wish and what you saw
    Tog[][] PartRows(Panel p, int y, int step, string none, Action<int, int> set) {
        var t = new Tog[7][];
        for (int i = 0; i < 7; i++) {
            int q = i;
            L(p, Rise.PartNames[i], 14, y + step * i + 3, 76, 20, 9, Pal.Tx, false);
            t[i] = new Tog[3];
            for (int k = 0; k < 3; k++) {
                int v = k - 1;
                t[i][k] = T(p, k == 0 ? none : Rise.Spots[i][v], k == 0 ? 92 : 172 + 169 * v, y + step * i, k == 0 ? 76 : 165,
                    step - 3, delegate {
                    set(q, v);
                });
                t[i][k].Font = new Font("Segoe UI", 8.25f);
            }
        }
        return t;
    }

    ComboBox Pick(Panel p, string[] names, int x, int y, int w, Action<int> set) {
        var c = C(p, new[] { "Any" }.Concat(names).ToArray(), x, y, w);
        c.SelectedIndexChanged += delegate {
            if (!filling) {
                set(c.SelectedIndex - 1);
                Wish();
            }
        };
        return c;
    }

    void WantRise(Panel p) {
        L(p, "Spawns that are fine (none marked = any)", 14, 0, 300, 18, 9, Pal.Dim, false);
        var m = new RiseMap { Hint = "" };
        m.SetBounds(14, 20, 300, 300);
        m.Changed = delegate {
            G.Spawns = m.Marks;
            Wish();
        };
        p.Controls.Add(m);
        wantMap = m;
        L(p, "Moving parts on the power floor, at most", 328, 0, 180, 34, 9, Pal.Dim, false);
        maxT = new Tog[4];
        for (int i = 0; i < 4; i++) {
            int q = i;
            maxT[i] = T(p, i == 3 ? "Any" : "" + i, 328 + 45 * i, 38, 43, 28, delegate {
                G.Max = q;
                Wish();
            });
        }
        L(p, "Tower order", 328, 80, 178, 18, 9, Pal.Dim, false);
        orderC = new ComboBox[4];
        for (int i = 0; i < 4; i++) {
            int q = i;
            L(p, (i + 1) + ".", 328, 103 + 29 * i, 20, 20, 9.5f, Pal.Tx, false);
            orderC[i] = Pick(p, Rise.Legs, 350, 100 + 29 * i, 156, v => G.SetOrder(q, v));
        }
        tRule = T(p, "Also meet my restart rule", 328, 222, 178, 26, delegate {
            withRule = !withRule;
            Wish();
        });
        lRuled = L(p, "", 328, 250, 180, 44, 8.25f, Pal.Dim, false);
        T(p, "Clear all", 328, 298, 178, 26, Clear);
        wantPart = PartRows(p, 332, 26, "Any", (i, v) => {
            G.Parts[i] = v;
            Wish();
        });
    }

    void WantBuried(Panel p) {
        L(p, "Spawns that are fine (none marked = any)", 14, 0, 300, 18, 9, Pal.Dim, false);
        var m = new MapPanel { Multi = true };
        m.SetBounds(14, 20, 300, 260);
        m.Changed = delegate {
            G.Spawns = m.Marks;
            Wish();
        };
        p.Controls.Add(m);
        wantMap = m;
        L(p, "Character (click again for any)", 328, 0, 180, 18, 9, Pal.Dim, false);
        wantChr = new Tog[4];
        for (int i = 0; i < 4; i++) {
            int q = i;
            wantChr[i] = T(p, Core.Chars[i], 328, 20 + 32 * i, 178, 28, delegate {
                G.Char = G.Char == q ? -1 : q;
                Wish();
            });
        }
        T(p, "Clear all", 328, 252, 178, 28, Clear);
        L(p, "Order of the drops (Carpenter and Fire Sale not counted)", 14, 296, 490, 18, 9, Pal.Dim, false);
        orderC = new ComboBox[4];
        for (int i = 0; i < 4; i++) {
            int q = i;
            L(p, (i + 1) + ".", 14 + 124 * i, 319, 18, 20, 9.5f, Pal.Tx, false);
            orderC[i] = Pick(p, Core.Droppable, 32 + 124 * i, 316, 102, v => G.SetOrder(q, v));
        }
        L(p, "Signs you don't want to need (three of the five are needed)", 14, 358, 490, 18, 9, Pal.Dim, false);
        signW = new Tog[5];
        for (int i = 0; i < 5; i++) {
            int q = i;
            signW[i] = T(p, Core.SignNames[i], 14 + 99 * i, 378, 96, 28, delegate {
                G.Signs ^= 1 << q;
                Wish();
            });
        }
        L(p, "First maze walls to come up", 14, 420, 240, 18, 9, Pal.Dim, false);
        mazeC = Pick(p, Core.MazeNames, 14, 440, 240, v => G.Maze = v);
        L(p, "First box place after a teddy", 266, 420, 240, 18, 9, Pal.Dim, false);
        boxC = Pick(p, Core.BoxSpots.Take(4).ToArray(), 266, 440, 240, v => G.Box = v);
    }

    void Clear() {
        goals[Mi] = Goal.For(Mi);
        Wish();
    }

    void ShowGoal() {
        if (Core.M > 1) {
            ShowGoalNew();
            return;
        }
        filling = true;
        var g = G;
        wantMap.Marks = g.Spawns;
        wantMap.Invalidate();
        for (int i = 0; i < 4; i++) orderC[i].SelectedIndex = g.Order[i] + 1;
        if (Core.DR) {
            tRule.Enabled = HasRule;
            tRule.Set(Ruled);
            string cl = string.Join(", ", RuleRow.Where(ClashAt).Select(i => Rise.PartNames[RulePart[i]]).ToArray());
            lRuled.ForeColor = cl != "" ? orange : Pal.Dim;
            lRuled.Text = !HasRule ? "No rule set. You set it on the normal page." : cl != "" ? cl
                + ": your rule and the spot you picked below don't agree." : RuleText.Replace("  ", "\n");
            One(maxT, g.Max);
            for (int i = 0; i < 7; i++) One(wantPart[i], g.Parts[i] + 1);
        } else {
            One(wantChr, g.Char);
            for (int i = 0; i < 5; i++) signW[i].Set((g.Signs >> i & 1) == 1);
            mazeC.SelectedIndex = g.Maze + 1;
            boxC.SelectedIndex = g.Box + 1;
        }
        filling = false;
    }

    void Wish() {
        SaveTimer();
        ShowGoal();
        if (aim != null && !aim.Practice) Disarm();
        plans = new List<Spot>();
        rate = -1;
        Soon();
        Show2();
    }

    // what you saw: the same entries as on the normal page
    void GotMap(Panel p, int w, int h) {
        map.SetBounds(14, 20, w, h);
        map.Changed = Marked;
        p.Controls.Add(map);
        L(p, Core.DR ? "Where did you spawn? Mark every spot it could be." : "Where did you spawn?", 14, 0, w + 12, 18, 9,
            Pal.Dim, false);
    }

    void Teaching(Panel p, int x, int w, int y) {
        if (Core.DR) {
            tAdd = T(p, "Add run to calibration", x, y, 130, 26, SaveCal);
            tAdd.BackColor = Pal.Good;
            tUndo = T(p, "Undo last", x + 133, y, w - 133, 26, Undo);
            tAdd.Font = tUndo.Font = new Font("Segoe UI", 8.25f);
            lDelay = L(p, "", x, y + 30, w, 67, 8.25f, Pal.Tx, false);
            return;
        }
        tAdd = T(p, "Add run to calibration", x, y, w, 30, SaveCal);
        tAdd.BackColor = Pal.Good;
        tUndo = T(p, UndoText, x, y + 34, w, 26, Undo);
        if (!Core.DR) {
            lOne = L(p, "", x, y + 64, w, 66, 9, Pal.Tx, false);
            y += 68;
        }
        lDelay = L(p, "", x, y + 66, w, 84, 9, Pal.Tx, false);
    }

    void GotRise(Panel p) {
        map = new RiseMap { Hint = "" };
        GotMap(p, 282, 282);
        Who(p, 0, 95, 32, 312);
        Expects(p, 312, 86, 194, false);
        Teaching(p, 312, 194, 176);
        lFit = L(p, "", 312, 273, 194, 31, 9, Pal.Tx, false);
        partT = PartRows(p, 306, 23, "Not checked", (i, v) => {
            saw.Parts[i] = v;
            ShowSaw();
            Marked();
        });
        lAssumed = L(p, "Assumed from your rule:", 14, 469, 152, 18, 8.5f, Pal.Guess, false);
        RuleButtons(p, 172, 467, 165, 21);
        lCal = L(p, "", 14, 489, 492, 31, 8.5f, orange, false);
    }

    void GotBuried(Panel p) {
        map = new MapPanel();
        GotMap(p, 282, 300);
        Who(p, 0, 95, 32, 312);
        Teaching(p, 312, 194, 92);
        lFit = L(p, "", 312, 314, 194, 50, 9, Pal.Tx, false);
        L(p, "First drop", 14, 368, 120, 20, 9.5f, Pal.Tx, false);
        var t = new Tog[7];
        for (int k = 0; k < 7; k++) {
            int v = k - 1;
            Action set = delegate {
                saw.Drop = v;
                ShowSaw();
                Solve();
            };
            t[k] = k == 0 ? T(p, "Not seen", 420, 367, 86, 20, set)
                : T(p, Core.FirstDrops[v], 14 + 166 * (v % 3), 392 + 32 * (v / 3), 160, 28, set);
        }
        dropT = t;
        lCal = L(p, "", 14, 460, 492, 56, 9, orange, false);
    }

    // ---- planning, on a thread of its own
    readonly object scanLock = new object();
    string scanKey;
    uint scanFrom;
    bool[] scan;
    void Soon() { if (Timed && clock != null) Replan(); }
    double exact;
    double Until(Spot p, double now) { return unchecked((int)(p.Seed - (uint)DelayNow - (uint)(long)now)) - Bias; }
    string early = "";

    // ---- what a seed gives, in the words of the normal page
    static string[] RowNames() {
        return Core.M > 1 ? NewNames() : Core.DR ? new[]
            { "Spawn", "Character", "Tower 1", "2", "3", "4" }.Concat(Rise.PartNames).ToArray() : new[]
            { "Spawn", "Character", "Drop 1", "2", "3", "4", "Signs", "", "", "Maze 1", "2", "3", "4", "5", "Teddy box" };
    }

    string[] Rows(SeedInfo s, bool extra) {
        var o = new List<string> { "" + (s.Spawn + 1), Core.Chars[s.Char] };
        if (Core.DR) {
            o.AddRange(s.Tower);
            o.AddRange(s.Parts.Select((v, i) => Rise.Spots[i][v]));
            return o.ToArray();
        }
        o.AddRange((extra ? new[] { Core.FirstDrops[saw.Drop] }.Concat(s.Drops).Take(4) : s.Drops));
        o.AddRange(s.Signs);
        o.AddRange(Enumerable.Range(1, 5).Select(i => Core.MazeNames[s.Maze[i]]));
        o.Add(Next(s.Box)[0]);
        return o.ToArray();
    }

    void Expect(Aim x) {
        bool known = Ready(Model());
        twin.Names = RowNames();
        twin.B = null;
        twin.HeadB = "";
        if (x == null || !known) {
            twin.A = null;
            twin.HeadA = "";
            strip.Hit = null;
            lSeedT.Text = known ? "Pick a moment and this shows what an exact hit gives." : "Needs your restart delay first.";
            hitMap.Set(-1);
            hitMap.Invalidate();
            twin.Invalidate();
            strip.Invalidate();
            return;
        }
        if (Core.M > 1) {
            var c = MkNew(x.Seed, Def.Joins > 1 ? Tk : 1, 1);
            twin.A = RowsNew(c);
            hitMap.Set(-1);
            foreach (var o in c.O) hitMap.Marks |= 1 << o.Spawn;
        } else {
            var s = Mk(x.Seed, shift, 1).S;
            twin.A = Rows(s, false);
            hitMap.Set(s.Spawn);
        }
        twin.HeadA = "Exact hit";
        lSeedT.Text = "Target seed " + x.Seed + "   (uptime " + Up(x.Seed) + ")";
        hitMap.Invalidate();
        int half = StripPanel.Half(x.Within);
        strip.Within = x.Within;
        strip.Hit = Want.Empty ? new bool[2 * half + 1] : Plan.Scan(Want, Tk, unchecked(x.Seed - (uint)half), 2 * half + 1);
        strip.Mark = 999;
        strip.Invalidate();
        twin.Invalidate();
    }

    static string Off(int d) {
        return d == 0 ? "exactly on the target" : Math.Abs(d) + " ms " + (d > 0 ? "after" : "before") + " the target";
    }

    void ShowTimed() {
        Expect(aim ?? shot);
        lFit.Text = "";
        if (aim != null) {
            lVerdict.BackColor = Pal.Btn;
            lVerdict.Text = "Press " + key.Text + " on " + (sound ? "the long beep" : "GO");
            lSay.Text = (early == "" || !hasPress ? "" : early + "\n")
                + (aim.Practice ? "Practice. " : Pc(aim.Share) + " of the seeds within " + aim.Within
                + " ms of the target are good. Your chance: " + Pc(aim.Chance)
                + (rate >= 0 ? " (random restart " + Pc(rate) + ")" : "") + ". ")
                + (Ready(Model()) ? "Chance of the exact millisecond: " + Pc(aim.Exact) + "." : "");
            return;
        }
        if (vk == 0) {
            lVerdict.BackColor = Pal.Btn;
            lVerdict.Text = "Pick your restart key";
            lSay.Text =
                "First bind one in the game's console, for example: bind F5 fast_restart. Then pick the same key at the top left.";
            return;
        }
        if (!hasPress || shot == null && !Entered && lRestart.Text == "Waiting for a restart") {
            lVerdict.BackColor = Pal.Btn;
            lVerdict.Text = "Pick a moment below";
            lSay.Text = "";
            clock.Set("Ready", "", 0, false);
            return;
        }
        string how = shot == null ? "This restart wasn't timed." : shot.Err == 0 ? "You pressed on the exact millisecond."
            : "You pressed " + Math.Abs(shot.Err) + " ms " + (shot.Err > 0 ? "late" : "early") + ".";
        how = early + how;
        if (cands.Count == 0) {
            lVerdict.BackColor = Pal.Btn;
            lVerdict.Text = "No seed fits";
            lFit.Text = NoFit;
            lSay.Text = how;
            return;
        }
        var want = ruleOff ? G : Want;
        double g;
        if (Core.M > 1)
            g = cands.Sum(c => c.W * Share(c, want));
        else {
            var q = new Quick(Core.DR, cands[0].S.Ticks);
            g = cands.Where(c => want.Meets(q.Read(c.S.T))).Sum(c => c.W);
        }
        var b = cands[0];
        bool one = b.W > 0.9, known = Model() != null;
        int d = shot == null ? 0 : unchecked((int)(b.S.T - shot.Seed));
        string doubt = Doubt;
        if (Broken == "" && Assuming && doubt == "")
            how += " Assuming your rule.";
        else if (ruleMiss) how += " Your restart rule fits no seed here, so it isn't used.";
        if (Broken != "") how += " Your rule says restart: " + Broken + ".";
        if (Broken != "") {
            lVerdict.BackColor = Pal.Bad;
            lVerdict.Text = "RESTART: YOUR RULE";
        } else if (Clash && !ruleOff) {
            lVerdict.BackColor = Pal.Btn;
            lVerdict.Text = "Your rule and goals don't agree";
        } else if (want.Empty) {
            lVerdict.BackColor = Pal.Btn;
            lVerdict.Text = "Restart caught";
        } else {
            lVerdict.BackColor = g > 0.95 ? Pal.Good : g < 0.05 ? Pal.Bad : Pal.Warn;
            lVerdict.Text = g > 0.95 ? (Assuming ? "KEEP if your rule holds" : "KEEP THIS RUN") : g < 0.05 ? "RESTART  (" + Pc(g)
                + " good)" : Pc(g) + " good: enter more";
        }
        lFit.Text = Found && beyond == 0 ? "Seed found: " + b.S.T + " (" + DelayOf(b) + " ms after your press)" : FitText;
        if (!known && !Entered) {
            lSay.Text = how + "\nEnter what you see under What you got.";
            return;
        }
        lSay.Text = how + (shot == null || !known ? "" : one ? (doubt == "" ? "\nThe real seed was " : "\nThe seed found was ")
            + Off(d) + (d == 0 ? ". EXACT HIT." : ".") : "\nMost likely seed: " + Off(d) + ", " + Pc(b.W) + " sure.")
            + (doubt != "" ? "\n" + doubt : one ? "" : "\nEnter what you see under What you got to pin it down.");
        twin.B = Core.M > 1 ? RowsNew(b) : Rows(b.S, Extra1);
        twin.HeadB = one ? "This restart" : "Best guess, " + Pc(b.W);
        if (shot != null) {
            strip.Mark = d;
            strip.Invalidate();
        }
        twin.Invalidate();
    }
}
