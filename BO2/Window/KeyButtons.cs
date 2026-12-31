// Setting a key: click its button, then press the key.

using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// shows the key, in a smaller font if it is a long name
public class KeyButton : Tog {
    bool over;

    public KeyButton(int x, int y, int w, int h) : base("", x, y, w, h) { }

    protected override void OnMouseEnter(EventArgs e) {
        over = true;
        base.OnMouseEnter(e);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e) {
        over = false;
        base.OnMouseLeave(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        g.Clear(over && !Sel ? Pal.Line : BackColor);
        using (var p = new Pen(Sel ? Pal.Tx : Pal.Dim)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        var f = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
            | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
        for (float s = Font.Size; ; s -= 0.5f)
            using (var font = new Font(Font.FontFamily, s)) {
                if (s > 6.5f * Look.K && TextRenderer.MeasureText(g, Text, font, Size.Empty, f).Width > Width - 6) continue;
                TextRenderer.DrawText(g, Text, font, ClientRectangle, ForeColor, f);
                return;
            }
    }
}

public partial class Helper : IMessageFilter {
    [StructLayout(LayoutKind.Sequential)]
    struct Msg {
        public IntPtr Wnd;
        public uint What;
        public IntPtr W, L;
        public uint Time;
        public int X, Y;
    }

    [DllImport("user32.dll")] static extern bool PeekMessage(out Msg m, IntPtr wnd, uint lo, uint hi, uint how);
    [DllImport("user32.dll")] static extern int GetMessageTime();

    const int WaitMs = 10000, NoteMs = 6000;
    // which button waits for a key: -1 = none, 0 = restart, 1 to 5 = marking key. While one waits, the thread that watches the
    // keys counts nothing. keyTurn goes up at every start and end, so a press from before is dropped, and every key has to be
    // let go once before it counts again
    volatile int waitFor = -1;
    volatile int keyTurn;
    int taken = -1, takenKey;
    bool eatClick;
    KeyButton key;
    KeyButton[] markB;
    Panel tip;
    Label tipL;
    Tog tipA, tipB;
    System.Windows.Forms.Timer tipT;

    KeyButton KeyB(Control p, int at, int x, int y, int w, int h) {
        var b = new KeyButton(x, y, w, h);
        b.Click += delegate { StartKey(at); };
        p.Controls.Add(b);
        return b;
    }

    static string Job(int at) { return at == 0 ? "the restart key" : "marking key " + at; }
    int KeyOf(int at) { return at == 0 ? vk : markVk[at - 1]; }
    KeyButton ButtonOf(int at) { return at == 0 ? key : markB == null || at > markB.Length ? null : markB[at - 1]; }

    void PutKey(int at, int k) {
        if (at == 0) {
            vk = k;
            return;
        }
        var v = (int[])markVk.Clone();
        v[at - 1] = k;
        markVk = v;
    }

    void ShowKeyBoxes() {
        if (key != null) {
            key.Text = waitFor == 0 ? "Press a key..." : vk == 0 ? "Click to set" : KeyName(vk);
            key.Set(waitFor == 0);
            if (waitFor != 0 && vk == 0) key.BackColor = Pal.Warn;
        }
        if (markB != null)
            for (int i = 0; i < markB.Length; i++) {
                markB[i].Text = waitFor == i + 1 ? "Press a key..." : KeyName(markVk[i]);
                markB[i].Set(waitFor == i + 1);
                if (Core.DR || Core.M == 4) markB[i].Visible = i < KeyCount;
            }
        if (alwaysT != null) One(alwaysT, always + 1);
    }

    void StartKey(int at) {
        if (waitFor >= 0) StopKey();
        taken = -1;
        waitFor = at;
        keyTurn++;
        ShowKeyBoxes();
        Ask("Press a key, or mouse button 3, 4 or 5. Esc cancels.");
    }

    // the text next to the button that waits. A marking key can also be switched off
    void Ask(string t) {
        bool off = waitFor > 0 && KeyOf(waitFor) != 0;
        Note(waitFor, t, WaitMs, taken >= 0 ? (KeyOf(waitFor) == 0 ? "Use it here" : "Swap") : off ? "Turn off" : "",
            taken >= 0 ? "Keep" : "Cancel");
    }

    void Note(int at, string t, int ms, string a, string b) {
        var k = ButtonOf(at);
        if (k == null) return;
        if (tip == null) {
            tip = new Panel { BackColor = Pal.Line, Visible = false };
            tip.Size = new Size(330, 92);
            Controls.Add(tip);
            tipL = L(tip, "", 10, 8, 310, 48, 9, Pal.Tx, false);
            tipA = T(tip, "", 10, 58, 100, 26, delegate {
                if (taken >= 0)
                    SwapKeys();
                else if (waitFor > 0)
                    SetKey(waitFor, 0);
            });
            tipB = T(tip, "", 114, 58, 100, 26, delegate { StopKey(); });
            Look.NoteOne(tip);
            Look.FitOne(tip);
            tipT = new System.Windows.Forms.Timer();
            tipT.Tick += delegate { StopKey(); };
        }
        tipL.Text = t;
        tipA.Text = a;
        tipB.Text = b;
        tipA.Visible = a != "";
        tipB.Visible = b != "";
        Look.Put(tipB, new Rectangle(a != "" ? 114 : 10, 58, 100, 26));
        int high = a + b != "" ? 92 : 62;
        // where the button is on the page
        var r = Look.Plain(k);
        for (var q = k.Parent; q != this; q = q.Parent) r.Offset(Look.Plain(q).Location);
        Look.Put(tip, new Rectangle(Math.Max(8, Math.Min(r.Left, pageWide - 338)),
            r.Bottom + 4 + high < PageHigh ? r.Bottom + 4 : r.Top - 4 - high, 330, high));
        tip.Visible = true;
        tip.BringToFront();
        tipT.Stop();
        tipT.Interval = ms;
        tipT.Start();
    }

    // ends the waiting and leaves the keys as they are
    void StopKey() {
        if (tipT != null) tipT.Stop();
        if (tip != null) tip.Visible = false;
        if (waitFor < 0) return;
        waitFor = -1;
        taken = -1;
        keyTurn++;
        ActiveControl = null;
        ShowKeyBoxes();
    }

    void SetKey(int at, int k) {
        PutKey(at, k);
        StopKey();
        KeysChanged();
    }

    void KeysChanged() {
        Save();
        ShowKeyBoxes();
        ShowKeys();
        Waiting();
    }

    void SwapKeys() {
        int at = waitFor, other = taken, mine = KeyOf(at), k = takenKey;
        PutKey(at, k);
        if (mine != 0)
            PutKey(other, mine);
        else
            FreeKeys();
        StopKey();
        KeysChanged();
    }

    // a key was pressed while a button waits
    void Pick(int k) {
        int at = waitFor;
        if (k == 0x1B) {
            StopKey();
            return;
        }
        taken = -1;
        string no = Refused(k);
        if (no != "") {
            Ask(no);
            return;
        }
        int other = Enumerable.Range(0, 1 + markVk.Length).Where(i => i != at && KeyOf(i) == k).DefaultIfEmpty(-1).First();
        if (other < 0) {
            SetKey(at, k);
            return;
        }
        // as long as nobody has set the marking keys, they make room by themselves
        if (at == 0 && (Core.M < 2 || Core.M == 4) && markVk.SequenceEqual(FirstKeys)) {
            PutKey(0, k);
            FreeKeys();
            StopKey();
            KeysChanged();
            Note(0, KeyName(k) + " was marking key " + other + "" + ". That one is " + KeyName(KeyOf(other)) + " now.", NoteMs,
                "", "");
            return;
        }
        string n = KeyName(k) + " is already " + Job(other) + ".";
        // the restart key can move, but never be off
        if (other == 0 && KeyOf(at) == 0) {
            Ask(n + " Press another key.");
            return;
        }
        taken = other;
        takenKey = k;
        Ask(n + (KeyOf(at) == 0 ? " Use it here? Then " + Job(other) + " gets the next free F key."
            : " Swap the two? Or press another key."));
    }

    // left and right Shift, Ctrl and Alt come with the same number
    static int WhichKey(int k, int l) {
        bool far = (l >> 24 & 1) == 1;
        return k == 0x10 ? (l >> 16 & 255) == 0x36 ? 0xA1 : 0xA0 : k == 0x11 ? far ? 0xA3 : 0xA2 : k == 0x12 ? far ? 0xA5 : 0xA4
            : k;
    }

    // AltGr arrives as left Ctrl and right Alt together
    static bool AltGr(int k) {
        Msg m;
        return k == 0xA2 && PeekMessage(out m, IntPtr.Zero, 0x100, 0x104, 0) && (m.What == 0x100 || m.What == 0x104)
            && (int)m.W == 0x12 && ((long)m.L >> 24 & 1) == 1 && m.Time == (uint)GetMessageTime();
    }

    // sees every key and click in this window before the page does. True = the page doesn't get it
    public bool PreFilterMessage(ref Message m) {
        int w = m.Msg;
        bool down = w == 0x100 || w == 0x104, up = w == 0x101 || w == 0x105;
        bool left = w == 0x201 || w == 0x203, right = w == 0x204 || w == 0x206;
        bool frame = w == 0xA1 || w == 0xA3 || w == 0xA4 || w == 0xA6;
        bool side = w == 0x207 || w == 0x209 || w == 0x20B || w == 0x20D || w == 0xA7 || w == 0xA9 || w == 0xAB || w == 0xAD;
        if (eatClick && (w == 0x202 || w == 0x205)) {
            eatClick = false;
            return true;
        }
        if (!down && !up && !left && !right && !frame && !side && w != 0x208 && w != 0x20C) return false;
        var c = Control.FromChildHandle(m.HWnd);
        if (c == null || c.FindForm() != this) return false;
        if (left || right) eatClick = false;
        if (down || up) {
            int l = unchecked((int)(long)m.LParam), k = WhichKey((int)m.WParam, l);
            if (waitFor < 0) {
                // the restart key and the marking keys do nothing else in this window. Alt + F4 still closes it
                bool alt = (l >> 29 & 1) == 1 && k != 0xA4 && k != 0xA5;
                return !alt && (k == vk || markVk.Take(KeyCount).Contains(k));
            }
            // Print Screen is only reported when it is let go. Bit 30: the key was down before
            if ((down && (l >> 30 & 1) == 0 || up && k == 0x2C) && !AltGr(k)) Pick(k);
            return true;
        }
        if (waitFor < 0) return false;
        if (frame) {
            StopKey();
            return false;
        }
        if (left || right) {
            if (c == tipA || c == tipB) return right;
            var b = c as KeyButton;
            bool next = left && b != null && b != ButtonOf(waitFor);
            if (c != tip && c != tipL) StopKey();
            eatClick = !next;
            return !next;
        }
        if (side) {
            bool x = w == 0x20B || w == 0x20D || w == 0xAB || w == 0xAD;
            Pick(!x ? 4 : ((long)m.WParam >> 16 & 0xFFFF) == 1 ? 5 : 6);
        }
        return true;
    }

    // a key pressed in another window isn't meant for the button
    protected override void OnDeactivate(EventArgs e) {
        base.OnDeactivate(e);
        if (waitFor >= 0) StopKey();
    }
}
