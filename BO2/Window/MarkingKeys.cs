// Marking on Origins with four keys, without leaving the game.

using System;
using System.Collections.Generic;
using System.Linq;

public partial class Helper {
    static string KeyName(int vk) {
        var k = Keys2.Find(x => x.Item2 == vk);
        return k == null ? "Off" : k.Item1;
    }

    static string StepName(string s) {
        return s == "who" ? "Who you are" : s == "spawn" ? "Where you spawned (side, then spot)" : s == "box" ? "First box"
            : s == "top" ? "Shield top" : "Ice record";
    }

    // one key can only do one thing. A key that is needed elsewhere moves to the next free F key
    void SetMark(int i, int k) {
        if (k != 0 && k == vk) {
            lKeys.Text = key.Text + " already restarts the game.";
            filling = true;
            markBox[i].SelectedIndex = Math.Max(0, 1 + Keys2.FindIndex(x => x.Item2 == markVk[i]));
            filling = false;
            return;
        }
        var v = (int[])markVk.Clone();
        if (k != 0)
            for (int j = 0; j < 4; j++)
                if (j != i && v[j] == k) v[j] = 0;
        v[i] = k;
        markVk = v;
        Save();
        ShowKeyBoxes();
        ShowKeys();
    }

    void FreeKeys() {
        var v = (int[])markVk.Clone();
        for (int i = 0; i < 4; i++)
            if (v[i] != 0 && (v[i] == vk || Array.IndexOf(v, v[i]) < i))
                v[i] = Enumerable.Range(0x71, 11).First(k => k != vk && !v.Contains(k));
        if (!v.SequenceEqual(markVk)) markVk = v;
        ShowKeyBoxes();
    }

    void ShowKeyBoxes() {
        if (markBox == null) return;
        bool was = filling;
        filling = true;
        for (int i = 0; i < 4; i++) markBox[i].SelectedIndex = 1 + Keys2.FindIndex(k => k.Item2 == markVk[i] && markVk[i] != 0);
        if (sameC != null) sameC.SelectedIndex = always + 1;
        filling = was;
    }

    int StepItem(string s) { return Def.Find(s); }

    string NextStep() {
        if (!hasPress || Core.M != 2) return "";
        foreach (var s in steps) {
            if (skipped.Contains(s)) continue;
            if (s == "who") {
                if (chr < 0) return s;
            } else if (s == "spawn") {
                int k = map.Marks;
                if (k == 0) return s;
                if (One1(k) < 0 && (k == 3 || k == 12 || k == 48 || k == 192) && !skipped.Contains("spawn2")) return "spawn2";
            } else if (One1(saw.Marks[StepItem(s)]) < 0) return s;
        }
        return "";
    }

    static int[] StepPlaces(string s) {
        int i = Def.Find(s), all = Def.Allowed(i);
        return Enumerable.Range(0, Def.Items[i].Short.Length).Where(v => (all >> v & 1) == 1).ToArray();
    }

    public void Choose2(int o) {
        string s = NextStep();
        if (s == "") return;
        Action<int> log = v => done.Add(new KeyValuePair<string, int>(s, v));
        Action<int> spawn = v => {
            map.Marks = v;
            map.Pick = One1(v);
            map.Invalidate();
        };
        if (s == "who") {
            log(chr);
            chr = o;
            One(chT, chr);
        } else if (s == "spawn") {
            log(map.Marks);
            spawn(3 << 2 * o);
        } else if (o == 3) {
            log(-1);
            skipped.Add(s);
        } else if (s == "spawn2") {
            if (o > 1) return;
            log(map.Marks);
            int low = map.Marks & -map.Marks;
            spawn(low << o);
        } else {
            var p = StepPlaces(s);
            if (o >= p.Length) return;
            log(saw.Marks[StepItem(s)]);
            saw.Marks[StepItem(s)] = 1 << p[o];
        }
        Marked();
    }

