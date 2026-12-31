// One large answer on the Mob of the Dead and TranZit pages.

using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

// one large answer
public class Tile : Sheet {
    // Small: a few words after each large line. Alt: what else it could be
    public string Head = "", Mild = "", Chance = "", Alt = "";
    // Plain: the words next to the head are only a note, not a warning
    public bool Plain;
    public string[] Big = { }, Small = { };
    public float Size2 = 13;
    public Color Ink = Pal.Tx;

    public Tile() {
        DoubleBuffered = true;
        BackColor = Pal.Btn;
    }

    protected override void Draw(PaintEventArgs e) {
        var g = e.Graphics;
        var n = TextFormatFlags.NoPadding;
        using (var h = new Font("Segoe UI", 9f))
            using (var s = new Font("Segoe UI", 8.5f))
                using (var b = new Font("Segoe UI", 12f, FontStyle.Bold))
                    using (var f = new Font("Segoe UI", Size2, FontStyle.Bold)) {
                        Look.DrawText(g, Head, h, new Point(10, 7), Pal.Dim, n);
                        if (Mild != "")
                            Look.DrawText(g, Mild, s,
                                new Point(14 + Look.MeasureText(g, Head, h, Size.Empty, n).Width, 7),
                                Plain ? Pal.Dim : Color.FromArgb(240, 160, 70), n);
                        var c = Look.MeasureText(g, Chance, b, Size.Empty, n);
                        Look.DrawText(g, Chance, b, new Point(Width - 10 - c.Width, 4), Ink, n);
                        int y = 28, step = Look.MeasureText(g, "0", f, Size.Empty, n).Height + 1;
                        for (int i = 0; i < Big.Length; i++) {
                            Look.DrawText(g, Big[i], f, new Point(10, y), Ink, n);
                            if (i < Small.Length && Small[i] != "") {
                                var r = new Rectangle(10, y + step, Width - 20, 18);
                                Look.DrawText(g, Small[i], h, r, Pal.Tx, n | TextFormatFlags.EndEllipsis);
                                y += 18;
                            }
                            y += step;
                        }
                        if (Alt != "") {
                            // the least likely ones go if there is no room for all
                            string t = Alt;
                            var z = Look.MeasureText(g, t, s, new Size(Width - 20, 100), n | TextFormatFlags.WordBreak);
                            while (y + z.Height > Height - 2 && t.Contains(", or ")) {
                                t = t.Substring(0, t.LastIndexOf(", or "));
                                z = Look.MeasureText(g, t, s, new Size(Width - 20, 100), n | TextFormatFlags.WordBreak);
                            }
                            Look.DrawText(g, t, s,
                                new Rectangle(10, Math.Max(y, Height - z.Height - 6), Width - 20, z.Height), Pal.Dim,
                                n | TextFormatFlags.WordBreak);
                        }
                    }
    }
}
