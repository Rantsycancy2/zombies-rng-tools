// The spawn and part map of Die Rise, and its tower order.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

// ---- the Die Rise window ----
public class RiseMap : MapPanel {
    // the start room as the web version draws it (its maps.js), doors at the top: a point of the game sits at ((x - y) / sqrt 2,
    // -(x + y) / sqrt 2)
    const string Floor =
        "M-378 -2097L-255 -2215L-120 -2310L320 -2310L455 -2262L520 -2195L500 -2150L512 -2062L488 -2035L492 -1985L464 -1962L470 -1935L420 -1945L385 -1912L340 -1902L312 -1862L318 -1828L284 -1800L290 -1752L250 -1728L255 -1700L205 -1668L60 -1668L5 -1687z",
        Gap = "M-71 -1782L-28 -1739M-332 -2142L-290 -2181",
        Thing =
        "M112 -1797L139 -1770L219 -1830L278 -1906L261 -1934L195 -1896L146 -1848zM148 -1922L175 -1948L203 -1922L175 -1894zM79 -1857L115 -1872L132 -1839L96 -1822zM241 -2184L275 -2189L299 -2173L286 -2134L258 -2150z M18 -2253h28v36h-28zM168 -2253h28v36h-28z",
        Stairs =
        "M-184 -2094L-74 -2185L31 -2189L168 -2187L282 -2183L383 -2087L462 -2162L335 -2298L175 -2298L175 -2335L25 -2335L25 -2298L-128 -2298L-262 -2168z",
        Tread =
        "M-173 -2103L-249 -2181M-162 -2112L-235 -2194M-151 -2121L-222 -2207M-140 -2130L-208 -2220M-129 -2140L-195 -2233M-118 -2149L-182 -2246M-107 -2158L-168 -2259M-96 -2167L-155 -2272M-85 -2176L-141 -2285M-59 -2186L-106 -2298M-44 -2186L-84 -2298M-29 -2187L-62 -2298M-14 -2187L-41 -2298M1 -2188L-19 -2298M16 -2188L3 -2298M373 -2097L449 -2176M363 -2106L437 -2189M353 -2116L424 -2203M343 -2125L411 -2216M332 -2135L398 -2230M322 -2145L386 -2244M312 -2154L373 -2257M302 -2164L360 -2271M292 -2173L348 -2284M266 -2184L312 -2298M249 -2184L289 -2298M233 -2185L266 -2298M217 -2185L244 -2298M201 -2186L221 -2298M184 -2186L198 -2298",
        Rail = "M-184 -2094L-74 -2185L31 -2189L168 -2187L282 -2183L383 -2087", Arrow = "M29 -11L58 0L29 11L35 0z";
    const int Cut = 203;   // the desk and the like go under the stairs, the lions over them

    // the whole spawn floor you can stand on, one bit per square
    const string All =
        "64 74 00000000000000000000000000000000000000000000000070020000000000007807c000000000007807fc0c000000007f8ffe1e000000007fc7ffff000000007fcfffff800000007e0007ffc00000007e0007ffc00000007e0007ffc00000007e000ffe600000007e001ffe60000000fe001ffe60000000ff003ffe70000000ff203ffe70000000fff3fffc70000000fff3fff878000000fff3fff860000000fffbfff0000000007ff9fff0000000207ff9fff0000000f07ff9fff0000000fc3ff9fff8000000fc3ffdfff8000000fc3ffcfffc000000fc7ffcfff8000000fc7ffffef0000000fc7fffff30000000fc7fffff000ffff8f87fffff800ffffcf87fffffc003fffffc7fffffc001fffffe7ffffc4000ffffff7ffff80000ffffff7ffff01001ffffff7c00000800ffffff7ffc0008007fffff1ff80008007effff0fe0001e003c7ffe07c0007f80000000010000ffe0000000000001ffe0000000000003ffe0000000000007ffe0000000000007ffe0000000000007ffa0000000000007ff80000000000005ffe0000000000005ffe0000000000000ffe00000000000007fe00000000000043fe00000000000067fe0000000000007ff00000000000007ff80000000000007ffe0000000000007ffe0000000000007ffe0000000000007ffe0000000000007ffe0000000000007ffe000000000000fffe000000000001fffe000000000003ffffffffc0000007fffffffff0000007fffffffff8000007fffffffff8000007fffffffff8000007ffffffffc0000003ffffffffc00000000f000000000000000f000000000";

