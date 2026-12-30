// The map with the places of one part, and the "This seed" list.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

// where the places of one part are: the ground around them, landmarks with their names, and a number for each place
public class PartMap : Panel {
    readonly MapDef m = MapDef.Cur;
    public Item It;
    public int Mask, Ring, Can;
    public Action<int> Chosen;

    public PartMap() {
        DoubleBuffered = true;
        BackColor = Pal.Bg;
        Cursor = Cursors.Hand;
    }

    float k, x0, y1;

    void Fit() {
        var p = It.At.Where((q, i) => (Can >> i & 1) == 1).ToArray();
        float a = p.Min(q => q[0]), z = p.Max(q => q[0]), b = p.Min(q => q[1]), t = p.Max(q => q[1]),
            mx = Math.Max(420, (z - a) * 0.12f), my = Math.Max(420, (t - b) * 0.12f);
        k = Math.Min(Width / (z - a + 2 * mx), Height / (t - b + 2 * my));
        x0 = (a + z) / 2 - Width / k / 2;
        y1 = (b + t) / 2 + Height / k / 2;
    }

    PointF P(float x, float y) { return new PointF((x - x0) * k, (y1 - y) * k); }

    protected override void OnPaint(PaintEventArgs e) {
        if (It == null || It.At == null) return;
        Fit();
        var g = e.Graphics;
        float c = Math.Max(1.5f, 64 * k + 0.7f);
        using (var floor = new SolidBrush(Color.FromArgb(52, 57, 68)))
            for (int y = 0; y < m.FH; y++)
                for (int x = 0; x < m.FW; x++) {
                    if (!m.Floor2(x, y)) continue;
                    var p = P(m.FX + x * 64, m.FY + y * 64 + 64);
                    if (p.X > -c && p.Y > -c && p.X < Width && p.Y < Height) g.FillRectangle(floor, p.X, p.Y, c, c);
                }
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var used = It.At.Select(q => {
            var p = P(q[0], q[1]);
            return new RectangleF(p.X - 11, p.Y - 11, 22, 22);
        }).ToList();
        using (var f = new Font("Segoe UI", 7.5f))
            using (var num = new Font("Segoe UI", 8.5f, FontStyle.Bold)) {
                foreach (var l in m.Marks) {
                    var p = P(l.Value[0], l.Value[1]);
                    if (p.X < 0 || p.Y < 0 || p.X > Width || p.Y > Height) continue;
                    g.FillRectangle(Brushes.Gray, p.X - 2, p.Y - 2, 4, 4);
                    var z = TextRenderer.MeasureText(l.Key, f, Size.Empty, TextFormatFlags.NoPadding);
                    foreach (var at in new[] { new PointF(p.X + 5, p.Y - 7), new PointF(p.X - z.Width - 5, p.Y - 7),
                        new PointF(p.X - z.Width / 2, p.Y + 4), new PointF(p.X - z.Width / 2, p.Y - 16) }) {
                        var r = new RectangleF(at, z);
                        if (r.X < 0 || r.Y < 0 || r.Right > Width || r.Bottom > Height || used.Any(u => u.IntersectsWith(r)))
                            continue;
                        used.Add(r);
                        TextRenderer.DrawText(g, l.Key, f, Point.Round(at), Pal.Dim, TextFormatFlags.NoPadding);
                        break;
                    }
                }
                for (int i = It.At.Length - 1; i >= 0; i--) {
                    if ((Can >> i & 1) == 0) continue;
                    var p = P(It.At[i][0], It.At[i][1]);
                    using (var b = new SolidBrush((Mask >> i & 1) == 1 ? Pal.On : Color.FromArgb(150, 104, 40)))
                        g.FillEllipse(b, p.X - 10, p.Y - 10, 20, 20);
                    if ((Ring >> i & 1) == 1)
                        using (var n = new Pen(Pal.Guess, 3)) g.DrawEllipse(n, p.X - 11, p.Y - 11, 22, 22);
                    TextRenderer.DrawText(g, "" + (i + 1), num,
                        new Rectangle((int)Math.Round(p.X) - 12, (int)Math.Round(p.Y) - 10, 25, 20), Pal.Tx,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
                TextRenderer.DrawText(g, "north is up", f, new Point(4, Height - 15), Pal.Dim, TextFormatFlags.NoPadding);
            }
    }

    protected override void OnMouseDown(MouseEventArgs e) {
        if (It == null || It.At == null) return;
        Fit();
        int b = -1;
        double bd = 24 * 24;
        for (int i = 0; i < It.At.Length; i++) {
            if ((Can >> i & 1) == 0) continue;
            var p = P(It.At[i][0], It.At[i][1]);
            double d = (p.X - e.X) * (p.X - e.X) + (p.Y - e.Y) * (p.Y - e.Y);
            if (d < bd) {
                bd = d;
                b = i;
            }
        }
        if (b >= 0 && Chosen != null) Chosen(b);
    }
}

// the lines of "This seed"; a click opens the place on the map
public class ListPanel : Panel {
    public class Line {
        public string A, B;
        public Color C;
        public int Item = -1;
        public bool Gap;
    }

    public List<Line> Lines = new List<Line>();
    public Action<int> Open;

    public ListPanel() {
        DoubleBuffered = true;
        BackColor = Pal.Card;
    }

    float H { get { return Math.Min(20f, Height / (Lines.Count(x => !x.Gap) + 0.35f * Lines.Count(x => x.Gap) + 0.01f)); } }

    protected override void OnPaint(PaintEventArgs e) {
        float y = 0, h = H;
        using (var f = new Font("Segoe UI", 9f))
            foreach (var l in Lines) {
                if (l.Gap) {
                    y += 0.35f * h;
                    continue;
                }
                var ff = TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter;
                TextRenderer.DrawText(e.Graphics, l.A, f, new Rectangle(0, (int)y, 94, (int)h), Pal.Dim, ff);
                using (var s = new Font("Segoe UI", TextRenderer.MeasureText(l.B, f, Size.Empty, ff).Width > Width - 97 ? 8f
                    : 9f))
                    TextRenderer.DrawText(e.Graphics, l.B, s, new Rectangle(96, (int)y, Width - 96, (int)h), l.C, ff);
                y += h;
            }
    }

    int Hit(int at) {
        float y = 0;
        foreach (var l in Lines) {
            y += l.Gap ? 0.35f * H : H;
            if (at < y) return l.Gap ? -1 : l.Item;
        }
        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e) { Cursor = Hit(e.Y) >= 0 ? Cursors.Hand : Cursors.Default; }

    protected override void OnMouseDown(MouseEventArgs e) {
        int i = Hit(e.Y);
        if (i >= 0 && Open != null) Open(i);
    }
}
