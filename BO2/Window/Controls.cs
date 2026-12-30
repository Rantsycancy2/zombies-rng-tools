// Colors and the flat button that all pages use.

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
        FlatAppearance.BorderSize = !on ? 0 : Height < 22 ? 1 : 2;
        if (on) FlatAppearance.BorderColor = Pal.Guess;
        ForeColor = on ? Pal.Guess : Pal.Tx;
    }

    // Windows draws the words of a disabled button in black, unreadable here
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        if (Enabled) return;
        e.Graphics.Clear(BackColor);
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Color.FromArgb(120, 127, 140),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