    public void Undo2() {
        if (!hasPress || Core.M != 2 || done.Count == 0) return;
        var d = done[done.Count - 1];
        done.RemoveAt(done.Count - 1);
        if (skipped.Remove(d.Key)) {
        } else if (d.Key == "who") {
            chr = d.Value;
            One(chT, chr);
        } else if (d.Key.StartsWith("spawn")) {
            map.Marks = d.Value;
            map.Pick = One1(d.Value);
            map.Invalidate();
        } else saw.Marks[StepItem(d.Key)] = d.Value;
        Marked();
    }

    static string Short3(int vk) {
        return vk == 0 ? "" : KeyName(vk).Replace("Numpad ", "N").Replace("Page Up", "PgUp").Replace("Page Down", "PgDn")
            .Replace("Insert", "Ins").Replace("Delete", "Del").Replace("Mouse ", "M") + ": ";
    }

    void ShowKeys() {
        if (lKeys == null || Core.M != 2 || Timed) return;
        string s = markVk.All(k => k == 0) ? "" : NextStep();
        for (int i = 0; i < 4; i++) {
            string t = (s == "who" ? Short3(markVk[i]) : "") + People[i], u = s == "spawn" ? Short3(markVk[i]) + Sides[i]
                .Replace(" side", "") : Sides[i];
            if (chT[i].Text != t) chT[i].Text = t;
            u = Cut(sideT[i], u);
            if (sideT[i].Text != u) sideT[i].Text = u;
            sideT[i].Set(map.Marks == 3 << 2 * i);
        }
        foreach (var x in places) {
            string k = Def.Items[x.Item].Key;
            if (!Normal.Contains(k)) continue;
            int at = Array.IndexOf(StepPlaces(k), x.V);
            string t = (s == k ? Short3(markVk[at]) : "") + PlaceText(Def.Items[x.Item], x.V);
            if (x.Text != t) {
                x.Text = t;
                x.Invalidate();
            }
        }
        if (!hasPress) {
            lKeys.Text = vk == 0 ? "" : "Load Origins solo, then restart it with " + key.Text + ".";
            return;
        }
        string four = markVk[3] == 0 ? "" : KeyName(markVk[3]);
        lKeys.Text = s == "" ? "Click anything else you find."
            + (done.Count > 0 && four != "" ? "\nHold " + four + " to go back." : "") : "Next with your keys: "
            + (s == "spawn2" ? "which of the two spots?\n" + Short3(markVk[0]) + "nearer the box ("
            + (One1(map.Marks & -map.Marks) + 1) + "), " + Short3(markVk[1]) + "farther (" + (One1(map.Marks & -map.Marks) + 2)
            + ")." : s == "spawn" ? "the side you spawned on." : StepName(s).ToLower() + ".")
            + (s != "who" && s != "spawn" && four != "" ? " " + four + " skips it." : "")
            + (done.Count > 0 && four != "" ? "\nHold " + four + " to go back." : "");
    }

    // the keys are only asked for on Origins. Key 4 counts when it is let go, because holding it for half a second takes the last
    // mark back
    class Hold {
        public bool[] Down = { true, true, true, true };
        public uint At;
        public bool Undone = true;
    }

    void WatchMarks(uint t, Func<int, bool> pressed, Hold z) {
        if (Core.M != 2) {
            for (int i = 0; i < 4; i++) z.Down[i] = true;
            z.Undone = true;
            return;
        }
        var v = markVk;
        for (int i = 0; i < 4; i++) {
            bool h = pressed(v[i]);
            int q = i;
            if (h && !z.Down[i]) {
                if (i == 3) {
                    z.At = t;
                    z.Undone = false;
                } else Send(() => Choose2(q));
            } else if (i == 3 && h && !z.Undone && unchecked(t - z.At) >= 500) {
                z.Undone = true;
                Send(Undo2);
            } else if (i == 3 && !h && z.Down[3] && !z.Undone) {
                z.Undone = true;
                Send(() => Choose2(3));
            }
            z.Down[i] = h;
        }
    }

    void Send(Action a) { try { BeginInvoke(a); } catch { } }
}
