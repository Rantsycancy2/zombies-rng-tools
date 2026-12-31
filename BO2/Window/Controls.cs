// Colors and the flat button that all pages use.

using System;
using System.Drawing;
using System.Windows.Forms;

public class Pal {
    public static Color Bg = Color.FromArgb(24, 26, 31), Card = Color.FromArgb(34, 37, 44), Line = Color.FromArgb(62, 67, 78),
        Tx = Color.FromArgb(232, 234, 238), Dim = Color.FromArgb(158, 165, 178), On = Color.FromArgb(64, 120, 210),
        Good = Color.FromArgb(38, 128, 84), Guess = Color.FromArgb(94, 200, 196), Bad = Color.FromArgb(156, 62, 58),
        Warn = Color.FromArgb(150, 112, 34), Btn = Color.FromArgb(48, 52, 62);
}

public class Tog : Button {
    public bool Sel;
    // a colored edge at the bottom
    public Color Stripe = Color.Empty;

    public Tog(string t, int x, int y, int w, int h) {
        Text = t;
        SetBounds(x, y, w, h);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Font = new Font("Segoe UI", 9f);
        ForeColor = Pal.Tx;
        TabStop = false;
        Set(false);
    }

    public void Set(bool on) {
        Sel = on;
        BackColor = on ? Pal.On : Pal.Btn;
    }

    // assumed, not entered: only a frame
    public void Frame(bool on) {
        FlatAppearance.BorderSize = !on ? 0 : Look.Plain(this).Height < 22 ? 1 : 2;
        if (on) FlatAppearance.BorderColor = Pal.Guess;
        ForeColor = on ? Pal.Guess : Pal.Tx;
    }

    // Windows draws the words of a disabled button in black, unreadable here
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        if (Enabled && Text != "" && Height < Font.Height + 8) Low(e.Graphics);
        if (Stripe != Color.Empty)
            using (var b = new SolidBrush(Stripe)) e.Graphics.FillRectangle(b, 0, Height - Look.Up(3), Width, Look.Up(3));
        if (Enabled) return;
        e.Graphics.Clear(BackColor);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Color.FromArgb(120, 127, 140),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    // Windows keeps a few pixels free around the words, which cuts them off on a low button
    void Low(Graphics g) {
        int edge = FlatAppearance.BorderSize;
        var c = BackColor;
        if (ClientRectangle.Contains(PointToClient(MousePosition)))
            c = Color.FromArgb(Math.Min(255, c.R + 14), Math.Min(255, c.G + 14), Math.Min(255, c.B + 14));
        using (var b = new SolidBrush(c)) g.FillRectangle(b, edge, edge, Width - 2 * edge, Height - 2 * edge);
        bool left = TextAlign == ContentAlignment.MiddleLeft;
        var r = left ? new Rectangle(Look.Up(5), 0, Width - Look.Up(5), Height) : ClientRectangle;
        TextRenderer.DrawText(g, Text, Font, r, ForeColor, TextFormatFlags.NoPadding | TextFormatFlags.SingleLine
            | TextFormatFlags.VerticalCenter | (left ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter));
    }
}