    // several spawns can be marked, one bit each; Pick is the spawn if there is exactly one mark
    public string Hint = "click every\nspot it\ncould be";
    public override bool Any { get { return Marks != 0; } }

    public override void Set(int i) {
        Marks = i < 0 ? 0 : 1 << i;
        Pick = i;
        Invalidate();
    }

    void Toggle(int i) {
        Marks ^= 1 << i;
        Pick = -1;
        for (int k = 0; k < 19; k++)
            if (Marks == 1 << k) Pick = k;
        Invalidate();
    }

    // Expect: the spawn the tool expects, drawn as a ring
    public bool ShowParts;
    public int[] Parts;
    public int Expect = -1;
    Bitmap all;
    readonly Color orange = Color.FromArgb(232, 140, 48), yellow = Color.FromArgb(240, 208, 88);

    static Bitmap Cells(string s) {
        var q = s.Split(' ');
        int w = int.Parse(q[0]), h = int.Parse(q[1]);
        var b = new Bitmap(w + 2, h + 2);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) {
                int i = y * w + x;
                if ((Convert.ToInt32(q[2].Substring(i / 4, 1), 16) >> (3 - i % 4) & 1) == 1)
                    b.SetPixel(x + 1, h - y, Color.FromArgb(52, 57, 68));
            }
        return b;
    }

    // the turned room map is 742 by 742, from (1146, -1802)
    float K { get { return (Height - 10) / 1184f; } }
    float RK { get { return Math.Min(Width, Height) / 742f; } }

    // the web version draws the lift wall from (-378, -2097) to (5, -1687); turned by this much it stands upright at the left
    // border
    static readonly double Tilt = Math.PI / 2 - Math.Atan2(410, 383);
    static readonly float TC = (float)Math.Cos(Tilt), TS = (float)Math.Sin(Tilt), Turn = (float)(Tilt * 180 / Math.PI);

    PointF W(float x, float y) {
        if (ShowParts) return new PointF(6 + (x - 1236) * K, 5 + (2188 - y) * K);
        return Room((float)Math.Floor((x - y) * Math.Sqrt(0.5) + 0.5), -(float)Math.Floor((x + y) * Math.Sqrt(0.5) + 0.5));
    }

    PointF Room(float a, float b) { return Place(a * TC - b * TS, a * TS + b * TC); }

    PointF Place(float x, float y) {
        return new PointF((Width - 742 * RK) / 2 + (x - 1146) * RK, (Height - 742 * RK) / 2 + (y + 1802) * RK);
    }

    // the few SVG commands the map uses
    static GraphicsPath Svg(string d) {
        var g = new GraphicsPath();
        var t = System.Text.RegularExpressions.Regex.Matches(d, "[MLhvz]|-?[0-9]+").Cast<System.Text.RegularExpressions.Match>()
            .Select(m => m.Value).ToArray();
        PointF at = new PointF();
        for (int i = 0; i < t.Length; ) {
            string c = t[i++];
            if (c == "z") {
                g.CloseFigure();
                continue;
            }
            float v = int.Parse(t[i++]);
            PointF to = c == "h" ? new PointF(at.X + v, at.Y) : c == "v" ? new PointF(at.X, at.Y + v)
                : new PointF(v, int.Parse(t[i++]));
            if (c == "M")
                g.StartFigure();
            else
                g.AddLine(at, to);
            at = to;
        }
        return g;
    }

    static void Shape(Graphics g, string d, Color fill, Color line, float width) {
        using (var p = Svg(d)) {
            if (fill != Color.Empty)
                using (var b = new SolidBrush(fill)) g.FillPath(b, p);
            if (width > 0)
                using (var n = new Pen(line, width) { LineJoin = LineJoin.Round, StartCap = d == Rail ? LineCap.Round
                    : LineCap.Flat, EndCap = d == Rail ? LineCap.Round : LineCap.Flat })
                    g.DrawPath(n, p);
        }
    }

    void Mid(Graphics g, string t, float x, float y) {
        using (var f = new Font("Segoe UI", 8.5f)) {
            var z = TextRenderer.MeasureText(g, t, f, Size.Empty, TextFormatFlags.NoPadding);
            var p = Place(x, y);
            TextRenderer.DrawText(g, t, f, new Point((int)Math.Round(p.X - z.Width / 2f), (int)Math.Round(p.Y - z.Height / 2f)),
                Pal.Tx, TextFormatFlags.NoPadding);
        }
    }

    void PaintRoom(Graphics g) {
        Color gold = Color.FromArgb(201, 167, 90), floor = Color.FromArgb(52, 57, 68), arrow = Color.FromArgb(255, 192, 77);
        var o = Room(0, 0);
        var was = g.Save();
        g.TranslateTransform(o.X, o.Y);
        g.ScaleTransform(RK, RK);
        g.RotateTransform(Turn);
        Shape(g, Floor, floor, Pal.Dim, 6);
        Shape(g, Gap, Color.Empty, gold, 14);
        Shape(g, Thing.Substring(0, Cut), Color.FromArgb(109, 88, 66), Color.Empty, 0);
        Shape(g, Stairs, Color.FromArgb(72, 79, 94), Pal.Dim, 3);
        Shape(g, Tread, Color.Empty, Color.FromArgb(150, Pal.Dim), 2);
        Shape(g, Rail, Color.Empty, gold, 9);
        Shape(g, Thing.Substring(Cut), Color.FromArgb(109, 88, 66), Color.Empty, 0);
        g.Restore(was);
        // in the turned map's own units
        Mid(g, "Doors", 1611, -1640);
        Mid(g, "Balcony", 1620, -1601);
        Mid(g, "Lions", 1598, -1560);
        Mid(g, "Olympia", 1718, -1457);
        Mid(g, "Desk", 1410, -1219);
        Mid(g, "Lift", 1201, -1317);
        Say(g, Hint, new PointF(Width - 58, 32), 0, 0, Pal.Dim, false);
        for (int i = 0; i < 19; i++) {
            var p = W(Rise.Spawns[i][0], Rise.Spawns[i][1]);
            Dot(g, p, 29 * RK, (Marks >> i & 1) == 1 ? Pal.On : Color.FromArgb(88, 96, 114), true);
            TextRenderer.DrawText(g, (i + 1).ToString(), Font,
                new Rectangle((int)Math.Round(p.X) - 12, (int)Math.Round(p.Y) - 10, 25, 20), Pal.Tx,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        if (Expect >= 0) {
            var p = W(Rise.Spawns[Expect][0], Rise.Spawns[Expect][1]);
            float r = 29 * RK + 2;
            using (var n = new Pen(Pal.Guess, 3)) g.DrawEllipse(n, p.X - r, p.Y - r, 2 * r, 2 * r);
        }
        // which way you face, over the numbers so that a neighbouring spawn can't hide it
        for (int i = 0; i < 19; i++) {
            var p = W(Rise.Spawns[i][0], Rise.Spawns[i][1]);
            was = g.Save();
            g.TranslateTransform(p.X, p.Y);
            g.RotateTransform(-Rise.Spawns[i][2] - 45 + Turn);
            g.ScaleTransform(RK, RK);
            Shape(g, Arrow, Color.Empty, floor, 3);
            Shape(g, Arrow, (Marks >> i & 1) == 1 ? Pal.Tx : i == Expect ? Pal.Guess : arrow, Color.Empty, 0);
            g.Restore(was);
        }
    }

    void Say(Graphics g, string t, PointF p, float dx, float dy, Color c, bool bold) {
        using (var f = new Font("Segoe UI", 7.5f, bold ? FontStyle.Bold : FontStyle.Regular))
            TextRenderer.DrawText(g, t, f, new Point((int)(p.X + dx), (int)(p.Y + dy)), c, TextFormatFlags.NoPadding);
    }

    void Dot(Graphics g, PointF p, float r, Color c, bool full) {
        if (full)
            using (var b = new SolidBrush(c)) g.FillEllipse(b, p.X - r, p.Y - r, 2 * r, 2 * r);
        else
            using (var n = new Pen(c, 1.5f)) g.DrawEllipse(n, p.X - r, p.Y - r, 2 * r, 2 * r);
    }

    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        if (!ShowParts) {
            PaintRoom(g);
            return;
        }
        if (all == null) all = Cells(All);
        var im = all;
        float c = 16 * K;
        var o = W(1236, 2188);
        g.DrawImage(im, new RectangleF(o.X - c, o.Y - c, im.Width * c, im.Height * c),
            new RectangleF(-0.5f, -0.5f, im.Width, im.Height), GraphicsUnit.Pixel);
        var d = W(1708, 1564);
        using (var b = new SolidBrush(orange)) g.FillRectangle(b, d.X - 7, d.Y - 3, 14, 6);
        Say(g, "start door", d, 10, -7, orange, false);
        Say(g, "Olympia", W(1745, 1412), 3, -7, Pal.Dim, false);
        Say(g, "M14", W(2096, 1662), 2, -14, Pal.Dim, false);
        Say(g, "escalator", W(2174, 1486), -22, 14, Pal.Dim, false);
        Say(g, "spawns", W(1400, 1400), -8, -6, Pal.Dim, false);
        for (int i = 0; i < 4; i++)
            for (int s = 0; s < 2; s++) {
                var p = W(Rise.SpotXY[2 * i + s][0], Rise.SpotXY[2 * i + s][1]);
                bool here = Parts != null && Parts[i] == s;
                if (here || Parts == null) {
                    Dot(g, p, 5, yellow, here);
                    Say(g, Rise.PartNames[i], p, 8, -7, here ? yellow : Pal.Dim, here);
                } else Dot(g, p, 4, Pal.Line, false);
            }
    }

    protected override void OnMouseDown(MouseEventArgs e) {
        if (ShowParts || Fixed) return;
        int b = 0;
        double bd = 1e9;
        for (int i = 0; i < 19; i++) {
            var p = W(Rise.Spawns[i][0], Rise.Spawns[i][1]);
            double d = (p.X - e.X) * (p.X - e.X) + (p.Y - e.Y) * (p.Y - e.Y);
            if (d < bd) {
                bd = d;
                b = i;
            }
        }
        if (bd > 26 * 26) return;
        Toggle(b);
        if (Changed != null) Changed();
    }
}

