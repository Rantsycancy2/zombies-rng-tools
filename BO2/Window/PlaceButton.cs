// The buttons for the places on Origins.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

// one place of a mark. Left click = it's here, right click = it's not here
public class Place : Sheet {
    // Mark: 1 = here, -1 = not here. P: the chance, Known: it means something. Pick: the answer of the only seed left.
    // Slim: no room for the chance
    public int Item, V, Mark;
    public double P;
    public bool Known, Pick, Slim;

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

    protected override void Draw(PaintEventArgs e) {
        var g = e.Graphics;
        bool lit = Known && Mark == 0, show = lit && !Slim;
        Color good = Pal.Good, ink = Mark < 0 ? Color.FromArgb(120, 127, 140) : Pal.Tx;
        g.Clear(Mark > 0 ? Pal.On : Mark < 0 ? Pal.Bg : lit ? Pick ? good
            : Mix(Pal.Btn, good, Math.Max(0, Math.Min(1, (P - 0.55) / 0.35))) : Pal.Btn);
        int w = Width - (show ? 40 : 8);
        var one = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        // a long name takes a second line if the row is high enough, and what still doesn't fit is cut
        var f = TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.TextBoxControl | TextFormatFlags.EndEllipsis;
        int line = Look.MeasureText(g, "Ag", Font, new Size(200, 100), TextFormatFlags.NoPadding).Height;
        int lines = Math.Min(Math.Max(1, Height / line), (Look.MeasureText(g, Text, Font, new Size(w, 500), f).Height + line / 2) / line);
        if (Slim)
            Look.DrawText(g, Text, Font, ClientRectangle, ink, one | TextFormatFlags.HorizontalCenter);
        else if (lines < 2)
            Look.DrawText(g, Text, Font, new Rectangle(5, 0, w, Height), ink, one);
        else
            Look.DrawText(g, Text, Font, new Rectangle(5, (Height - lines * line) / 2, w, lines * line), ink, f);
        if (Mark < 0)
            using (var p = new Pen(ink)) g.DrawLine(p, 4, Height / 2, Width - 5, Height / 2);
        if (show)
            using (var b = new Font("Segoe UI", 8.5f, P > 0.6 || Pick ? FontStyle.Bold : FontStyle.Regular))
                Look.DrawText(g, Helper.Pc2(P), b, new Rectangle(Width - 38, 0, 34, Height), P > 0.6 || Pick ? Pal.Tx
                    : Pal.Dim, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}
