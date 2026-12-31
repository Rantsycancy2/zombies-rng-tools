// The little spawn map of Buried.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

public class MapPanel : Sheet {
    // the floor you can stand on at spawn, seen from above and to scale; the gap on its left side is the drop-down
    static readonly int[] Floor = { -3128, -816, -3096, -816, -3104, -800, -3064, -768, -2880, -792, -2856, -808, -2896, -816,
        -2360, -816, -2376, -800, -2368, -776, -2408, -736, -2376, -552, -2360, -552, -2352, -232, -2376, -208, -2360, -192,
        -2368, -8, -2320, -8, -2312, -32, -2312, 72, -2336, 64, -2352, 16, -2384, 24, -2368, 72, -3136, 72, -3136, -8, -3120, -8,
        -3112, -48, -3128, -72, -3128, -280, -3088, -256, -3016, -264, -3024, -208, -3024, -144, -2984, -144, -2984, -256, -2888,
        -264, -2896, -192, -2880, -176, -2856, -192, -2856, -168, -2832, -152, -2824, -48, -3032, -40, -3032, -8, -2456, -8,
        -2456, -40, -2496, -40, -2496, -680, -2992, -680, -2992, -424, -3024, -424, -3048, -456, -3128, -448, -3128, -560, -3160,
        -560, -3160, -536, -3184, -536, -3184, -624, -3160, -624, -3160, -592, -3128, -592 };
    // Marks: on the other maps several can be marked, one bit each
    public int Pick = -1, Marks;
    // Half: only the left half, which holds the five spawns the page assumes. Keys: a key name for each spawn, or null
    public bool Half, Ask;
    public string[] Keys;
    public const int Edge = -2745;
    bool Shown(int i) { return !Half || (Core.Take >> i & 1) == 1; }
    public Action Changed;
    // GroupOf: the spawn group of each spawn, -1 = none. Clicked: takes the clicks instead of marking, for the window with the groups
    public int[] GroupOf;
    public Action<int> Clicked;
    public virtual bool Any { get { return Pick >= 0; } }
    public virtual void Set(int i) { Pick = i; }
    bool Lit(int i) { return i == Pick; }

    public MapPanel() {
        DoubleBuffered = true;
        BackColor = Pal.Bg;
        Cursor = Cursors.Hand;
    }

    float K { get { return Half ? Math.Min((Width - 12) / 460f, (Height - 26) / 890f) : Math.Min((Width - 68) / 900f, (Height - 26) / 890f); } }
    PointF W(float x, float y) { return new PointF((Half ? Math.Max(2, (Width - 460 * K) / 2) : 8) + (x + 3200) * K, 7 + (74 - y) * K); }
    public PointF P(int i) { return W(Core.Spawns[i][0], Core.Spawns[i][1]); }

    void Say(Graphics g, string t, float x, float y, Color c, float size, FontStyle st) {
        using (var f = new Font("Segoe UI", size, st))
            Look.DrawText(g, t, f, new Point((int)x, (int)y), c, TextFormatFlags.NoPadding);
    }

    protected override void Draw(PaintEventArgs e) {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var orange = Color.FromArgb(232, 140, 48);
        var pts = Enumerable.Range(0, Floor.Length / 2).Select(i => W(Floor[2 * i], Floor[2 * i + 1])).ToArray();
        if (Half) g.SetClip(new RectangleF(0, 0, W(Edge, 0).X, Height));
        using (var b = new SolidBrush(Color.FromArgb(52, 57, 68))) g.FillPolygon(b, pts);
        g.ResetClip();
        PointF a = W(-3132, -268), z = W(-2990, -436);
        using (var b = new SolidBrush(orange)) g.FillRectangle(b, a.X, a.Y, z.X - a.X, z.Y - a.Y);
        Say(g, "DROP", a.X + 2, (a.Y + z.Y) / 2 - 7, Pal.Bg, 7.5f, FontStyle.Bold);
        using (var pen = new Pen(Color.FromArgb(120, 170, 215), 3))
            foreach (var w in new[] { new[] { -2316, -254 }, new[] { -2316, -654 }, new[] { -3186, -588 } }) {
                if (Half && w[0] > Edge) continue;
                var p = W(w[0], w[1]);
                g.DrawLine(pen, p.X, p.Y - 8, p.X, p.Y + 8);
            }
        PointF q;
        if (!Half) {
            q = W(-2300, -254);
            Say(g, "window", q.X + 4, q.Y - 7, Pal.Dim, 7.5f, FontStyle.Regular);
            q = W(-2300, -654);
            Say(g, "window", q.X + 4, q.Y - 7, Pal.Dim, 7.5f, FontStyle.Regular);
            q = W(-2300, -743);
            Say(g, "Olympia", q.X + 4, q.Y - 4, Pal.Dim, 7.5f, FontStyle.Regular);
            q = W(-2745, -350);
            Say(g, "pit", q.X - 7, q.Y - 7, Pal.Dim, 8f, FontStyle.Regular);
        }
        q = W(-2936, -820);
        Say(g, "M14", q.X - 10, q.Y + 1, Pal.Dim, 7.5f, FontStyle.Regular);
        for (int i = 0; i < 10; i++) {
            if (!Shown(i)) continue;
            var p = P(i);
            double t = Core.Spawns[i][2] * Math.PI / 180;
            using (var pen = new Pen(Lit(i) ? Pal.Tx : Pal.Dim, 2)) {
                pen.EndCap = LineCap.ArrowAnchor;
                g.DrawLine(pen, p.X + (float)Math.Cos(t) * 9, p.Y - (float)Math.Sin(t) * 9, p.X + (float)Math.Cos(t) * 20,
                    p.Y - (float)Math.Sin(t) * 20);
            }
            using (var b = new SolidBrush(Lit(i) ? Pal.On : Color.FromArgb(88, 96, 114)))
                g.FillEllipse(b, p.X - 10, p.Y - 10, 20, 20);
            Look.DrawText(g, (i + 1).ToString(), Font, new Rectangle((int)p.X - 12, (int)p.Y - 10, 25, 20), Pal.Tx,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            if (Keys != null && Keys[i] != null)
                Say(g, Keys[i], p.X + 14, p.Y + (Core.Spawns[i][2] > 180 ? -15 : 1), Ask ? Pal.Guess : Pal.Dim, 8.25f, FontStyle.Bold);
        }
    }

    protected override void Down(MouseEventArgs e) {
        int b = 0;
        double bd = 1e9;
        for (int i = 0; i < 10; i++) {
            if (!Shown(i)) continue;
            var p = P(i);
            double d = (p.X - e.X) * (p.X - e.X) + (p.Y - e.Y) * (p.Y - e.Y);
            if (d < bd) {
                bd = d;
                b = i;
            }
        }
        Pick = b;
        Invalidate();
        if (Changed != null) Changed();
    }
}
