// The window itself, the restart key and the parts all maps share.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

public partial class Helper : Form {
    [DllImport("winmm.dll")] static extern uint timeGetTime();
    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint p);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
    public string DataFile;
    List<double> delays = new List<double>();
    uint press;
    bool hasPress;
    int restarts, vk, chr = -1;
    bool stop;
    List<Cand> cands = new List<Cand>();
    Tog top;
    ComboBox mapC;
    Tog[] compT, chT, ammoT, signT;
    int limit = 2, shift;
    MapPanel map;
    Label lRestart, lDelay, lSeed, lFit, lVerdict, lInfo;
    ComboBox key;
    static readonly List<Tuple<string, int>> Keys2 = Enumerable.Range(1, 12).Select(i => Tuple.Create("F" + i, 0x6F + i))
        .Concat(new[] { Tuple.Create("Insert", 0x2D), Tuple.Create("Home", 0x24), Tuple.Create("End", 0x23),
        Tuple.Create("Page Up", 0x21), Tuple.Create("Page Down", 0x22), Tuple.Create("Delete", 0x2E), Tuple.Create("Mouse 3", 4),
        Tuple.Create("Mouse 4", 5), Tuple.Create("Mouse 5", 6) })
        .Concat(Enumerable.Range(0, 10).Select(i => Tuple.Create("Numpad " + i, 0x60 + i)))
        .Concat(Enumerable.Range(0, 10).Select(i => Tuple.Create("" + i, 0x30 + i)))
        .Concat(Enumerable.Range(0, 26).Select(i => Tuple.Create("" + (char)(65 + i), 0x41 + i))).ToList();

    Label L(Control p, string t, int x, int y, int w, int h, float sz, Color c, bool bold) {
        var l = new Label { Text = t, ForeColor = c, Font = new Font("Segoe UI", sz, bold ? FontStyle.Bold : FontStyle.Regular),
            AutoSize = false };
        l.SetBounds(x, y, w, h);
        p.Controls.Add(l);
        return l;
    }

    Panel Card(int x, int w, string t, int head = 0) {
        var p = new Panel { BackColor = Pal.Card };
        p.SetBounds(x, 12, w, 664);
        Controls.Add(p);
        L(p, t, 14, 10, head > 0 ? head : w - 28, 24, 11.5f, Pal.Tx, true);
        return p;
    }

    Tog T(Control p, string t, int x, int y, int w, int h, Action a) {
        var b = new Tog(t, x, y, w, h);
        b.Click += delegate { a(); };
        p.Controls.Add(b);
        return b;
    }

    ComboBox C(Control p, string[] it, int x, int y, int w) {
        var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Pal.Btn, ForeColor = Pal.Tx,
            FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5f) };
        c.Items.AddRange(it);
        c.SetBounds(x, y, w, 26);
        c.SelectedIndex = 0;
        p.Controls.Add(c);
        return c;
    }

    public static string Up(uint t) {
        return string.Format("{0}:{1:00}:{2:00}.{3:000}", t / 3600000, t / 60000 % 60, t / 1000 % 60, t % 1000);
    }

    public Helper(string data) {
        DataFile = data;
        try {
            Core.M = File.Exists(data) ? Math.Max(0, Array.FindIndex(Files, x => File.ReadAllLines(data).Contains("map " + x)))
                : 0;
        } catch {
        }
        BackColor = Pal.Bg;
        ForeColor = Pal.Tx;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 9f);
        AutoScaleMode = AutoScaleMode.None;
        LoadTimer();
        KeepClock();
        Build();
        FormClosing += delegate { stop = true; };
        timeBeginPeriod(1);
        var th = new Thread(Watch) { IsBackground = true, Priority = ThreadPriority.AboveNormal };
        th.Start();
    }

    // the window for the chosen map
    void Build() {
        // three columns on both maps, Die Rise's first one is wider; growing must not push the window off the screen
        LeaveTimer();
        var area = Screen.FromControl(this).WorkingArea;
        bool inside = Right <= area.Right;
        ClientSize = new Size(Timed || Core.M == 2 ? 1340 : Core.M > 0 ? 1148 : 1136, 688);
        if (Visible && inside && Right > area.Right) Left = Math.Max(area.Left, area.Right - Width);
        foreach (var c in Controls.Cast<Control>().ToArray()) c.Dispose();
        Controls.Clear();
        ResetPages();
        Text = "BO2 RNG Tool - " + Names[Core.M];
        compT = null;
        delays.Clear();
        cals.Clear();
        saw = Blank();
        markT = null;
        wishT = null;
        ruleB = null;
        pPick = null;
        list = null;
        partT = null;
        dropT = null;
        lCal = null;
        lOne = null;
        lExp = null;
        tAdd = null;
        viewT = null;
        tClear = null;
        clock = null;
        chr = -1;
        cands = new List<Cand>();
        // --- left: restart and what you see
        if (Timed)
            TimerPage();
        else if (Core.M > 1)
            NewMap();
        else if (Core.DR)
            Rises();
        else {
            var a = Card(12, 356, "1.  Restart", 150);
            MapKey(a, 198);
            TimerSwitch(a, 232);
            L(a, "Where did you spawn?  (arrow = where you look)", 14, 106, 328, 20, 9, Pal.Dim, false);
            map = new MapPanel();
            map.SetBounds(14, 128, 328, 300);
            map.Changed = Solve;
            a.Controls.Add(map);
            Who(a, 440, 162, 34);
            lFit = L(a, "", 14, 538, 328, 36, 9, Pal.Tx, false);
            lSeed = L(a, "", 14, 580, 328, 20, 9, Pal.Dim, false);
            OnTop(a, 232);
            Buried();
            FirstDrop(Card(758, 366, "3.  Additional information"));
        }
        LoadD();
        if (Core.DR && !Timed) One(limT, limit - 1);
        if (Core.M > 0) {
            ShowRule();
            ShowSaw();
            ShowExpected();
        }
        ShowDelay();
        if (hasPress || Timed) Show2();
        Waiting();
        if (Timed) beat.Start();
    }

    // the parts of the left column that all maps have
    void MapKey(Panel a, int x) {
        mapC = C(a, Names, x, 8, 144);
        mapC.SelectedIndex = Core.M;
        mapC.SelectedIndexChanged += delegate {
            int q = mapC.SelectedIndex;
            if (q >= 0 && q != Core.M && !loading) BeginInvoke((Action)(() => GoTo(q)));
        };
        // vk 0 = no key chosen yet, so nothing is caught
        L(a, "Your fast_restart key", 14, 42, 140, 20, 9, Pal.Dim, false);
        key = C(a, Keys2.Select(k => k.Item1).ToArray(), x, 38, 144);
        key.SelectedIndex = Keys2.FindIndex(k => k.Item2 == vk);
        key.SelectedIndexChanged += delegate {
            if (key.SelectedIndex < 0) return;
            vk = Keys2[key.SelectedIndex].Item2;
            if (!loading) FreeKeys();
            Save();
            if (!loading) Waiting();
        };
        lRestart = L(a, Idle, 14, 72, 288, 24, 11, Pal.Tx, true);
    }

    string Idle { get { return vk == 0 ? "Pick your key above" : "Waiting for a restart"; } }

    // before the first restart: what to do next
    void Waiting() {
        if (hasPress) return;
        lRestart.Text = Idle;
        lRestart.ForeColor = vk == 0 ? orange : Pal.Tx;
        if (Timed) {
            ShowTimed();
            return;
        }
        lVerdict.Text = vk == 0 ? "Pick your restart key" : "Restart to begin";
        bool fresh = cals.Count + delays.Count == 0;
        string bind = "In the game's console, bind a key to fast_restart, for example:  bind F5 fast_restart";
        if (Core.M > 0) {
            lNote.Text = vk == 0 ? "First bind one in the game's console:  bind F5 fast_restart" : "";
            return;
        }
        lInfo.Text = !fresh && vk != 0 ? "" : "First steps\n\n1.  " + bind
            + "\n\n2.  Pick the same key at the top left.\n\n3.  Teach the tool your restart delay. That is quickest on Die Rise: restart, mark what you see, add the run, 3 to 5 times. Buried uses it too.\n\n4.  Then restart here and enter your spawn and character.";
    }

    void Who(Panel a, int y, int w, int step, int x = 14) {
        L(a, "Who are you?", x, y, 200, 18, 9, Pal.Dim, false);
        chT = new Tog[4];
        for (int i = 0; i < 4; i++) {
            int q = i;
            chT[i] = T(a, People[i], x + (w + 4) * (i % 2), y + 19 + step * (i / 2), w, 29, delegate {
                chr = q;
                One(chT, q);
                Solve();
            });
        }
    }

    void OnTop(Panel a, int x) {
        top = T(a, "Stay on top", x, 634, 110, 24, delegate {
            top.Set(!top.Sel);
            TopMost = top.Sel;
        });
    }

    void Watch() {
        bool was = false;
        while (!stop) {
            WatchMarks(timeGetTime(), isDown, hold);
            bool d = (GetAsyncKeyState(vk) & 0x8000) != 0;
            if (d && !was) {
                uint t = timeGetTime();
                try { BeginInvoke((Action)(() => Pressed(t))); } catch { }
            }
            was = d;
            Thread.Sleep(1);
        }
    }

    void One(Tog[] t, int i) { for (int k = 0; k < t.Length; k++) t[k].Set(k == i); }

    void Pressed(uint t) {
        Remember();
        press = t;
        hasPress = true;
        restarts++;
        map.Set(-1);
        if (Core.DR) {
            pinned = false;
            View(false);
        }
        map.Invalidate();
        chr = -1;
        One(chT, -1);
        saw = Blank();
        if (pPick != null) pPick.Visible = false;
        ruleOff = ruleMiss = false;
        ShowSaw();
        Tell("");
        lRestart.Text = "Restart " + restarts + " caught";
        early = "";
        Restarted();
        Caught(t);
        Solve();
    }

    void ShowDelay() {
        // one run alone could hold a wrong entry
        var t = Learned(true);
        int used = Used().Count() + Typed().Count;
        bool alone = Alone, ok = t == null || Ready(t);
        string me = Names[Core.M], other = Core.DR ? "Buried" : Core.M == 0 ? "Die Rise" : "Buried and Die Rise";
        bool lend = cals.Any(Lends) || Core.M > 0 && delays.Count > 0;
        string d = t == null ? "" : t.Delay.ToString("0"), s = t == null ? "" : t.Half.ToString();
        int lo, hi;
        Near(t, out lo, out hi);
        string at = " Looks first at " + lo + " to " + hi + " ms.";
        tUndo.Enabled = cals.Any(x => x.Map == Core.M);
        lDelay.Text = (alone ? me + "'s own " + Own + " runs, "
            + (Own > Newest ? "only the newest " + Newest + " count." : "nothing borrowed.") : (Core.M > 1 ? "" : me + ": ") + Own
            + " of 5 own runs" + (lend ? ", borrowing " + other + "." : ".")) + "\n"
            + (t == null ? "Restart delay not learned yet." + at
            + (Core.DR ? " Add 3 to 5 runs with all parts marked." : " Quickest on Die Rise, with all its parts.") : ok
            ? "Restart delay: " + d + " ms, give or take " + s + ".\n" + at.Trim() : "Restart delay not settled. Best guess " + d
            + " ms, " + (used == 1 ? "from one run only" : (100 * t.Sure).ToString("0") + "% sure") + "." + at
            + " Add another run.");
        if (Timed)
            lFrom.Text = t == null ? "" : (alone ? "Own delay " : "Delay ") + d + " ms, give or take " + s
                + (alone ? "" : " (" + Own + " of 5 own)");
        ShowOne();
        ShowExpected();
        Soon();
    }

    // ---- where to look: only the usual delays, learned or 20 give or take 20. If none of those seeds fits, 1 ms more to each
    // side at a time, up to the first that does
    // beyond: how many ms outside the usual range the seeds were found. ruleFar: without the restart rule a usual delay would fit
    public const int First = 20, Farthest = 150, Newest = 20;
    int from, to, beyond;
    bool ruleFar;
    static int Far(int hi) { return Math.Max(Farthest, hi + 50); }
    int DelayOf(Cand c) { return unchecked((int)(c.S.T - press)); }

    // one seed left counts as found, inside the usual range or not
    bool Found { get { return cands.Count == 1; } }
    string NoFit { get { return "Nothing fits up to " + Far(to) + " ms. Check your marks."; } }
}
