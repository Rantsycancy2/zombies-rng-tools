// The small window for the order of the marking keys.

using System;
using System.Drawing;
using System.Windows.Forms;

// the order in which the marking keys go through the steps
public class OrderBox : Form {
    public OrderBox(string[] normal, string[] steps, Func<string, string> name, Action<string[]> changed) {
        var now = (string[])steps.Clone();
        int n = now.Length;
        BackColor = Pal.Card;
        ForeColor = Pal.Tx;
        Font = new Font("Segoe UI", 9f);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Marking order";
        ClientSize = new Size(430, 98 + 36 * n);
        Controls.Add(new Label { Text = "Your four keys go through these from top to bottom.", ForeColor = Pal.Dim,
            Bounds = new Rectangle(14, 12, 400, 18) });
        var row = new Label[n];
        Action show = () => { for (int i = 0; i < n; i++) row[i].Text = (i + 1) + ".  " + name(now[i]); };
        Action<int, int> swap = (i, k) => {
            if (k < 0 || k >= n) return;
            var t = now[i];
            now[i] = now[k];
            now[k] = t;
            show();
            changed((string[])now.Clone());
        };
        for (int i = 0; i < n; i++) {
            int q = i, y = 40 + 36 * i;
            row[i] = new Label { BackColor = Pal.Btn, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0),
                Bounds = new Rectangle(14, y, 280, 32) };
            Controls.Add(row[i]);
            var up = new Tog("Up", 298, y, 56, 32);
            up.Click += delegate { swap(q, q - 1); };
            up.Enabled = i > 0;
            Controls.Add(up);
            var down = new Tog("Down", 358, y, 58, 32);
            down.Click += delegate { swap(q, q + 1); };
            down.Enabled = i < n - 1;
            Controls.Add(down);
        }
        var back = new Tog("Normal order", 14, 52 + 36 * n, 130, 30);
        back.Click += delegate {
            now = (string[])normal.Clone();
            show();
            changed((string[])now.Clone());
        };
        Controls.Add(back);
        var done = new Tog("Done", 298, 52 + 36 * n, 118, 30);
        done.Click += delegate { Close(); };
        Controls.Add(done);
        show();
        Shown += delegate { ActiveControl = null; };
    }
}
