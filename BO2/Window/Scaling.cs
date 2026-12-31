// Lets the whole window be any size. Every page is laid out in "plain" pixels, as if the window had its normal size, and is
// shown Look.K times that size.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

public static class Look {
    public static float K = 1;
    // when the main window fills the screen, its page sits in the middle: this much is free at the left and at the top
    public static Form Main;
    public static Point Shift;

    // where a control goes and how large its words are, in plain pixels
    class Spec {
        public Rectangle R;
        public float Size;
        public FontStyle Style;
        public int Drop;
        public bool Moved;
    }

    static readonly ConditionalWeakTable<Control, Spec> specs = new ConditionalWeakTable<Control, Spec>();

    public static int Up(float x) { return (int)Math.Round(x * K); }

    public static Rectangle Up(Rectangle r) {
        int x = Up(r.X), y = Up(r.Y);
        return new Rectangle(x, y, Up(r.Right) - x, Up(r.Bottom) - y);
    }

    public static Rectangle Plain(Control c) {
        Spec s;
        return specs.TryGetValue(c, out s) ? s.R : c.Bounds;
    }

    public static Font PlainFont(Control c) {
        Spec s;
        return specs.TryGetValue(c, out s) ? Get(s.Size, s.Style, 1) : c.Font;
    }

    // while a page is being built its controls aren't noted yet: then plain pixels are the real ones
    public static void Put(Control c, Rectangle r) {
        Spec s;
        if (!specs.TryGetValue(c, out s)) {
            c.Bounds = r;
            return;
        }
        if (s.R == r) return;
        s.R = r;
        Fit(c, s);
    }

    public static void PutFont(Control c, float size, FontStyle style) {
        Spec s;
        if (specs.TryGetValue(c, out s)) {
            s.Size = size;
            s.Style = style;
        }
        c.Font = Get(size, style, s == null ? 1 : K);
    }

    // remembers how everything inside was laid out
    public static void Note(Control parent) { foreach (Control c in parent.Controls) NoteOne(c); }

    public static void NoteOne(Control c) {
        var m = c as ComboBox;
        specs.Remove(c);
        specs.Add(c, new Spec { R = c.Bounds, Size = c.Font.Size, Style = c.Font.Style, Drop = m == null ? 0 : m.DropDownWidth });
        if (m == null) Note(c);
    }

    // gives everything inside its real size
    public static void Fit(Control parent) { foreach (Control c in parent.Controls) FitOne(c); }

    public static void FitOne(Control c) {
        Spec s;
        if (specs.TryGetValue(c, out s)) Fit(c, s);
        if (!(c is ComboBox)) Fit(c);
    }

    static void Fit(Control c, Spec s) {
        var sheet = c as Sheet;
        if (sheet != null)
            sheet.Laid = s.R.Size;
        else if (K != 1 || s.Moved) {
            // a control that never had another size keeps the font it was made with
            var f = Get(s.Size, s.Style, K);
            if (c.Font != f) c.Font = f;
            s.Moved = true;
        }
        var r = Up(s.R);
        if (c.Parent == Main) r.Offset(Shift);
        if (c.Bounds != r) c.Bounds = r;
        if (s.Drop > 0) ((ComboBox)c).DropDownWidth = Math.Max(1, Up(s.Drop));
    }

    // for a small window of its own, when all is on it
    public static void Grow(Form f) {
        Note(f);
        if (K == 1) return;
        f.ClientSize = new Size(Up(f.ClientSize.Width), Up(f.ClientSize.Height));
        Fit(f);
    }

    // ---- fonts. Letters only come in whole pixels, so a scaled font can turn out wider than the space for it. Then it is made a
    // bit smaller, until it needs no more room than its share
    static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>(), first = new Dictionary<string, Font>();
    static float fontsFor = 1;
    const string Sample = "Restart unless the spawn room is 0123456789 Mob";

    public static Font Get(float size, FontStyle style, float k) {
        if (k != 1 && fontsFor != k) {
            fonts.Clear();
            fontsFor = k;
        }
        var all = k == 1 ? first : fonts;
        string key = size + "|" + style;
        Font f;
        if (all.TryGetValue(key, out f)) return f;
        f = new Font("Segoe UI", size * k, style);
        if (k != 1) {
            var room = TextRenderer.MeasureText(Sample, Get(size, style, 1), Size.Empty, TextFormatFlags.NoPadding);
            for (float s = size * k; s > size * k * 0.8f; ) {
                var z = TextRenderer.MeasureText(Sample, f, Size.Empty, TextFormatFlags.NoPadding);
                if (z.Width <= room.Width * k && z.Height <= room.Height * k + 0.5f) break;
                s -= 0.1f;
                f = new Font("Segoe UI", s, style);
            }
        }
        return all[key] = f;
    }

