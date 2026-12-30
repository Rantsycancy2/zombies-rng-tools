// The Origins board: a map with every place that can be marked.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

// ---- the pages of the newer maps: Origins with a board of all places and marking keys, Mob of the Dead and TranZit with a few
// large answers ----
// one place on the board. Left click = it's here, right click = it's not here
public class Place : Control {
    // Mark: 1 = here, -1 = not here. P: the chance, Known: it means something. Pick: the answer of the only seed left. Soft: less
    // certain, orange instead of green. Slim: no room for the chance
    public int Item, V, Mark;
    public double P;
    public bool Known, Pick, Soft, Slim;

    public Place() {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        SetStyle(ControlStyles.StandardDoubleClick, false);
        Cursor = Cursors.Hand;
        Font = new Font("Segoe UI", 8.25f);
    }

    static Color Mix(Color a, Color b, double t) {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    public string Seen { get { return Mark > 0 ? "here" : Mark < 0 ? "not here" : Pick ? "pick" : ""; } }

    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        bool lit = Known && Mark == 0, show = lit && !Slim;
        Color good = Soft ? Pal.Warn : Pal.Good, ink = Mark < 0 ? Color.FromArgb(120, 127, 140) : Pal.Tx;
        g.Clear(Mark > 0 ? Pal.On : Mark < 0 ? Pal.Bg : lit ? Pick ? good
            : Mix(Pal.Btn, good, Math.Max(0, Math.Min(1, (P - 0.55) / 0.35))) : Pal.Btn);
        int w = Width - (show ? 40 : 8);
        var f = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding;
        var z = TextRenderer.MeasureText(g, Text, Font, new Size(w, 100), f);
        int top = Math.Max(0, (Height - z.Height) / 2);
        if (Slim)
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, ink,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        else
            TextRenderer.DrawText(g, Text, Font, new Rectangle(5, top, w, Height - top), ink, f);
        if (Mark < 0)
            using (var p = new Pen(ink)) g.DrawLine(p, 4, Height / 2, Width - 5, Height / 2);
        if (show)
            using (var b = new Font("Segoe UI", 8.5f, P > 0.6 || Pick ? FontStyle.Bold : FontStyle.Regular))
                TextRenderer.DrawText(g, Helper.Pc2(P), b, new Rectangle(Width - 38, 0, 34, Height), P > 0.6 || Pick ? Pal.Tx
                    : Pal.Dim, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

// all of Origins from above: rings are possible places, green dots the likeliest ones, blue dots what you marked
public class BoardMap : Panel {
    readonly MapDef m = MapDef.Cur;
    public Func<int, int> Sure, Best, Open;
    Bitmap ground;

    public BoardMap() {
        DoubleBuffered = true;
        BackColor = Pal.Bg;
    }

    float X0 { get { return -3250; } }
    float K { get { return Math.Min(Width / 7300f, Height / 9900f); } }
    PointF W(float x, float y) { return new PointF(Width / 2f + (x - 280) * K, Height / 2f - (y - 850) * K); }

    protected override void Dispose(bool all) {
        if (ground != null) ground.Dispose();
        ground = null;
        base.Dispose(all);
    }

    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        if (ground == null || ground.Width != Width || ground.Height != Height) {
            ground = new Bitmap(Width, Height);
            using (var q = Graphics.FromImage(ground))
                using (var b = new SolidBrush(Color.FromArgb(44, 48, 57)))
                    for (int y = 0; y < m.FH; y++)
                        for (int x = 0; x < m.FW; x++)
                            if (m.Floor2(x, y)) {
                                var p = W(m.FX + 64 * x, m.FY + 64 * y + 64);
                                q.FillRectangle(b, p.X, p.Y, 64 * K + 0.8f, 64 * K + 0.8f);
                            }
        }
        g.DrawImageUnscaled(ground, 0, 0);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var taken = new List<RectangleF>();
        using (var f = new Font("Segoe UI", 8f))
            using (var small = new Font("Segoe UI", 7.5f)) {
                foreach (var l in m.Marks.Where(l => l.Key.StartsWith("Gen "))) {
                    var p = W(l.Value[0], l.Value[1]);
                    using (var b = new SolidBrush(Pal.Line)) g.FillEllipse(b, p.X - 8, p.Y - 8, 16, 16);
                    TextRenderer.DrawText(g, l.Key.Substring(4), f, new Rectangle((int)p.X - 9, (int)p.Y - 8, 19, 16), Pal.Tx,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    taken.Add(new RectangleF(p.X - 8, p.Y - 8, 16, 16));
                }
                var dots = new List<Tuple<PointF, string, bool>>();
                for (int i = 0; i < m.Items.Count; i++) {
                    var it = m.Items[i];
                    if (it.At == null || !it.Has('m')) continue;
                    int sure = Sure(i), best = sure >= 0 ? -1 : Best(i), open = Open(i);
                    for (int v = 0; v < it.At.Length; v++) {
                        var p = W(it.At[v][0], it.At[v][1]);
                        if (v == sure || v == best)
                            dots.Add(Tuple.Create(p, it.Label.Replace("Lightning record", "Lightning rec."), v == sure));
                        else if (sure < 0 && (open >> v & 1) == 1)
                            using (var n = new Pen(Pal.Line, 1.5f)) g.DrawEllipse(n, p.X - 3, p.Y - 3, 6, 6);
                    }
                }
                foreach (var d in dots) {
                    using (var b = new SolidBrush(d.Item3 ? Pal.On : Color.FromArgb(94, 200, 150)))
                        g.FillEllipse(b, d.Item1.X - 4, d.Item1.Y - 4, 8, 8);
                    taken.Add(new RectangleF(d.Item1.X - 4, d.Item1.Y - 4, 8, 8));
                }
                foreach (var d in dots) {
                    var z = TextRenderer.MeasureText(g, d.Item2, small, Size.Empty, TextFormatFlags.NoPadding);
                    foreach (var o in new[] { new PointF(6, -z.Height / 2f), new PointF(-6 - z.Width, -z.Height / 2f),
                        new PointF(-z.Width / 2f, 5), new PointF(-z.Width / 2f, -5 - z.Height), new PointF(5, 3),
                        new PointF(5, -3 - z.Height), new PointF(-5 - z.Width, 3), new PointF(-5 - z.Width, -3 - z.Height),
                        new PointF(8, 13), new PointF(-8 - z.Width, 13), new PointF(8, -13 - z.Height),
                        new PointF(-8 - z.Width, -13 - z.Height) }) {
                        var at = new RectangleF(d.Item1.X + o.X, d.Item1.Y + o.Y, z.Width, z.Height);
                        if (at.X < 0 || at.Right > Width || at.Y < 0 || at.Bottom > Height
                            || taken.Any(q => q.IntersectsWith(at)))
                            continue;
                        taken.Add(at);
                        TextRenderer.DrawText(g, d.Item2, small, new Point((int)at.X, (int)at.Y), Pal.Tx,
                            TextFormatFlags.NoPadding);
                        break;
                    }
                }
            }
    }
}
