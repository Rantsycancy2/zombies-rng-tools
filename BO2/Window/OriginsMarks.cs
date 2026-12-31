// "Your marks" on Origins: rows you choose, drag into your own order and mark with the mouse or the keys.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    // what can be a mark, as the list shows it. The first row is always there
    static readonly string[][] MarkGroups = { new[] { "box", "drop" }, new[] { "top", "bracket", "sdoor", "body", "engine" },
        new[] { "ice", "wind", "bolt", "fire", "master", "player" }, new[] { "shovelc", "shovelf", "wunder" },
        new[] { "torch1", "torch3", "torch4" }, new[] { "snow", "r5", "r6", "r7", "r8", "r9" } };
    static readonly string[] GroupNames = { "Always", "Shield and drone parts", "Records and record player", "Shovels and Wunderfizz",
        "Fire torches", "Weather" };
    static readonly string[] MarkKeys = MarkGroups.SelectMany(x => x).ToArray(), FirstMarks = { "box", "top", "ice", "drop" };
    // the rows of the page from top to bottom, which is also the order of the marking keys
    string[] marks = FirstMarks;
    readonly Dictionary<string, ClueRow> markRows = new Dictionary<string, ClueRow>();
    readonly Dictionary<string, Tog> pickMarks = new Dictionary<string, Tog>();
    Panel pMarks;
    const int RowsTop = 62, RowsEnd = 592;

    static bool Fixed(string k) { return MarkGroups[0].Contains(k); }

    static string MarkText(string k, int v) {
        var it = Def.Items[Def.Find(k)];
        string s = k == "drop" ? Brief(it.Short[v]) : k == "snow" ? it.Short[v] : k[0] == 'r' && k.Length == 2 ? (v == 0 ? "rain" : "no rain")
            : it.Short[v].TrimEnd('?');
        return char.ToUpper(s[0]) + s.Substring(1);
    }

    // the whole name shows when the mouse is on it
    void Hint(Control c, string t) {
        if (rowTip == null) rowTip = new ToolTip();
        if (rowTip.GetToolTip(c) != t) rowTip.SetToolTip(c, t);
    }

    void MarkRows(Panel b) {
        T(b, "Add or remove marks", 336, 9, 150, 25, delegate {
            pMarks.Visible = !pMarks.Visible;
            if (pMarks.Visible) pMarks.BringToFront();
        }).Font = new Font("Segoe UI", 8.5f);
        L(b, "Click: here, again: open.  Right-click: not here.  Drag a name to reorder.", 14, 40, 472, 18, 8.5f, Pal.Dim, false);
        markRows.Clear();
        foreach (var key in MarkKeys) {
            int i = Def.Find(key);
            var on = StepPlaces(key);
            bool where = Def.Items[i].At != null;
            int left = 116, w = (486 - left - (where ? 46 : 0) + 4) / on.Length;
            var title = L(b, Def.Items[i].Label, 14, 0, left - 14, 18, 8.5f, Pal.Tx, false);
            var all = new List<Control> { title };
            for (int k = 0; k < on.Length; k++) {
                var s = new Place { Item = i, V = on[k], Slim = !where };
                if (key == "drop") s.Font = new Font("Segoe UI", 7.5f);
                s.SetBounds(left + w * k, 0, w - 4, 20);
                s.MouseDown += (o, e) => ClickPlace(s, e.Button == MouseButtons.Right);
                b.Controls.Add(s);
                places.Add(s);
                all.Add(s);
            }
            if (where) {
                var m = T(b, "Map", 444, 0, 42, 20, delegate { OpenPick(i, 0); });
                m.Font = new Font("Segoe UI", 8.25f);
                all.Add(m);
            }
            AddRow(i, 0, 20, title, all.ToArray());
            markRows[key] = rows[rows.Count - 1];
        }
        L(b, "Keys", 14, 604, 40, 18, 8.75f, Pal.Dim, false);
        markB = new KeyButton[5];
        for (int i = 0; i < 5; i++) {
            markB[i] = KeyB(b, i + 1, 56 + 87 * i, 600, 82, 24);
            markB[i].Font = new Font("Segoe UI", 8.25f);
        }
        // the marks stay as they are, only their order goes back
        T(b, "Normal order", 14, 634, 110, 24, delegate {
            SetMarks(FirstMarks.Take(3).Concat(MarkKeys.Except(FirstMarks)).Concat(FirstMarks.Skip(3)).Where(marks.Contains).ToArray());
        }).Font = new Font("Segoe UI", 8.5f);
        T(b, "Rename places", 128, 634, 110, 24, Rename).Font = new Font("Segoe UI", 8.5f);
        MarkList(b);
        LayMarks();
    }

    // the list opens on top of the rows
    void MarkList(Panel b) {
        pMarks = new Panel { BackColor = Pal.Bg, Visible = false };
        pMarks.SetBounds(6, 38, 488, 624);
        b.Controls.Add(pMarks);
        L(pMarks, "What do you want to mark?", 12, 10, 300, 24, 11.5f, Pal.Tx, true);
        T(pMarks, "Done", 400, 10, 76, 26, delegate { pMarks.Visible = false; });
        L(pMarks, "Blue ones have a row on the page. Taking one off also clears its mark.", 12, 40, 464, 18,
            8.5f, Pal.Dim, false);
        pickMarks.Clear();
        int y = 70;
        for (int g = 1; g < MarkGroups.Length; g++) {
            L(pMarks, GroupNames[g], 12, y, 464, 18, 9, Pal.Guess, false);
            y += 20;
            for (int k = 0; k < MarkGroups[g].Length; k++) {
                string key = MarkGroups[g][k];
                pickMarks[key] = T(pMarks, Def.Items[Def.Find(key)].Label, 12 + 156 * (k % 3), y + 31 * (k / 3), 152, 27, delegate { Switch(key); });
            }
            y += 31 * ((MarkGroups[g].Length + 2) / 3) + 10;
        }
        L(pMarks, "Box and first drop are always on the page. Drone and shield parts, and the Wunderfizz, only fit after a restart: "
            + "the first load from the menu puts them elsewhere.", 12, y + 4, 464, 36, 8.5f, Pal.Dim, false);
    }

    // a new mark goes above the first drop if that is the last one, because its keys can't be skipped
    void Switch(string key) {
        if (marks.Contains(key)) {
            saw.Marks[Def.Find(key)] = 0;
            done.RemoveAll(x => x.Key == key);
            skipped.Remove(key);
            SetMarks(marks.Where(x => x != key).ToArray());
            Marked();
        } else SetMarks(With(key));
    }

    string[] With(string key) {
        var l = marks.ToList();
        l.Insert(l[l.Count - 1] == "drop" ? l.Count - 1 : l.Count, key);
        return l.ToArray();
    }

    void SetMarks(string[] order) {
        marks = order;
        LayMarks();
        Save();
        ShowKeys();
    }

    // puts the rows of the page under each other. Many of them get lower, so that all have room
    void LayMarks() {
        if (Core.M != 2 || markRows.Count == 0) return;
        int h = Math.Min(33, (RowsEnd - RowsTop) / marks.Length), y = RowsTop;
        rows.Clear();
        foreach (var k in MarkKeys.Except(marks))
            foreach (var c in markRows[k].All) c.Visible = false;
        foreach (var k in marks) {
            var r = markRows[k];
            foreach (var c in r.All) {
                var b = Look.Plain(c);
                Look.Put(c, c == r.Title ? new Rectangle(b.X, y + h / 2 - 10, b.Width, 18) : new Rectangle(b.X, y, b.Width, h - 3));
                c.Visible = true;
            }
            r.Y = y;
            r.H = h;
            rows.Add(r);
            y += h;
        }
        foreach (var x in pickMarks) x.Value.Set(marks.Contains(x.Key));
    }

    // a line of the settings file, or null. Box and first drop are always in it
    static string[] ReadMarks(string l) {
        var q = l.Split(',').Where(MarkKeys.Contains).Distinct().ToArray();
        return q.Length == 0 ? null : q.Concat(MarkGroups[0].Except(q)).ToArray();
    }
}
