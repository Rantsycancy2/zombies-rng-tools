// Spawn groups on Die Rise and TranZit: several spawns that you mark together, with one click or one key.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

// Set: one bit for every spawn in it. Name: empty = named after its spawns
public class SpawnGroup {
    public int Set;
    public string Name = "";
    public const int Most = 5;
    public static readonly Color[] Colors = { Color.FromArgb(255, 170, 60), Color.FromArgb(94, 200, 196), Color.FromArgb(214, 120, 230),
        Color.FromArgb(150, 210, 90), Color.FromArgb(240, 110, 110) };

    public static string Spots(int set) {
        return string.Join(", ", Enumerable.Range(0, 19).Where(i => (set >> i & 1) == 1).Select(i => "" + (i + 1)).ToArray());
    }

    public string Title(int at) { return Name != "" ? Name : Spots(Set).Length < 12 ? Spots(Set) : "Group " + (at + 1); }

    // null = not a group line, or one that shares a spawn with the groups before it
    public static SpawnGroup Read(string line, List<SpawnGroup> before, int spawns) {
        int at = line.IndexOf(' '), set;
        if (!int.TryParse(at < 0 ? line : line.Substring(0, at), out set) || set <= 0 || set >= 1 << spawns || before.Count >= Most
            || before.Any(g => (g.Set & set) != 0)) return null;
        return new SpawnGroup { Set = set, Name = at < 0 ? "" : line.Substring(at + 1).Trim() };
    }
}

// The window: pick a group on the right, then click its spawns on the map. A spawn is in one group or in none
public class GroupWindow : Form {
    // null = cancelled
    public List<SpawnGroup> Result;
    // as many spawns as this map has
    readonly int count = Core.DR ? 19 : MapDef.Cur.Spawns.Length;
    readonly int[] at;
    readonly Tog[] pick = new Tog[SpawnGroup.Most];
    readonly TextBox[] name = new TextBox[SpawnGroup.Most];
    readonly Label[] has = new Label[SpawnGroup.Most];
    readonly MapPanel map = Core.DR ? new RiseMap { Hint = "" } : (MapPanel)new SpawnMap();
    int now;

    int SetOf(int g) { return Enumerable.Range(0, count).Where(i => at[i] == g).Sum(i => 1 << i); }

    public GroupWindow(List<SpawnGroup> groups) {
        at = Enumerable.Repeat(-1, count).ToArray();
        BackColor = Pal.Card;
        ForeColor = Pal.Tx;
        Font = new Font("Segoe UI", 9f);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Spawn groups";
        ClientSize = new Size(752, 492);
        Word("Pick a group on the right, then click its spawns. Click a spawn again to take it out. A spawn in no group can still be marked on the map.",
            14, 10, 724, 18);
        map.SetBounds(14, 34, 400, 400);
        map.Clicked = i => {
            at[i] = at[i] == now ? -1 : now;
            Fill();
        };
        Controls.Add(map);
        for (int g = 0; g < SpawnGroup.Most; g++) {
            int q = g, y = 34 + 76 * g;
            pick[g] = new Tog("Group " + (g + 1), 430, y, 92, 28) { Stripe = SpawnGroup.Colors[g] };
            pick[g].Click += delegate {
                now = q;
                Fill();
            };
            Controls.Add(pick[g]);
            name[g] = new TextBox { MaxLength = 24, BackColor = Pal.Btn, ForeColor = Pal.Tx, BorderStyle = BorderStyle.FixedSingle,
                Bounds = new Rectangle(528, y + 2, 138, 24), Text = g < groups.Count ? groups[g].Name : "" };
            name[g].Enter += delegate {
                now = q;
                Fill();
            };
            Controls.Add(name[g]);
            Key("Empty", 672, y, 66, 28, delegate {
                for (int i = 0; i < count; i++)
                    if (at[i] == q) at[i] = -1;
                name[q].Text = "";
                now = q;
                Fill();
            });
            has[g] = Word("", 430, y + 32, 308, 34);
            if (g < groups.Count)
                for (int i = 0; i < count; i++)
                    if ((groups[g].Set >> i & 1) == 1) at[i] = g;
        }
        Word("A group means any of its spawns. Without a name it shows its numbers. Your keys wait while this is open.",
            430, 414, 308, 34);
        Key("No groups", 14, 450, 110, 30, delegate {
            for (int i = 0; i < count; i++) at[i] = -1;
            foreach (var n in name) n.Text = "";
            now = 0;
            Fill();
        });
        Key("Cancel", 518, 450, 106, 30, Close);
        Key("Save", 632, 450, 106, 30, delegate {
            Result = Enumerable.Range(0, SpawnGroup.Most).Where(g => SetOf(g) != 0)
                .Select(g => new SpawnGroup { Set = SetOf(g), Name = name[g].Text.Trim() }).ToList();
            Close();
        });
        Fill();
        Look.Grow(this);
        Shown += delegate { ActiveControl = null; };
    }

