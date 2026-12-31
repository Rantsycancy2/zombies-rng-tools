// What the pages of Origins, Mob of the Dead and TranZit share.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    // Files: how the settings files call the maps, Names: how the window does, in the order of Core.M
    static readonly string[] Files = new[] { "buried", "rise" }.Concat(MapDef.All.Skip(2).Select(x => x.File)).ToArray(),
        Names = new[] { "Buried", "Die Rise" }.Concat(MapDef.All.Skip(2).Select(x => x.Name)).ToArray();
    static MapDef Def { get { return MapDef.Cur; } }
    static string[] People { get { return Core.M > 1 ? Def.People : Core.Chars; } }

    void GoTo(int map) {
        Core.M = map;
        done.Clear();
        skipped.Clear();
        Save();
        Build();
    }

    static Seen Blank() { return Core.M > 1 ? new Seen { Map = Core.M, Marks = new int[Def.Items.Count] } : new Seen(); }
    int Tk { get { return Core.M > 1 ? Usual : shift; } }

    // ---- words
    static string Nice(string n) { return n.EndsWith("?") ? n.TrimEnd('?') + " (?)" : n; }

    static string Brief(string d) {
        return d == "Max Ammo" ? "Max" : d == "Insta-Kill" ? "Insta" : d == "Double Points" ? "Double" : d == "Zombie Blood"
            ? "Blood" : d;
    }

    static string MaskText(Item it, int mask, int all) {
        if (it.Ask != null && mask == 1 << it.AskAt) return it.Ask[0];
        if (it.Ask != null && mask == (it.All & ~(1 << it.AskAt))) return it.Ask[1];
        var on = Enumerable.Range(0, it.Short.Length).Where(i => (mask >> i & 1) == 1).ToArray();
        var off = Enumerable.Range(0, it.Short.Length)
            .Where(i => (all & ~mask) >> i == 1 && (all >> i & 1) == 1 && (all & ~mask) == 1 << i).ToArray();
        return on.Length > 1 && off.Length == 1 ? "not " + it.Short[off[0]]
            : string.Join(" / ", on.Select(i => it.Short[i]).ToArray());
    }

    static string RowText(Row r, Out o, bool full) {
        var m = Def;
        if (r.Kind == '>') {
            if (r.Items[0] == m.BoxItem) {
                var a = m.After(o);
                return a.Length == 0 ? "a new random order"
                    : string.Join(", ", a.Take(full ? 3 : 1).Select(x => m.Items[m.BoxItem].Short[x]).ToArray());
            }
            return string.Join(", ", o.Deck.Where(x => m.May[x] != '-').Take(full ? 6 : 3)
                .Select(x => m.May[x] == '?' ? "(" + Brief(m.Deck[x]) + ")" : Brief(m.Deck[x])).ToArray());
        }
        var it = r.Items.Select(i => m.Items[i]).ToArray();
        if (it.Length == 1)
            return full ? Nice(it[0].Name(o.Val[r.Items[0]])) : it[0].Has('n') ? it[0].Name(o.Val[r.Items[0]]) : it[0]
                .Short[o.Val[r.Items[0]]];
        if (it[0].Has('n')) return string.Join(", ", it.Select((x, i) => x.Label + " " + x.Name(o.Val[r.Items[i]])).ToArray());
        var v = it.Select((x, i) => x.Short[o.Val[r.Items[i]]]).Where(x => x != "-").ToArray();
        return v.Length == 0 ? "none" : string.Join(it[0].Short.Length == 10 ? "" : ", ", v);
    }

    static string Both(IEnumerable<string> s) { return string.Join(" or ", s.Distinct().ToArray()); }

    // the two likeliest ways one seed can turn out, with their chances. Only one: just that
    static string Both(Cand c, Func<Out, string> what) {
        if (Def.Vary == null) return Both(c.O.Select(what));
        double all = c.O.Sum(o => Def.Way(o.Spawn, o.Join));
        var r = c.O.GroupBy(what).Select(q => new KeyValuePair<string, double>(q.Key, q.Sum(o => Def.Way(o.Spawn, o.Join)) / all))
            .OrderByDescending(x => x.Value).ToArray();
        return r.Length == 1 ? r[0].Key : string.Join(" or ", r.Take(2).Select(x => x.Key + " " + Pc2(x.Value)).ToArray());
    }

    void Unproven(Control p, int x) {
        if (Def.Checked) return;
        var l = L(p, Def.Note, x, 15, p.Width - x - 14, 18, 8.5f, Def.Note.StartsWith("Not") ? orange : Pal.Dim, false);
        l.TextAlign = ContentAlignment.TopRight;
    }

    // ---- the page
    ListPanel list;
    Tog[] markT, ruleB;
    Panel pPick;
    PartMap pickMap;
    Label lPick, lPickNote;
    Tog[] pickT;
    int pickItem, pickMode;
    int[][] rules = NoRules();
    int[] Rule { get { return rules[Core.M]; } }

    // a button wraps long text and then shows none of it, so it is cut to one line
    static string Cut(Tog t, string s) {
        var f = Look.PlainFont(t);
        int w = Look.Plain(t).Width - 6;
        if (TextRenderer.MeasureText(s, f).Width <= w) return s;
        while (s.Length > 4 && TextRenderer.MeasureText(s + "...", f).Width > w) s = s.Substring(0, s.Length - 1);
        return s.TrimEnd() + "...";
    }

    // Mob of the Dead: the first two drops right under the character. Click the marked one again to take it back. The second row
    // waits for the first, and can't be the same one
    Tog[] dropB, drop2B;

    static bool IsDrop(int i) { return Core.M == 3 && (i == Def.DropItem || i == Def.Drop2); }

    void DropRows(Control p, int x, int y, int w, int h) {
        dropB = DropRow(p, "First drop", Def.DropItem, x, y, w, h);
        drop2B = DropRow(p, "Second drop", Def.Drop2, x, y + h + 3, w, h);
        ShowDrops();
    }

    Tog[] DropRow(Control p, string name, int item, int x, int y, int w, int h) {
        L(p, name, x, y + h / 2 - 9, 76, 18, 9, Pal.Dim, false);
        var b = new Tog[Def.Items[item].Short.Length];
        // Double Points needs more room, also with a key name in front
        int[] part = { 58, 60, 58, 72 };
        int left = x + 78, room = w - 78 - 4 * (b.Length - 1);
        for (int i = 0; i < b.Length; i++) {
            int q = i;
            int bw = room * part[i] / part.Sum();
            b[i] = T(p, "", left, y, bw, h, delegate {
                if (!hasPress) return;
                pickItem = item;
                pickMode = 0;
                Choose(q);
            });
            left += bw + 4;
            b[i].Font = new Font("Segoe UI", 8.25f);
        }
        return b;
    }

    // no second drop without a first, and never the same one twice
    void FixDrops() {
        if (Core.M != 3 || Def.Drop2 < 0) return;
        int a = saw.Marks[Def.DropItem];
        if (One1(a) < 0)
            saw.Marks[Def.Drop2] = 0;
        else
            saw.Marks[Def.Drop2] &= ~a;
    }

    void ShowDrops() {
        if (dropB == null || drop2B == null) return;
        string s = NextStep();
        int a = saw.Marks[Def.DropItem];
        ShowDrops(dropB, Def.DropItem, s == "drop", 0);
        ShowDrops(drop2B, Def.Drop2, s == "drop2", One1(a) < 0 ? -1 : a);
    }

    // "shut": one bit for each button that can't be the answer
    void ShowDrops(Tog[] t, int i, bool next, int shut) {
        int v = saw.Marks[i], b = v != 0 || shut == -1 || !Entered && !startUsed ? -1 : Best1(i);
        for (int k = 0; k < t.Length; k++) {
            t[k].Enabled = (shut >> k & 1) == 0;
            t[k].Text = Cut(t[k], (next && t[k].Enabled ? Short3(markVk[k]).Replace(":", "") : "") + Brief(Def.Items[i].Short[k]));
            t[k].Set((v >> k & 1) == 1);
            t[k].Frame(k == b);
        }
    }

    // one button for each item: shows what is set and opens the places. Returns where the next thing can go
    int MarkGrid(Panel p, Tog[] t, Func<int, bool> which, int x, int y, int w, int cols, int step, int mode) {
        int n = 0, cw = (w + 4) / cols;
        for (int i = 0; i < Def.Items.Count; i++) {
            if (!which(i)) continue;
            int q = i;
            t[i] = T(p, "", x + cw * (n % cols), y + step * (n / cols), cw - 4, step - 3, delegate { OpenPick(q, mode); });
            t[i].Font = new Font("Segoe UI", 8.25f);
            t[i].AutoEllipsis = true;
            t[i].TextAlign = ContentAlignment.MiddleLeft;
            n++;
        }
        return y + step * ((n + cols - 1) / cols);
    }

    void Picker(Control p, int x, int y, int w, int h) {
        pPick = new Panel { BackColor = Pal.Bg, Visible = false };
        pPick.SetBounds(x, y, w, h);
        p.Controls.Add(pPick);
        lPick = L(pPick, "", 10, 8, w - 90, 24, 11.5f, Pal.Tx, true);
        T(pPick, "Close", w - 74, 8, 64, 24, delegate { pPick.Visible = false; });
        lPickNote = L(pPick, "", 10, 34, w - 20, 32, 8.5f, Pal.Dim, false);
        pickMap = new PartMap();
        pickMap.Chosen = Choose;
        pPick.Controls.Add(pickMap);
        pickT = new Tog[13];
        for (int i = 0; i < 13; i++) {
            int q = i;
            pickT[i] = T(pPick, "", 0, 0, 10, 10, delegate {
                if (q < 10)
                    Choose(q);
                else if (q == 10)
                    Take(0);
                else
                    Take(q == 11 ? 1 << Def.Items[pickItem].AskAt : Def.Items[pickItem].All & ~(1 << Def.Items[pickItem].AskAt));
            });
            pickT[i].Font = new Font("Segoe UI", 8.5f);
            pickT[i].AutoEllipsis = true;
        }
    }

    int[] PickFrom { get { return pickMode == 0 ? saw.Marks : Rule; } }

    void OpenPick(int i, int mode) {
        pickItem = i;
        pickMode = mode;
        ShowPick();
        pPick.Visible = true;
        pPick.BringToFront();
    }

    void Choose(int k) {
        int now = PickFrom[pickItem];
        Take(pickMode == 0 ? (now == 1 << k ? 0 : 1 << k) : now ^ 1 << k);
    }

    void Take(int mask) {
        int all = Def.Allowed(pickItem);
        mask &= all;
        if (mask == all) mask = 0;
        PickFrom[pickItem] = mask;
        if (pickMode == 0) {
            pPick.Visible = false;
            Marked();
        } else {
            ruleOff = false;
            Save();
            ShowRuleNew();
            Marked();
            ShowPick();
        }
    }

    void ShowPick() {
        var it = Def.Items[pickItem];
        int all = Def.Allowed(pickItem), mask = PickFrom[pickItem], w = Look.Plain(pPick).Width - 20, n = it.Short.Length;
        lPick.Text = it.Label;
        bool map1 = it.At != null, guess = it.Long.Any(x => x.EndsWith("?"));
        int cols = !map1 || w > 400 && it.Long.All(x => TextRenderer.MeasureText("8.  " + Nice(x), Look.PlainFont(pickT[0])).Width < w / 2
            - 10) ? 2 : 1, rows = Enumerable.Range(0, n).Count(i => (all >> i & 1) == 1), h = 26, b = Look.Plain(pPick).Height - 34;
        lPickNote.Text = (pickMode == 0 ? "Where is it this game?" : "You restart unless it is at one of the places you mark. None marked = any.")
            + (guess ? " (?) = name not checked, go by the map." : "");
        int ask = it.Ask != null ? h : 0, top = b - ask - h * ((rows + cols - 1) / cols), at = 0;
        for (int i = 0; i < 10; i++) {
            bool v = i < n && (all >> i & 1) == 1;
            pickT[i].Visible = v;
            if (!v) continue;
            int cw = (w + 4) / cols;
            Look.Put(pickT[i], new Rectangle(10 + cw * (at % cols), top + h * (at / cols), cw - 4, h - 3));
            at++;
            pickT[i].Text = Cut(pickT[i], (map1 ? (i + 1) + ".  " : "") + Nice(it.Long[i]));
            pickT[i].TextAlign = map1 ? ContentAlignment.MiddleLeft : ContentAlignment.MiddleCenter;
            pickT[i].Set((mask >> i & 1) == 1);
        }
        Look.Put(pickT[10], new Rectangle(10, b, w, 26));
        pickT[10].Text = pickMode == 0 ? "Not checked" : "Any";
        pickT[10].Set(mask == 0);
        for (int i = 0; i < 2; i++) {
            pickT[11 + i].Visible = ask > 0;
            if (ask == 0) continue;
            Look.Put(pickT[11 + i], new Rectangle(10 + (w + 4) / 2 * i, b - ask, (w + 4) / 2 - 4, h - 3));
            pickT[11 + i].Text = it.Ask[i];
            pickT[11 + i].Set(mask == (i == 0 ? 1 << it.AskAt : all & ~(1 << it.AskAt)));
        }
        pickMap.Visible = map1;
        if (!map1) return;
        Look.Put(pickMap, new Rectangle(10, 68, w, top - 74));
        pickMap.It = it;
        pickMap.Can = all;
        pickMap.Mask = mask;
        pickMap.Ring = pickMode == 0 && cands.Count > 0 && cands[0].W >= 0.4 ? cands[0]
            .O.Take(Def.Vary != null ? 1 : 9).Select(o => 1 << o.Val[pickItem]).Aggregate(0, (x, y) => x | y) : 0;
        if (pickMap.Ring != 0) lPickNote.Text += " The ring is where the tool expects it.";
        pickMap.Invalidate();
    }

    void ShowMarks() {
        var m = Def;
        if (markT != null)
            for (int i = 0; i < markT.Length; i++) {
                var t = markT[i];
                if (t == null) continue;
                bool r = AssumedNew(i), a = r || TakenAt(i);
                int v = r ? Rule[i] : a ? m.TakeMarks[i] : saw.Marks[i];
                t.Text = Cut(t, m.Items[i].Label + (v == 0 ? "" : ": " + MaskText(m.Items[i], v, m.Allowed(i)).TrimEnd('?')));
                t.Set(!a && v != 0);
                t.Frame(a);
                int b = v != 0 || !Entered && !startUsed ? -1 : Best1(i);
                if (b >= 0) {
                    t.Text = Cut(t, m.Items[i].Label + ": " + m.Items[i].Short[b].TrimEnd('?'));
                    t.ForeColor = Color.FromArgb(120, 200, 150);
                }
            }
        if (Core.M == 3) ShowMobKeys();
        bool on = Assuming;
        if (Core.M == 4) ShowBus();
        if (tOff != null) tOff.Visible = on;
        if (tRight != null) tRight.Visible = on;
    }

    void ShowNew() {
        ShowTiles();
        ShowBoard();
        if (list == null) list = new ListPanel();
        list.Lines.Clear();
        var m = Def;
        bool have = cands.Count > 0;
        lVerdict.BackColor = Pal.Btn;
        var b = have ? cands[0] : null;
        bool one = have && b.W > 0.9, show = have && b.W >= 0.4;
        string dep = "";
        foreach (var r in m.Rows) {
            var x = new ListPanel.Line { Gap = r.Kind == '-', A = r.Label, B = "", C = Pal.Tx };
            list.Lines.Add(x);
            if (x.Gap) continue;
            var it = m.Items[r.Items[0]];
            if (it.Has('q') || it.Has('m') || it.Has('h')) x.Item = it.Has('h') ? -1 : r.Items[0];
            if (!show) continue;
            var v = b.O.Select(o => RowText(r, o, true)).Distinct().ToArray();
            x.B = Both(b, o => RowText(r, o, true));
            x.C = v.Length > 1 ? orange : Pal.Tx;
            if (v.Length > 1 && m.Vary == null && Core.M != 4) dep = "Orange lines depend on the join timing: enter your spawn and character to settle it.";
        }
        list.Invalidate();
        if (pPick.Visible) ShowPick();
        if (!have) {
            lVerdict.Text = startMiss ? "RESTART: NOT YOUR START" : hasPress ? (Entered || startUsed ? "No seed fits"
                : "Pick your spawn") : "Restart to begin";
            if (startMiss) lVerdict.BackColor = Pal.Bad;
            lSeed.Text = "";
            lNote.Text = startMiss ? StartGone : "";
            lFit.Text = hasPress && !startMiss && (Entered || startUsed) ? NoFit : "";
            return;
        }
        lFit.Text = FitText;
        lSeed.Text = one ? "Seed " + b.S.T + "   (uptime " + Up(b.S.T) + ")"
            + (m.Joins > 1 && m.Vary == null && b.O.Length == 1 && (map.Any || chr >= 0) ? (b.O[0].Join == 0 ? ", usual join" : ", late join") : "")
            : "";
        if (Broken != "") {
            lVerdict.Text = "RESTART: YOUR RULE";
            lVerdict.BackColor = Pal.Bad;
        } else {
            lVerdict.Text = one ? (Assuming ? Core.M == 4 ? "FOUND if the panel is as assumed" : "FOUND if your rule holds" : startUsed && Found ? "FOUND for your start" : Found
                ? "SEED FOUND" : "ALMOST SURE, " + Pc(b.W)) : cands.Count + " seeds fit";
            if (one) lVerdict.BackColor = Pal.Good;
        }
        if (Core.M == 4) KeepVerdict();
        string n = Broken != "" ? "Your rule says restart: " + Broken + "." : ruleMiss
            ? (Core.M == 4 ? "No seed fits with the panel you assume, so it isn't used this game."
            : "Your restart rule fits no seed here, so it isn't used.") : one || ruleFar ? Doubt
            : AskNew();
        if (one && b.W < 1 && !Found && n == "") n = AskNew();
        lNote.Text = (n + (dep == "" ? "" : n == "" ? dep : "  " + dep));
    }

    void ExpectedNew() {
        if (lExp == null) return;
        var sm = (SpawnMap)map;
        var t = Learned(false);
        var w = new Dictionary<int, double>();
        double tot = 0;
        var odds = JoinOdds();
        // the spawn is assumed, so only the character is left to expect
        bool who = TakeStart && !map.Any;
        Action<Out, double> add = (o, v) => {
            int k = (who ? 0 : 4 * o.Spawn) + o.Char;
            double old;
            w.TryGetValue(k, out old);
            w[k] = old + v;
            tot += v;
        };
        bool ready = Ready(t), both = (map.Pick >= 0 || who) && chr >= 0;
        if (hasPress && ready && !both) {
            if (cands.Count > 0)
                foreach (var c in cands) {
                    double s = c.O.Sum(o => Odd(odds, o));
                    foreach (var o in c.O) add(o, c.W * Odd(odds, o) / s);
                }
            else if (!Entered) {
                var o = new Out(Def);
                for (int d = from; d <= to; d++)
                    for (int j = 0; j < Def.Joins; j++) {
                        Def.Start(unchecked(press + (uint)d), j, o);
                        add(o, (t.Next[d - Timing.Lo] + 1e-12) * Odd(odds, o.Spawn, j));
                    }
            }
        }
        pairs = w.OrderByDescending(x => x.Value).Select(x => new KeyValuePair<int, double>(x.Key, x.Value / tot)).ToList();
        bool on = pairs.Count > 0;
        int best = on ? pairs[0].Key : -1;
        lExp.Text = !on ? "" : Found && pairs.Count == 1 ? "Only match. Expect:" : "If you keep this one, expect:";
        lPair.Text = on ? (who ? People[best] : PairName(best)) + (pairs.Count == 1 ? "" : "  " + Pc(pairs[0].Value)) : "";
        tYes.Visible = on;
        lOther.Text = !on ? (!ready ? (both && hasPress ? "" : (HasStart ? "Expected character" : "Expected spawn") + ": needs your restart delay first (3 to 5 runs).")
            : hasPress ? "" : HasStart ? "After a restart, your likely character shows here."
            : "After a restart, your likely spawn and character show here.") : pairs[0].Value > 0.75 ? ""
            : string.Join(Core.M == 2 ? "\n" : "   ",
            pairs.Skip(1).Take(2).Where(x => x.Value >= 0.03)
            .Select(x => "or " + (who ? "" : "spawn " + (x.Key / 4 + 1) + ", ") + People[x.Key % 4] + "  " + Pc(x.Value)).ToArray());
        sm.Expect = on && !map.Any && !who ? best / 4 : -1;
        sm.Invalidate();
        for (int i = 0; i < 4; i++) chT[i].Frame(on && chr < 0 && i == best % 4);
    }

    // ---- the restart rule: for every item the places that are fine
    static int[][] NoRules() { return MapDef.All.Select(m => m == null ? null : new int[m.Items.Count]).ToArray(); }
    void ClearRules() { rules = NoRules(); }
    bool AssumedNew(int i) { return hasPress && !ruleOff && !ruleMiss && Rule[i] != 0 && saw.Marks[i] == 0; }
}