    static Font Big(Font f) { return K == 1 ? f : Get(f.Size, f.Style, K); }

    // ---- the same as TextRenderer, in plain pixels. The words are placed in real ones, so they stay sharp
    public static void DrawText(Graphics g, string t, Font f, Rectangle r, Color c, TextFormatFlags flags) {
        if (K == 1) {
            TextRenderer.DrawText(g, t, f, r, c, flags);
            return;
        }
        var was = g.Save();
        g.ResetTransform();
        TextRenderer.DrawText(g, t, Big(f), Up(r), c, flags);
        g.Restore(was);
    }

    public static void DrawText(Graphics g, string t, Font f, Point p, Color c, TextFormatFlags flags = TextFormatFlags.Default) {
        if (K == 1) {
            TextRenderer.DrawText(g, t, f, p, c, flags);
            return;
        }
        var was = g.Save();
        g.ResetTransform();
        TextRenderer.DrawText(g, t, Big(f), new Point(Up(p.X), Up(p.Y)), c, flags);
        g.Restore(was);
    }

    static Size Down(Size z) { return new Size((int)Math.Ceiling(z.Width / K), (int)Math.Ceiling(z.Height / K)); }

    public static Size MeasureText(Graphics g, string t, Font f, Size s, TextFormatFlags flags) {
        if (K == 1) return TextRenderer.MeasureText(g, t, f, s, flags);
        var was = g.Save();
        g.ResetTransform();
        var z = TextRenderer.MeasureText(g, t, Big(f), s.IsEmpty ? s : new Size(Up(s.Width), Up(s.Height)), flags);
        g.Restore(was);
        return Down(z);
    }

    public static Size MeasureText(string t, Font f, Size s, TextFormatFlags flags) {
        if (K == 1) return TextRenderer.MeasureText(t, f, s, flags);
        return Down(TextRenderer.MeasureText(t, Big(f), s.IsEmpty ? s : new Size(Up(s.Width), Up(s.Height)), flags));
    }

    public static Size MeasureText(string t, Font f) { return K == 1 ? TextRenderer.MeasureText(t, f) : Down(TextRenderer.MeasureText(t, Big(f))); }
}

// a panel that draws itself: its size, its mouse and all it draws are in plain pixels
public class Sheet : Panel {
    // empty until the page is laid out
    public Size Laid;
    public new int Width { get { return Laid.IsEmpty ? base.Width : Laid.Width; } }
    public new int Height { get { return Laid.IsEmpty ? base.Height : Laid.Height; } }
    public new Rectangle ClientRectangle { get { return new Rectangle(0, 0, Width, Height); } }
    protected Size Real { get { return base.Size; } }

    protected virtual void Draw(PaintEventArgs e) { }
    protected virtual void Down(MouseEventArgs e) { }
    protected virtual void Move2(MouseEventArgs e) { }

    static MouseEventArgs Plain(MouseEventArgs e) {
        return Look.K == 1 ? e : new MouseEventArgs(e.Button, e.Clicks, (int)Math.Floor(e.X / Look.K), (int)Math.Floor(e.Y / Look.K),
            e.Delta);
    }

    protected override void OnPaint(PaintEventArgs e) {
        if (Look.K != 1) e.Graphics.ScaleTransform(Look.K, Look.K);
        Draw(e);
    }

    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        Down(Plain(e));
    }

    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);
        Move2(Plain(e));
    }
}

public class Slider : Sheet {
    public int Value;
    public readonly int Max;
    public Action Moved;

    public Slider(int max) {
        Max = max;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
    }

    protected override void Down(MouseEventArgs e) {
        if (e.Button != MouseButtons.Left) return;
        int v = Math.Max(0, Math.Min(Max, (int)Math.Round((e.X - 8f) / (Width - 16) * Max)));
        if (v == Value) return;
        Value = v;
        Invalidate();
        if (Moved != null) Moved();
    }

    protected override void Move2(MouseEventArgs e) { Down(e); }

    protected override void Draw(PaintEventArgs e) {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float y = Height / 2f, x = 8 + (Width - 16f) * Value / Max;
        using (var a = new Pen(Pal.Line, 4)) g.DrawLine(a, 8, y, Width - 8, y);
        using (var a = new Pen(Pal.On, 4))
            if (Value > 0) g.DrawLine(a, 8, y, x, y);
        using (var b = new SolidBrush(Pal.Tx)) g.FillEllipse(b, x - 7, y - 7, 14, 14);
    }
}