public class TowerPanel : Panel {
    public string[] Order;
    static readonly float[][] Leg = { new[]{ -16f, 64f }, new[]{ 17f, -63f }, new[]{ 64f, 18f }, new[]{ -63f, -17f } };

    public TowerPanel() {
        DoubleBuffered = true;
        BackColor = Pal.Bg;
    }

    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float x0 = 66, y0 = 58;
        using (var pen = new Pen(Pal.Line, 2))
            foreach (var l in Leg) g.DrawLine(pen, x0, y0, x0 + l[0] * 0.62f, y0 - l[1] * 0.62f);
        for (int i = 0; i < 4; i++) {
            float x = x0 + Leg[i][0] * 0.62f, y = y0 - Leg[i][1] * 0.62f;
            int n = Order == null ? -1 : Array.IndexOf(Order, Rise.Legs[i]);
            using (var b = new SolidBrush(n == 0 ? Pal.On : Color.FromArgb(88, 96, 114)))
                g.FillEllipse(b, x - 13, y - 13, 26, 26);
            using (var f = new Font("Segoe UI", 11, FontStyle.Bold))
                TextRenderer.DrawText(g, n < 0 ? Rise.Legs[i].Substring(0, 1) : (n + 1).ToString(), f,
                    new Rectangle((int)x - 14, (int)y - 13, 29, 26), Pal.Tx,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
        using (var f = new Font("Segoe UI", 7.5f))
            TextRenderer.DrawText(g, "Semtex\nwall", f, new Point(100, 86), Pal.Dim, TextFormatFlags.NoPadding);
    }
}
