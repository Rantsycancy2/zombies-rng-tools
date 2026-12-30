// What the timer page draws itself.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

// ---- what the timer page draws itself ----
public class ClockPanel : Panel {
    // Went: when it switched to GO, for the tests
    public string Big = "", Small = "";
    public int Lamps;
    public bool Go;
    public double Went;

    public ClockPanel() {
        DoubleBuffered = true;
        BackColor = Pal.Bg;
    }

    public void Set(string big, string small, int lamps, bool go) {
        if (big == Big && small == Small && lamps == Lamps && go == Go) return;
        Big = big;
        Small = small;
        Lamps = lamps;
        if (go && !Go) Went = Uptime.Now();
        Go = go;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (Go) g.Clear(Pal.Good);
        using (var f = new Font("Segoe UI", Big.Length > 7 ? 42 : 50, FontStyle.Bold))
            TextRenderer.DrawText(g, Big, f, new Rectangle(0, 0, Width, 92), Pal.Tx,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        for (int i = 0; i < 5; i++)
            using (var b = new SolidBrush(i < Lamps ? (Go ? Pal.Tx : Color.FromArgb(240, 160, 70)) : Pal.Btn))
                g.FillEllipse(b, Width / 2 - 14 + (i - 2) * 46, 94, 28, 28);
        using (var f = new Font("Segoe UI", 9f))
            TextRenderer.DrawText(g, Small, f, new Rectangle(0, 126, Width, 22), Go ? Pal.Tx : Pal.Dim,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

// the milliseconds around the target: tall green marks give what you want, the lighter part is the window that is counted
public class StripPanel : Panel {
    public bool[] Hit;
    public int Mark = 999, Within;

    public StripPanel() {
        DoubleBuffered = true;
        BackColor = Pal.Bg;
    }

    public static int Half(int within) { return Math.Max(30, within * 5 / 4); }

    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        if (Hit == null) return;
        int n = Hit.Length, half = n / 2;
        float w = (Width - 8) / (float)n, gap = w > 3 ? 1.5f : 0;
        if (Within > 0) {
            float a = 4 + (half - Within) * w, z = 4 + (half + Within + 1) * w;
            using (var b = new SolidBrush(Pal.Card)) g.FillRectangle(b, a, 0, z - a, 28);
            using (var p = new Pen(Pal.Dim)) {
                g.DrawLine(p, a - 1, 0, a - 1, 30);
                g.DrawLine(p, z, 0, z, 30);
            }
        }
        for (int i = 0; i < n; i++) {
            bool aim = i == half;
            int h = Hit[i] ? 22 : 8;
            using (var b = new SolidBrush(Hit[i] ? (aim ? Color.FromArgb(120, 220, 160) : Pal.Good) : aim ? Pal.Tx : Pal.Line))
                g.FillRectangle(b, 4 + i * w, 26 - h, Math.Max(1, w - gap), h);
        }
        float m = 4 + (half + 0.5f) * w;
        using (var b = new SolidBrush(Pal.Tx))
            g.FillPolygon(b, new[] { new PointF(m, 28), new PointF(m - 4, 34), new PointF(m + 4, 34) });
        if (Math.Abs(Mark) <= half)
            using (var b = new SolidBrush(Color.FromArgb(240, 160, 70)))
                g.FillRectangle(b, m + Mark * w - Math.Max(3, w - 1) / 2, 28, Math.Max(3, w - 1), 6);
    }
}

// two seeds side by side
public class TwinPanel : Panel {
    public int Step = 19, Side = 74;
    public string HeadA = "", HeadB = "";
    public string[] Names = { }, A, B;

    public TwinPanel() {
        DoubleBuffered = true;
        BackColor = Pal.Card;
    }

    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        var ff = TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        using (var f = new Font("Segoe UI", 9f))
            using (var h = new Font("Segoe UI", 9f, FontStyle.Bold)) {
                TextRenderer.DrawText(g, HeadA, h, new Rectangle(Side, 0, 222 - Side, 18), Pal.Tx, ff);
                TextRenderer.DrawText(g, HeadB, h, new Rectangle(226, 0, 148, 18), Pal.Tx, ff);
                for (int i = 0; i < Names.Length; i++) {
                    int y = 21 + Step * i;
                    TextRenderer.DrawText(g, Names[i], f, new Rectangle(0, y, Side, 18), Pal.Dim, ff);
                    foreach (var c in new[] { A, B })
                        if (c != null)
                            TextRenderer.DrawText(g, c[i], f,
                                new Rectangle(c == A ? Side : 226, y, c == A ? 222 - Side : 148, 18), c[i] == "power floor"
                                ? Color.FromArgb(240, 160, 70) : Pal.Tx, ff);
                }
            }
    }
}
