// The little spawn map of Origins, Mob of the Dead and TranZit.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

// the start area from above, north up. Several spawns can be marked, one bit each
public class SpawnMap : MapPanel {
    readonly MapDef m = MapDef.Cur;
    public int Expect = -1;
    public override bool Any { get { return Marks != 0; } }

    public override void Set(int i) {
        Marks = i < 0 ? 0 : 1 << i;
        Pick = i;
        Invalidate();
    }

    float K {
        get {
            return Math.Min((Width - 8f - 8 * m.Panes.Count) / m.Panes.Sum(p => p.Value[2] - p.Value[0]),
                (Height - Top2 - 6f) / m.Panes.Max(p => p.Value[3] - p.Value[1]));
        }
    }

    int Top2 { get { return m.Panes[0].Key == "" ? 6 : 22; } }

    RectangleF Box(int k) {
        float w = m.Panes.Sum(p => p.Value[2] - p.Value[0]) * K, gap = (Width - w) / (m.Panes.Count + 1), x = gap;
        for (int i = 0; i < k; i++) x += (m.Panes[i].Value[2] - m.Panes[i].Value[0]) * K + gap;
        var q = m.Panes[k].Value;
        return new RectangleF(x, Top2, (q[2] - q[0]) * K, (q[3] - q[1]) * K);
    }

    int PaneOf(int i) {
        for (int k = 0; k < m.Panes.Count; k++) {
            var q = m.Panes[k].Value;
            if (m.Spawns[i][0] >= q[0] && m.Spawns[i][0] <= q[2]) return k;
        }
        return 0;
    }

    PointF At(int k, float x, float y) {
        var b = Box(k);
        var q = m.Panes[k].Value;
        return new PointF(b.X + (x - q[0]) * K, b.Y + (q[3] - y) * K);
    }

    PointF At(int i) { return At(PaneOf(i), m.Spawns[i][0], m.Spawns[i][1]); }
    public int Assumed;

    float R {
        get {
            double d = 1e9;
            for (int i = 0; i < m.Spawns.Length; i++)
                for (int j = 0; j < i; j++) {
                    var a = At(i);
                    var b = At(j);
                    d = Math.Min(d, Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)));
                }
            return (float)Math.Max(6, Math.Min(10, d / 2));
        }
    }

    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float r = R, c = 64 * K;
        using (var small = new Font("Segoe UI", 7.5f))
            using (var num = new Font("Segoe UI", r < 8 ? 7f : 8.5f))
                using (var floor = new SolidBrush(Color.FromArgb(52, 57, 68))) {
                    for (int k = 0; k < m.Panes.Count; k++) {
                        var b = Box(k);
                        var q = m.Panes[k].Value;
                        g.SetClip(b);
                        for (int y = (int)Math.Floor(q[1] / 64.0); y <= q[3] / 64; y++)
                            for (int x = (int)Math.Floor(q[0] / 64.0); x <= q[2] / 64; x++)
                                if (m.Floor2(x - m.FX / 64, y - m.FY / 64)) {
                                    var p = At(k, x * 64, y * 64 + 64);
                                    g.FillRectangle(floor, p.X, p.Y, c + 1, c + 1);
                                }
                        foreach (var l in m.Marks)
                            if (l.Value[0] > q[0] && l.Value[0] < q[2] && l.Value[1] > q[1] && l.Value[1] < q[3]) {
                                var p = At(k, l.Value[0], l.Value[1]);
                                g.FillRectangle(Brushes.Gray, p.X - 2, p.Y - 2, 4, 4);
                                int w = TextRenderer.MeasureText(l.Key, small).Width;
                                TextRenderer.DrawText(g, l.Key, small,
                                    new Point((int)Math.Max(b.X, Math.Min(b.Right - w, p.X - w / 2)),
                                    (int)(p.Y + (p.Y > b.Bottom - 18 ? -16 : 2))), Pal.Dim);
                            }
                        g.ResetClip();
                        using (var pen = new Pen(Pal.Line)) g.DrawRectangle(pen, b.X, b.Y, b.Width, b.Height);
                        if (m.Panes[k].Key != "")
                            TextRenderer.DrawText(g, m.Panes[k].Key + (Fixed ? "" : "  (mark all)"), small,
                                new Rectangle((int)b.X - 20, 4, (int)b.Width + 40, 16), Pal.Tx, TextFormatFlags.HorizontalCenter);
                    }
                    for (int i = 0; i < m.Spawns.Length; i++) {
                        var p = At(i);
                        bool on = (Marks >> i & 1) == 1;
                        double t = m.Spawns[i][2] * Math.PI / 180;
                        using (var pen = new Pen(on ? Pal.Tx : Color.FromArgb(255, 192, 77), 2)) {
                            pen.EndCap = LineCap.ArrowAnchor;
                            g.DrawLine(pen, p.X + (float)Math.Cos(t) * (r - 1), p.Y - (float)Math.Sin(t) * (r - 1), p.X
                                + (float)Math.Cos(t) * (r + 8), p.Y - (float)Math.Sin(t) * (r + 8));
                        }
                    }
                    for (int i = 0; i < m.Spawns.Length; i++) {
                        var p = At(i);
                        bool on = (Marks >> i & 1) == 1;
                        using (var b = new SolidBrush(on ? Pal.On : Color.FromArgb(88, 96, 114)))
                            g.FillEllipse(b, p.X - r, p.Y - r, 2 * r, 2 * r);
                        if (!on && (Assumed >> i & 1) == 1 && i != Expect)
                            using (var n = new Pen(Pal.Guess, 1.5f) { DashStyle = DashStyle.Dot })
                                g.DrawEllipse(n, p.X - r - 1, p.Y - r - 1, 2 * r + 2, 2 * r + 2);
                        if (i == Expect)
                            using (var n = new Pen(Pal.Guess, 3))
                                g.DrawEllipse(n, p.X - r - 1, p.Y - r - 1, 2 * r + 2, 2 * r + 2);
                        TextRenderer.DrawText(g, (i + 1).ToString(), num,
                            new Rectangle((int)Math.Round(p.X) - 14, (int)Math.Round(p.Y) - 9, 29, 18), Pal.Tx,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }
                }
    }

    protected override void OnMouseDown(MouseEventArgs e) {
        if (Fixed) return;
        int hit = -1;
        double bd = 22 * 22;
        for (int i = 0; i < m.Spawns.Length; i++) {
            var p = At(i);
            double d = (p.X - e.X) * (p.X - e.X) + (p.Y - e.Y) * (p.Y - e.Y);
            if (d < bd) {
                bd = d;
                hit = i;
            }
        }
        if (hit >= 0)
            Marks ^= 1 << hit;
        else {
            if (e.Y > 20 || m.Panes[0].Key == "") return;
            int k = Enumerable.Range(0, m.Panes.Count).OrderBy(x => Math.Abs(Box(x).X + Box(x).Width / 2 - e.X)).First(),
                all = Enumerable.Range(0, m.Spawns.Length).Where(i => PaneOf(i) == k).Sum(i => 1 << i);
            Marks = Marks == all ? 0 : all;
        }
        Pick = -1;
        for (int i = 0; i < m.Spawns.Length; i++)
            if (Marks == 1 << i) Pick = i;
        Invalidate();
        if (Changed != null) Changed();
    }
}
