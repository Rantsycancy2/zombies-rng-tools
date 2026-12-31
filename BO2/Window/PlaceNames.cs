// Your own names for places on Origins and TranZit.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

// the window with all the names. An empty box brings the first name back
public class NameBox : Form {
    // a name for every place, "" = the first one. null = cancelled
    public List<string[]> Result;
    readonly List<Item> items;
    readonly List<TextBox[]> box = new List<TextBox[]>();
    readonly Label no;

    public NameBox(List<Item> list) {
        items = list;
        BackColor = Pal.Card;
        ForeColor = Pal.Tx;
        Font = new Font("Segoe UI", 9f);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Rename places";
        ClientSize = new Size(660, 560);
        Word(this, "Type your own names on the right. Empty = the original name. Predictions and saved runs stay the same.", 14, 10, 632, Pal.Dim);
        var p = new Panel { AutoScroll = true, Bounds = new Rectangle(0, 36, 660, 446) };
        Controls.Add(p);
        int y = 0;
        foreach (var n in items) {
            Word(p, n.Label, 14, y + 6, 600, Pal.Guess).Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            y += 28;
            var b = new TextBox[n.Short.Length];
            for (int i = 0; i < b.Length; i++) {
                Word(p, Original(n, i), 14, y + 4, 300, Pal.Tx);
                b[i] = new TextBox { MaxLength = 40, BackColor = Pal.Btn, ForeColor = Pal.Tx, BorderStyle = BorderStyle.FixedSingle,
                    Bounds = new Rectangle(322, y, 300, 24), Text = n.Renamed(i) ? n.Short[i] : "" };
                p.Controls.Add(b[i]);
                y += 28;
            }
            box.Add(b);
            y += 4;
        }
        no = Word(this, "", 14, 488, 632, Color.FromArgb(240, 160, 70));
        Key("Original names", 14, 150, delegate {
            foreach (var b in box)
                foreach (var t in b) t.Text = "";
        });
        Key("Cancel", 402, 118, Close);
        Key("Save", 528, 118, Keep);
        Look.Grow(this);
        Shown += delegate { ActiveControl = null; };
    }

    static string Original(Item n, int i) { return n.FirstLong[i].TrimEnd('?') + (n.FirstLong[i].EndsWith("?") ? " (?)" : ""); }

    // two places of one part can't share a name: you couldn't tell them apart
    void Keep() {
        var r = box.Select(b => b.Select(t => t.Text.Trim()).ToArray()).ToList();
        for (int k = 0; k < items.Count; k++) {
            string twice = Item.Twice(items[k], r[k]);
            if (twice == null) continue;
            no.Text = items[k].Label + ": two places are called \"" + twice + "\". Give one of them another name.";
            return;
        }
        Result = r;
        Close();
    }

    static Label Word(Control p, string t, int x, int y, int w, Color c) {
        var l = new Label { Text = t, ForeColor = c, UseMnemonic = false, Bounds = new Rectangle(x, y, w, 18) };
        p.Controls.Add(l);
        return l;
    }

    void Key(string t, int x, int w, Action a) {
        var b = new Tog(t, x, 516, w, 30);
        b.Click += delegate { a(); };
        Controls.Add(b);
    }
}

public partial class Helper {
    // the things whose places the page shows, for TranZit and Origins
    static readonly string[] NamedBus = { "pbody", "dolly", "sdoor", "wires", "engine", "gauges", "handles" };
    static string[] Named(int map) { return map == 2 ? MarkKeys.Where(k => MapDef.All[2].Items[MapDef.All[2].Find(k)].At != null).ToArray() : NamedBus; }
    static List<Item> NamedItems(int map) { return Named(map).Select(k => MapDef.All[map].Items[MapDef.All[map].Find(k)]).ToList(); }

    static void FirstNames() {
        foreach (var n in NamedItems(2).Concat(NamedItems(4)))
            for (int i = 0; i < n.Short.Length; i++) n.Name1(i, "");
    }

    // one line of the settings file:  <part> <place, from 0> <name>
    static void ReadName(int map, string l) {
        var q = l.Split(new[] { ' ' }, 3);
        int v;
        if (q.Length < 3 || !Named(map).Contains(q[0]) || !int.TryParse(q[1], out v)) return;
        var n = MapDef.All[map].Items[MapDef.All[map].Find(q[0])];
        if (v < 0 || v >= n.Short.Length) return;
        string t = q[2].Trim(), was = n.Renamed(v) ? n.Short[v] : "";
        n.Name1(v, t.Length > 40 ? t.Substring(0, 40).Trim() : t);
        if (Item.Twice(n, Enumerable.Range(0, n.Short.Length).Select(i => n.Renamed(i) ? n.Short[i] : "").ToArray()) != null) n.Name1(v, was);
    }

    static IEnumerable<string> NameLines() {
        foreach (int map in new[] { 2, 4 })
            foreach (var n in NamedItems(map))
                for (int i = 0; i < n.Short.Length; i++)
                    if (n.Renamed(i)) yield return "name_" + Files[map] + " " + n.Key + " " + i + " " + n.Short[i];
    }

    void Rename() {
        hush = true;
        List<string[]> r;
        try {
            using (var f = new NameBox(NamedItems(Core.M))) {
                f.TopMost = TopMost;
                f.ShowDialog(this);
                r = f.Result;
            }
        } finally {
            hush = false;
            keyTurn++;
        }
        if (r != null) SetNames(r);
    }

    void SetNames(List<string[]> r) {
        var l = NamedItems(Core.M);
        for (int k = 0; k < l.Count; k++)
            for (int i = 0; i < r[k].Length; i++) l[k].Name1(i, r[k][i]);
        Save();
        Show2();
        ShowBus();
        ShowRule();
        if (pPick != null && pPick.Visible) ShowPick();
    }
}
