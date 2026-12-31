// The window without a Windows title bar: moving it, any size, see-through if you like, and where it was last time.

using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

public partial class Helper {
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr GetSystemMenu(IntPtr h, bool back);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool AppendMenu(IntPtr m, uint flags, UIntPtr id, string t);
    // Bar: the strip above the page with the name and the three buttons. PageHigh: the page with that and the row below it
    const int Bar = 18, PageHigh = 732, MostClear = 80, ResetId = 0x1F0;
    const float Least = 0.6f;
    int pageWide = 758;
    // wish: the size you chose, as a multiple of the normal one. It stays when a wide page needs a smaller one to fit the screen
    float wish = 1;
    // framed: the page is complete, so it can be scaled
    bool framed, full;
    int clear, scaledAt;
    // where it was before it filled the screen
    Point normalAt;
    Slider clearS;
    Label lClear;
    // 0 = nothing, 1 to 8 = an edge or a corner, 9 = moving
    int grab;
    Point grabFrom;
    Rectangle grabWas;

    string LookFile { get { return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(DataFile)), "bo2_tool_window.txt"); } }

    // Windows minimizes it from the taskbar, and shows its menu, only with these two
    protected override CreateParams CreateParams {
        get {
            var c = base.CreateParams;
            c.Style |= 0x20000 | 0x80000;
            return c;
        }
    }

    void LoadLook() {
        Point? at = null;
        try {
            if (File.Exists(LookFile))
                foreach (var l in File.ReadAllLines(LookFile)) {
                    float z;
                    int v;
                    var q = l.Split(' ');
                    if (q[0] == "zoom" && float.TryParse(q[1], NumberStyles.Float, CultureInfo.InvariantCulture, out z) && z >= Least
                        && z < 10) wish = z;
                    else if (q[0] == "transparency" && int.TryParse(q[1], out v)) clear = Math.Max(0, Math.Min(MostClear, v));
                    else if (q[0] == "place") at = new Point(int.Parse(q[1]), int.Parse(q[2]));
                    else if (l == "maximized") Shown += delegate { Fill(true); };
                }
        } catch {
        }
        if (at == null) return;
        if (!Seen1(at.Value)) {
            StartPosition = FormStartPosition.CenterScreen;
            return;
        }
        StartPosition = FormStartPosition.Manual;
        Location = at.Value;
    }

    void SaveLook() {
        var p = full ? normalAt : WindowState == FormWindowState.Normal ? Location : RestoreBounds.Location;
        try {
            File.WriteAllLines(LookFile, new[] { "zoom " + wish.ToString("0.0000", CultureInfo.InvariantCulture),
                "transparency " + clear, "place " + p.X + " " + p.Y }.Concat(full ? new[] { "maximized" } : new string[0]).ToArray());
        } catch {
        }
    }

    // is enough of the top left corner on a screen to grab it
    static bool Seen1(Point p) { return Screen.AllScreens.Any(s => s.WorkingArea.Contains(new Point(p.X + 60, p.Y + 10))); }

    // a screen was unplugged, or the window ended up outside for another reason
    void KeepSeen() {
        if (WindowState != FormWindowState.Normal || full || Seen1(Location) || Seen1(new Point(Right - 120, Top))) return;
        Middle();
    }

    void Middle() {
        var a = Screen.PrimaryScreen.WorkingArea;
        Location = new Point(a.X + Math.Max(0, (a.Width - Width) / 2), a.Y + Math.Max(0, (a.Height - Height) / 2));
    }

    // everything back to how it came: size, see-through and place. It is in the menu of the window (Alt + Space)
    void ResetLook() {
        full = false;
        wish = 1;
        clear = clearS.Value = 0;
        clearS.Invalidate();
        SeeThrough();
        WindowState = FormWindowState.Normal;
        SetSize();
        Middle();
    }

    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        var m = GetSystemMenu(Handle, false);
        if (m == IntPtr.Zero) return;
        AppendMenu(m, 0x800, UIntPtr.Zero, null);
        AppendMenu(m, 0, new UIntPtr(ResetId), "Normal size and place, not see-through");
    }

    protected override void WndProc(ref Message m) {
        if (m.Msg == 0x112 && ((int)(long)m.WParam & 0xFFF0) == ResetId) {
            ResetLook();
            return;
        }
        base.WndProc(ref m);
        // the screens changed
        if (m.Msg == 0x7E && framed) BeginInvoke((Action)(() => {
            if (full)
                Bounds = Screen.FromControl(this).WorkingArea;
            else {
                KeepSeen();
                SetSize();
            }
        }));
    }

    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        using (var p = new Pen(Pal.Line)) e.Graphics.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }

    // ---- when the page is complete: what is around it, then its real size
    void Frame() {
        foreach (Control c in Controls) c.Top += Bar;
        L(this, Text, 14, 7, 400, 20, 9, Pal.Dim, false);
        BarKey("\u2013", 112, delegate { WindowState = FormWindowState.Minimized; });
        BarKey("\u25A1", 78, delegate { Fill(!full); });
        BarKey("\u00D7", 44, Close);
        int y = 676 + Bar + 7;
        L(this, "Transparency", 14, y + 3, 84, 18, 9, Pal.Dim, false);
        clearS = new Slider(MostClear) { BackColor = Pal.Bg, Value = clear };
        clearS.SetBounds(100, y, 200, 22);
        Controls.Add(clearS);
        clearS.Moved = delegate {
            clear = clearS.Value;
            SeeThrough();
        };
        lClear = L(this, "", 306, y + 3, 44, 18, 9, Pal.Dim, false);
        T(this, "Normal size", 354, y, 100, 23, delegate {
            if (full) Fill(false);
            wish = 1;
            SetSize();
        });
        SeeThrough();
        Look.Note(this);
        Holds(this);
        framed = true;
        SetSize();
    }

    void BarKey(string t, int fromRight, Action a) { T(this, t, pageWide - fromRight, 5, 32, 20, a).BackColor = Pal.Bg; }

    // it can't get so clear that you lose it
    void SeeThrough() {
        Opacity = 1 - clear / 100.0;
        lClear.Text = clear + "%";
    }

    // ---- size
    Size SizeAt(float k) { return new Size((int)Math.Round(pageWide * k), (int)Math.Round(PageHigh * k)); }

    // the size you chose, but no larger than the screen
    void SetSize() {
        if (!full && WindowState != FormWindowState.Minimized) {
            var a = Screen.FromRectangle(new Rectangle(Location, new Size(200, 40))).WorkingArea;
            bool wide = Right <= a.Right, high = Bottom <= a.Bottom;
            ClientSize = SizeAt(Math.Max(Least, Math.Min(wish, Math.Min(a.Width / (float)pageWide, a.Height / (float)PageHigh))));
            // growing must not push it off the screen
            if (Visible && wide && Right > a.Right) Left = Math.Max(a.Left, a.Right - Width);
            if (Visible && high && Bottom > a.Bottom) Top = Math.Max(a.Top, a.Bottom - Height);
        }
        Scale1();
    }

    void Fill(bool on) {
        if (on == full) return;
        if (on) {
            normalAt = Location;
            full = true;
            Bounds = Screen.FromControl(this).WorkingArea;
            return;
        }
        full = false;
        Location = normalAt;
        SetSize();
    }

    protected override void OnClientSizeChanged(EventArgs e) {
        base.OnClientSizeChanged(e);
        // while you drag an edge the page follows a few times a second
        if (framed && !(grab > 0 && grab < 9 && Math.Abs(unchecked(Environment.TickCount - scaledAt)) < 60)) Scale1();
    }

    protected override void OnResize(EventArgs e) {
        base.OnResize(e);
        if (framed && WindowState == FormWindowState.Normal && IsHandleCreated && !full && grab == 0 && Visible)
            BeginInvoke((Action)KeepSeen);
    }

    void Scale1() {
        var s = ClientSize;
        if (!framed || WindowState == FormWindowState.Minimized || s.Width < 50 || s.Height < 50) return;
        float k = Math.Min(s.Width / (float)pageWide, s.Height / (float)PageHigh);
        k = Math.Abs(k - 1) < 0.005f ? 1 : (float)Math.Floor(k * 100 + 0.01f) / 100;
        Look.Main = this;
        Look.K = k;
        Look.Shift = new Point(Math.Max(0, (s.Width - (int)(pageWide * k)) / 2), Math.Max(0, (s.Height - (int)(PageHigh * k)) / 2));
        Still(true);
        SuspendLayout();
        Look.Fit(this);
        ResumeLayout();
        Still(false);
        scaledAt = Environment.TickCount;
    }

    // no drawing in between
    bool still;
    void Still(bool on) {
        if (on && Visible && IsHandleCreated) {
            SendMessage(Handle, 11, IntPtr.Zero, IntPtr.Zero);
            still = true;
        } else if (!on && still) {
            still = false;
            SendMessage(Handle, 11, new IntPtr(1), IntPtr.Zero);
            Invalidate(true);
        }
    }

    // ---- moving and resizing with the mouse: any empty spot moves it, an edge or a corner resizes it, a double click fills the screen
    void Holds(Control p) {
        if (p == this && !held1) {
            held1 = true;
            Grip(this);
        }
        foreach (Control c in p.Controls) {
            if (c is Label ? !rows.Concat(markRows.Values).Any(r => r.Title == c) : c.GetType() == typeof(Panel) || c is TowerPanel || c is Tile) Grip(c);
            Holds(c);
        }
    }

    bool held1;

    int EdgeAt(Point p) {
        if (full) return 0;
        float m = Math.Max(6, 8 * Look.K), c = 20 * Look.K;
        int w = ClientSize.Width, h = ClientSize.Height;
        bool l = p.X < m, r = p.X >= w - m, t = p.Y < Math.Min(m, 5 * Look.K), b = p.Y >= h - m;
        if (!l && !r && !t && !b) return 0;
        bool l2 = p.X < c, r2 = p.X >= w - c, t2 = p.Y < c, b2 = p.Y >= h - c;
        return t2 && l2 ? 4 : t2 && r2 ? 5 : b2 && l2 ? 7 : b2 && r2 ? 8 : l ? 1 : r ? 2 : t ? 3 : 6;
    }

    void Grip(Control c) {
        c.MouseDown += (o, e) => {
            if (e.Button != MouseButtons.Left) return;
            int side = c == this ? EdgeAt(e.Location) : 0;
            if (side == 0 && e.Clicks == 2) {
                Fill(!full);
                return;
            }
            if (full) return;
            grab = side == 0 ? 9 : side;
            grabFrom = Cursor.Position;
            grabWas = Bounds;
        };
        c.MouseMove += (o, e) => {
            if (c == this && grab == 0) {
                int s = EdgeAt(e.Location);
                Cursor = s == 1 || s == 2 ? Cursors.SizeWE : s == 3 || s == 6 ? Cursors.SizeNS : s == 4 || s == 8 ? Cursors.SizeNWSE
                    : s == 5 || s == 7 ? Cursors.SizeNESW : Cursors.Default;
            }
            if (grab == 0) return;
            if (e.Button != MouseButtons.Left)
                Drop();
            else
                Drag(Cursor.Position);
        };
        c.MouseUp += delegate { Drop(); };
        if (c == this) c.MouseLeave += delegate { if (grab == 0) Cursor = Cursors.Default; };
    }

    void Drag(Point at) {
        int dx = at.X - grabFrom.X, dy = at.Y - grabFrom.Y;
        if (grab == 9) {
            Location = new Point(grabWas.X + dx, grabWas.Y + dy);
            return;
        }
        // the shape stays, so the page always fills the window
        bool left = grab == 1 || grab == 4 || grab == 7, up = grab == 3 || grab == 4 || grab == 5, tall = grab == 3 || grab == 6;
        float k = tall ? (grabWas.Height + (up ? -dy : dy)) / (float)PageHigh : (grabWas.Width + (left ? -dx : dx)) / (float)pageWide;
        // Windows itself doesn't make a window larger than this
        var most = SystemInformation.MaxWindowTrackSize;
        k = Math.Min(k, Math.Min(most.Width / (float)pageWide, most.Height / (float)PageHigh));
        var s = SizeAt(Math.Max(Least, k));
        var b = new Rectangle(left ? grabWas.Right - s.Width : grabWas.X, up ? grabWas.Bottom - s.Height : grabWas.Y, s.Width, s.Height);
        if (b != Bounds) Bounds = b;
    }

    void Drop() {
        bool sized = grab > 0 && grab < 9;
        grab = 0;
        if (!sized) return;
        wish = Math.Max(Least, ClientSize.Width / (float)pageWide);
        if (Math.Abs(wish - 1) < 0.005f) wish = 1;
        Scale1();
    }
}