    Label Word(string t, int x, int y, int w, int h) {
        var l = new Label { Text = t, ForeColor = Pal.Dim, UseMnemonic = false, Font = new Font("Segoe UI", 8.5f),
            Bounds = new Rectangle(x, y, w, h) };
        Controls.Add(l);
        return l;
    }

    void Key(string t, int x, int y, int w, int h, Action a) {
        var b = new Tog(t, x, y, w, h);
        b.Click += delegate { a(); };
        Controls.Add(b);
    }

    void Fill() {
        for (int g = 0; g < SpawnGroup.Most; g++) {
            pick[g].Set(g == now);
            int n = at.Count(x => x == g);
            has[g].Text = n == 0 ? (g == now ? "Click its spawns on the map." : "Empty") : SpawnGroup.Spots(SetOf(g));
        }
        map.GroupOf = at;
        map.Marks = SetOf(now);
        map.Invalidate();
    }
}

public partial class Helper {
    // every map has its own
    readonly List<SpawnGroup>[] groupSets = Files.Select(x => new List<SpawnGroup>()).ToArray();
    List<SpawnGroup> groups { get { return groupSets[Core.M]; } set { groupSets[Core.M] = value; } }
    Tog[] groupT;
    Tog tGroups;
    // where the map goes without groups. With them it gets shorter, to make room for their buttons
    Rectangle mapAt;
    // no key counts while the window with the groups is open: you type names there
    volatile bool hush;

    void GroupKeys(Control p) {
        mapAt = map.Bounds;
        groupT = new Tog[SpawnGroup.Most];
        for (int i = 0; i < groupT.Length; i++) {
            int q = i;
            groupT[i] = T(p, "", 0, 0, 10, 10, delegate {
                PutSpawns(map.Marks == groups[q].Set ? 0 : groups[q].Set);
                Marked();
            });
            groupT[i].Visible = false;
            groupT[i].Stripe = SpawnGroup.Colors[i];
            groupT[i].Font = new Font("Segoe UI", 8.25f);
        }
    }

    void PutSpawns(int marks) {
        map.Marks = marks;
        map.Pick = One1(marks);
        map.Invalidate();
    }

    void LayGroups() {
        if (groupT == null) return;
        int n = groups.Count, row = 3, rows = (n + row - 1) / row, step = 27;
        // on TranZit they are next to the map, which keeps its size
        bool side = Core.M == 4;
        if (side) lNoGroup.Visible = n == 0;
        else Look.Put(map, new Rectangle(mapAt.X, mapAt.Y + rows * step, mapAt.Width, mapAt.Height - rows * step));
        for (int i = 0; i < groupT.Length; i++) {
            groupT[i].Visible = i < n;
            if (i >= n) continue;
            int r = i / row, k = Math.Min(row, n - r * row), w = (mapAt.Width + 4) / k;
            if (side) Look.Put(groupT[i], new Rectangle(262, 235 + 23 * i, 164, 22));
            else Look.Put(groupT[i], new Rectangle(mapAt.X + i % row * w, mapAt.Y + r * step, w - 4, 24));
        }
        int all = Core.DR ? 19 : Def.Spawns.Length;
        var at = Enumerable.Repeat(-1, all).ToArray();
        for (int g = 0; g < n; g++)
            for (int i = 0; i < all; i++)
                if ((groups[g].Set >> i & 1) == 1) at[i] = g;
        map.GroupOf = n == 0 ? null : at;
        if (tClear != null && !side) Look.Put(tClear, new Rectangle(map.Width - 58, 6, 52, 22));
        map.Invalidate();
    }

    void Regroup() {
        hush = true;
        List<SpawnGroup> r;
        try {
            using (var f = new GroupWindow(groups)) {
                f.TopMost = TopMost;
                f.ShowDialog(this);
                r = f.Result;
            }
        } finally {
            hush = false;
            keyTurn++;
        }
        if (r == null) return;
        SetGroups(r);
    }

    // the marks stay: they are spawns, not groups
    void SetGroups(List<SpawnGroup> r) {
        groups = r;
        done.Clear();
        skipped.Clear();
        Save();
        LayGroups();
        ShowKeyBoxes();
        ShowKeys();
    }
}
