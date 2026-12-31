// Rows you can drag into an order of your own, on Die Rise and Origins, and "Additional information" on Die Rise.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    // ---- rows you can drag by their title. Id: the part or item
    class ClueRow {
        public int Id, Y, H;
        public Label Title;
        public Control[] All;
    }

    static readonly int[] FirstClues = { 0, 1, 2, 3, 4, 5, 6 };
    int[] clues = FirstClues;
    List<ClueRow> rows = new List<ClueRow>();
    ClueRow held;
    ToolTip rowTip;
    Tog[][] assumeT;
    Label[] takenL;

    ClueRow[] Sorted { get { return rows.OrderBy(r => r.Y).ToArray(); } }

    void Arrange(int[] ids) {
        var l = Sorted;
        if (l.Length == 0) return;
        int y = l[0].Y;
        foreach (int id in ids) {
            var r = l.First(x => x.Id == id);
            if (r.Y != y)
                foreach (var c in r.All) {
                    var b = Look.Plain(c);
                    b.Offset(0, y - r.Y);
                    Look.Put(c, b);
                }
            r.Y = y;
            y += r.H;
        }
    }

    void AddRow(int id, int y, int h, Label title, params Control[] all) {
        var r = new ClueRow { Id = id, Y = y, H = h, Title = title, All = all };
        rows.Add(r);
        if (rowTip == null) rowTip = new ToolTip();
        rowTip.SetToolTip(title, "Drag to change the order");
        title.Cursor = Cursors.SizeNS;
        var ink = title.ForeColor;
        title.MouseDown += (o, e) => {
            if (e.Button != MouseButtons.Left) return;
            held = r;
            title.ForeColor = Pal.Guess;
        };
        Action drop = () => {
            if (held == null) return;
            held = null;
            title.ForeColor = ink;
        };
        title.MouseUp += delegate { drop(); };
        title.MouseMove += (o, e) => {
            if (held != r) return;
            if (e.Button == MouseButtons.Left)
                DragTo(r, Look.Plain(title).Top + (int)(e.Y / Look.K));
            else
                drop();
        };
    }

    // y: where the mouse is on the card. The row trades places as soon as the mouse is on its neighbour; all rows are equally high
    void DragTo(ClueRow r, int y) {
        var l = Sorted;
        int i = Array.IndexOf(l, r), was = i;
        while (i + 1 < l.Length && y > r.Y + (i - was + 1) * r.H) i = Trade(l, i, i + 1);
        while (i > 0 && y < r.Y + (i - was) * r.H) i = Trade(l, i, i - 1);
        if (i == was) return;
        if (Core.M == 2)
            SetMarks(l.Select(x => Def.Items[x.Id].Key).ToArray());
        else
            SetClues(l.Select(x => x.Id).ToArray());
    }

    static int Trade(ClueRow[] l, int a, int b) {
        var t = l[a];
        l[a] = l[b];
        l[b] = t;
        return b;
    }

    void SetClues(int[] order) {
        clues = order;
        Arrange(clues);
        Save();
        ShowKeys();
    }

    // ---- the card
    void More(Panel p) {
        L(p, "Click a place again to clear it. Drag names to reorder.", 14, 36, 340, 18, 8.25f, Pal.Dim,
            false).AutoEllipsis = true;
        var t = new Tog[7][];
        takenL = new Label[7];
        for (int i = 0; i < 7; i++) {
            int q = i, y = 60 + 43 * i;
            var title = L(p, Rise.PartNames[i], 14, y + 1, 80, 18, 9.5f, Pal.Tx, false);
            takenL[i] = L(p, "assumed", 14, y + 19, 78, 15, 8f, Pal.Guess, false);
            takenL[i].Visible = false;
            t[i] = new Tog[2];
            for (int k = 0; k < 2; k++) {
                int v = k;
                t[i][k] = T(p, SpotText(i, v), 94 + 131 * k, y, 127, 32, delegate {
                    saw.Parts[q] = saw.Parts[q] == v ? -1 : v;
                    ShowSaw();
                    Marked();
                });
                t[i][k].Font = new Font("Segoe UI", 8.25f);
            }
            AddRow(i, y, 43, title, title, takenL[i], t[i][0], t[i][1]);
        }
        partT = t;
        L(p, "Keys", 14, 376, 34, 18, 8.75f, Pal.Dim, false);
        markB = new KeyButton[5];
        for (int i = 0; i < 5; i++) {
            markB[i] = KeyB(p, i + 1, 50 + 61 * i, 372, 58, 24);
            markB[i].Font = new Font("Segoe UI", 8.25f);
        }
        lKeys = L(p, "", 14, 401, 340, 32, 8.5f, Pal.Dim, false);
        Calibrate(p, 446);
        var n = T(p, "Normal order", 242, 634, 110, 24, delegate { SetClues(FirstClues); });
        n.Font = new Font("Segoe UI", 8.5f);
    }

    // ---- what the tool takes for granted. It is the restart rule, asked per part: spot -1 = ask me, 0 or 1 = always there
    void SetRule(int part, int spot) {
        int i = Array.IndexOf(RulePart, part);
        rule[i] = spot < 0 ? -1 : spot == RuleSpot[i] ? 1 : 0;
        RuleSet();
    }

    void RuleSet() {
        ruleOff = false;
        Save();
        ShowRule();
        Marked();
        ShowSaw();
    }

    void ShowAssume() {
        if (assumeT == null) return;
        for (int i = 0; i < 4; i++) One(assumeT[RulePart[i]], rule[i] < 0 ? 0 : 1 + Needs(i));
    }

    static string AlwaysText(int part, int spot) {
        string s = Rise.Spots[part][spot];
        return "Always " + new[] { "spawn", "back room", "M14 room", "power floor", "floor below" }.First(s.StartsWith);
    }

    // short enough for its button, also with a key in front
    static string SpotText(int part, int spot) {
        return Rise.Spots[part][spot].Replace("by the ", "by ").Replace("spawn room ", "spawn, ").Replace("spawn on", "spawn, on").Replace("M14 room at", "M14, at");
    }

    static string PlaceOf(int i) { return i < 4 ? "in spawn" : "on the power floor"; }

    // which of the assumed parts keeps every seed out, looked for from lo to hi. "" = no single one, they only fail together
    string Blame(int lo, int hi) {
        var s = Saw();
        var a = RuleRow.Where(i => rule[i] >= 0 && s.Parts[RulePart[i]] < 0).ToArray();
        if (a.Length == 1) return BlameName(a[0]);
        return string.Join(" or ", a.Where(x => {
            var q = s.Copy();
            foreach (int i in a)
                if (i != x) q.Parts[RulePart[i]] = Needs(i);
            return Seeds(q, shift, lo, hi).Length > 0;
        }).Select(BlameName).ToArray());
    }

    string BlameName(int i) { return Rise.PartNames[RulePart[i]].ToLower() + (rule[i] == 1 ? " " : " not ") + PlaceOf(i); }

    string MissText {
        get {
            string b = Blame(0, Far(to));
            return b == "" ? "No seed fits all you assume, so none of it is used." : "No seed fits if you assume " + b + ".";
        }
    }
}
