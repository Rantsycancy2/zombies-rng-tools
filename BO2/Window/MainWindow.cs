// The window itself, the restart key and the parts all maps share.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

public partial class Helper : Form {
    [DllImport("winmm.dll")] static extern uint timeGetTime();
    [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint p);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k);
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

    public string DataFile;
    List<double> delays = new List<double>();
    uint press;
    bool hasPress;
    int restarts, vk, chr = -1;
    bool stop;
    List<Cand> cands = new List<Cand>();
    Tog top;
    ComboBox mapC;
    Tog[] chT, ammoT, signT;
    int limit = 2, shift;
    MapPanel map;
    Label lFrom, lRestart, lDelay, lSeed, lFit, lVerdict, lInfo;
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
        FormBorderStyle = FormBorderStyle.None;
        ResizeRedraw = true;
        MaximizeBox = false;
        Font = new Font("Segoe UI", 9f);
        AutoScaleMode = AutoScaleMode.None;
        LoadLook();
        KeepClock();
        Build();
        Application.AddMessageFilter(this);
        FormClosing += delegate {
            stop = true;
            SaveLook();
        };
        Disposed += delegate { Application.RemoveMessageFilter(this); };
        timeBeginPeriod(1);
        var th = new Thread(Watch) { IsBackground = true, Priority = ThreadPriority.AboveNormal };
        th.Start();
    }

    // the window for the chosen map
    void Build() {
        // two or three columns, built in their normal size
        StopKey();
        Still(true);
        framed = false;
        Look.K = 1;
        pageWide = Core.M == 2 ? 1190 : Core.M == 3 ? 770 : Core.M == 4 ? 1036 : Core.M > 0 ? 1148 : 758;
        foreach (var c in Controls.Cast<Control>().ToArray()) c.Dispose();
        Controls.Clear();
        ResetPages();
        if (tipT != null) tipT.Dispose();
        tip = null;
        tipT = null;
        Text = "BO2 RNG Tool - " + Names[Core.M];
        delays.Clear();
        cals.Clear();
        saw = Blank();
        markT = null;
        ruleB = null;
        pPick = null;
        list = null;
        partT = null;
        dropT = null;
        rows.Clear();
        held = null;
        if (rowTip != null) rowTip.Dispose();
        rowTip = null;
        assumeT = null;
        groupT = null;
        tGroups = null;
        lCal = null;
        lOne = null;
        lDelay = null;
        lExp = null;
        tAdd = null;
        viewT = null;
        tClear = null;
        lFrom = null;
        pKeys = null;
        chr = -1;
        cands = new List<Cand>();
        // --- left: restart and what you see
        if (Core.M > 1)
            NewMap();
        else if (Core.DR)
            Rises();
        else {
            BuriedStart(Card(12, 356, "1.  Restart", 150));
            Buried();
        }
        LoadD();
        if (Core.DR) One(limT, limit - 1);
        if (Core.M > 0) {
            ShowRule();
            ShowSaw();
            ShowExpected();
        }
        ShowDelay();
        if (hasPress) Show2();
        Waiting();
        Frame();
        Still(false);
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
        key = KeyB(a, 0, x, 37, 144, 27);
        ShowKeyBoxes();
        lRestart = L(a, Idle, 14, 72, 288, 24, 11, Pal.Tx, true);
    }

    string Idle { get { return vk == 0 ? "Set your key above" : "Waiting for a restart"; } }

    // before the first restart: what to do next
    void Waiting() {
        if (hasPress) return;
        lRestart.Text = Idle;
        lRestart.ForeColor = vk == 0 ? orange : Pal.Tx;
        lVerdict.Text = vk == 0 ? "Set your restart key" : "Restart to begin";
        bool fresh = cals.Count + delays.Count == 0;
        string bind = "In the game's console, bind a key to fast_restart, for example:  bind F5 fast_restart";
        if (Core.M > 0) {
            lNote.Text = vk == 0 ? "Bind one in the game's console, like  bind F5 fast_restart.  Then click the button at the top left and press it." : "";
            return;
        }
        lInfo.Text = !fresh && vk != 0 ? "" : "First steps\n\n1.  " + bind
            + "\n\n2.  Click the button at the top left and press the same key.\n\n3.  Teach the tool your restart delay. That is quickest on Die Rise: restart, mark what you see, add the run, 3 to 5 times. Buried uses it too.\n\n4.  Then restart here and mark your spawn and character."
            + (HasStart ? " The page assumes you only play " + SpotsText + "." : "");
    }

    void Who(Panel a, int y, int w, int step, int x = 14, int cols = 2) {
        L(a, "Who are you?", x, y, Math.Min(200, cols * (w + 4)), 18, 9, Pal.Dim, false);
        chT = new Tog[4];
        for (int i = 0; i < 4; i++) {
            int q = i;
            chT[i] = T(a, People[i], x + (w + 4) * (i % cols), y + 19 + step * (i / cols), w, Math.Min(29, step - 3), delegate {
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
        bool was = true;
        int last = -1;
        while (!stop) {
            turn = keyTurn;
            if (turn != last) {
                last = turn;
                was = true;
                hold.Rest();
            }
            if (waitFor < 0 && !hush) {
                WatchMarks(timeGetTime(), isDown, hold);
                bool d = isDown(vk);
                if (d && !was) {
                    uint t = timeGetTime();
                    Send(() => Pressed(t));
                }
                was = d;
            }
            Thread.Sleep(1);
        }
    }

    // from the watching thread to the window. A press from before a key was set no longer counts
    int turn;

    void Send(Action a) {
        int q = turn;
        try { BeginInvoke((Action)(() => { if (q == keyTurn && waitFor < 0) a(); })); } catch { }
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
        Restarted();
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
        if (lDelay != null) lDelay.Text = (alone ? me + "'s own " + Own + " runs, "
            + (Own > Newest ? "only the newest " + Newest + " count." : "nothing borrowed.") : (Core.M > 1 ? "" : me + ": ") + Own
            + " of 5 own runs" + (lend ? ", borrowing " + other + "." : ".")) + "\n"
            + (t == null ? "Restart delay not learned yet." + at
            + (Core.DR ? " Add 3 to 5 runs with all parts marked." : " Quickest on Die Rise, with all its parts.") : ok
            ? "Restart delay: " + d + " ms, give or take " + s + ".\n" + at.Trim() : "Restart delay not settled. Best guess " + d
            + " ms, " + (used == 1 ? "from one run only" : (100 * t.Sure).ToString("0") + "% sure") + "." + at
            + " Add another run.");
        if (lFrom != null)
            lFrom.Text = t == null ? "Restart delay not learned yet." : ok ? (alone ? "Own delay: " : "Delay: ") + d + " ms, give or take " + s
                + (alone ? "." : " (" + Own + " of 5 own runs).") : "Delay not settled. Best guess " + d + " ms.";
        ShowOne();
        ShowExpected();
    }

    // two runs that agree are the least that counts as learned
    bool Ready(Timing t) { return t != null && t.Sure >= 0.8 && Used().Count() + Typed().Count > 1; }

    static string Pc(double x) {
        return x > 0.995 && x < 1 ? "99%" : x <= 0 ? "0%" : x < 0.001 ? "under 0.1%" : x < 0.1
            ? (100 * x).ToString("0.0", CultureInfo.InvariantCulture) + "%" : (100 * x).ToString("0") + "%";
    }

    // the same restart on another form of the page, so what was entered goes along
    void SwitchPage() {
        int marks = Core.M > 0 ? map.Marks : 0, pick = map.Pick, c = chr;
        var s = saw;
        Build();
        if (hasPress) lRestart.Text = "Restart " + restarts + " caught";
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
