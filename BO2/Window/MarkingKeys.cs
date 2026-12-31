// Marking with keys, without leaving the game. Mob of the Dead doesn't use the fifth.
// Origins does for the first drop, the others for the spawn.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    static readonly string[] MobSteps = { "who", "drop", "drop2" };
    static readonly int[] FirstKeys = { 0x71, 0x72, 0x73, 0x74, 0x75 };
    // how many of the marking keys this map uses
    int KeyCount { get { return Core.M == 2 || Core.M == 0 && !whole || groups.Count > 4 ? 5 : 4; } }

    // the steps on Die Rise are "group", "who" and "p" with the number of a part
    static string StepName(string s) {
        if (Core.M == 2 && s != "who" && s != "spawn" && !Fixed(s)) return Def.Items[Def.Find(s)].Label;
        if (s == "group") return "your spawn group";
        if (s == "depot") return "which bus part is at the depot";
        if (s == "pbody" || s == "dolly" || s == "sdoor") return "the " + Def.Items[Def.Find(s)].Label.ToLower();
        if (s[0] == 'p') return "the " + (s == "p4" ? "CO2" : Rise.PartNames[s[1] - '0'].ToLower());
        return s == "who" ? "Who you are" : s == "spawn" ? "Where you spawned (side, then spot)" : s == "box" ? "First box" : s == "drop" ? "First drop" : "Second drop";
    }

    // one key can only do one thing. A key that is needed elsewhere moves to the next free F key
    void FreeKeys() {
        var v = (int[])markVk.Clone();
        for (int i = 0; i < v.Length; i++)
            if (v[i] != 0 && (v[i] == vk || Array.IndexOf(v, v[i]) < i))
                v[i] = Enumerable.Range(0x71, 11).First(k => k != vk && !v.Contains(k));
        if (!v.SequenceEqual(markVk)) markVk = v;
        ShowKeyBoxes();
    }

    int StepItem(string s) { return Def.Find(s); }

    string NextStep() {
        if (!hasPress) return "";
        // on the whole map the five keys don't stand for your spawn, so that is left to the mouse
        if (Core.M == 0) return map.Pick < 0 && !startOff && !whole ? "spawn" : chr < 0 ? "who" : saw.Drop < 0 ? "drop" : "";
        if (Core.DR)
            return groups.Count > 0 && map.Marks == 0 && !skipped.Contains("group") ? "group" : chr < 0 ? "who" : clues
                .Where(i => saw.Parts[i] < 0 && !Assumed(Array.IndexOf(RulePart, i)) && !skipped.Contains("p" + i))
                .Select(i => "p" + i).FirstOrDefault() ?? "";
        if (Core.M == 4) return NextBus();
        foreach (var s in Core.M == 3 ? MobSteps : new[] { "who", "spawn" }.Concat(marks)) {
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
        var r = Enumerable.Range(0, Def.Items[i].Short.Length).Where(v => (all >> v & 1) == 1);
        // Origins: Fire Sale last, so that no key stands for it: it can't drop before the box has moved. And round 3 before 4
        return Core.M != 2 ? r.ToArray() : r.OrderBy(v => s == "snow" ? -v : s == "drop" && Def.Items[i].Short[v] == "Fire Sale" ? 1 : 0).ToArray();
    }

    public void Choose2(int o) {
        string s = NextStep();
        if (Core.DR) {
            if (s != "") ChooseRise(s, o);
            return;
        }
        if (Core.M == 4) {
            if (s != "") ChooseBus(s, o);
            return;
        }
        if (s == "" || o > 3 && s != (Core.M == 0 ? "spawn" : Core.M == 2 ? "drop" : "")) return;
        if (Core.M == 0) {
            done.Add(new KeyValuePair<string, int>(s, s == "drop" ? saw.Drop : s == "who" ? chr : map.Pick));
            Put(s, s == "spawn" ? Core.KeySpawns[o] : s == "drop" ? DropKeys[o] : o);
            return;
        }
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
        } else if (o == 3 && s != "drop" && s != "drop2") {
            log(-1);
            skipped.Add(s);
        } else if (s == "spawn2") {
            if (o > 1) return;
            log(map.Marks);
            int low = map.Marks & -map.Marks;
            spawn(low << o);
        } else {
            var p = StepPlaces(s);
            if (o >= p.Length || s == "drop2" && saw.Marks[Def.DropItem] == 1 << p[o]) return;
            log(saw.Marks[StepItem(s)]);
            saw.Marks[StepItem(s)] = 1 << p[o];
        }
        Marked();
    }

    public void Undo2() {
        if (!hasPress || done.Count == 0) return;
        var d = done[done.Count - 1];
        done.RemoveAt(done.Count - 1);
        if (Core.DR || Core.M == 4) {
            if (skipped.Remove(d.Key))
                Marked();
            else if (Core.M == 4)
                PutBus(d.Key, d.Value);
            else
                PutRise(d.Key, d.Value);
            return;
        }
        if (Core.M == 0) {
            Put(d.Key, d.Value);
            return;
        }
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

    void ChooseRise(string s, int o) {
        int n = s == "group" ? groups.Count : s == "who" ? 4 : 2;
        if (o >= n && o != 3) return;
        bool skip = o >= n;
        done.Add(new KeyValuePair<string, int>(s, skip ? -1 : s == "group" ? map.Marks : s == "who" ? chr : saw.Parts[s[1] - '0']));
        if (skip) {
            skipped.Add(s);
            Marked();
        } else PutRise(s, s == "group" ? groups[o].Set : o);
    }

    void PutRise(string s, int v) {
        if (s == "group")
            PutSpawns(v);
        else if (s == "who") {
            chr = v;
            One(chT, chr);
        } else saw.Parts[s[1] - '0'] = v;
        ShowSaw();
        Marked();
    }

    void ShowRiseKeys() {
        if (partT == null || chT == null || chT[0] == null || groupT == null) return;
        string s = markVk.All(k => k == 0) ? "" : NextStep();
        Action<Tog, string> put = (t, x) => {
            x = Cut(t, x);
            if (t.Text != x) t.Text = x;
        };
        for (int i = 0; i < 4; i++) {
            string t = (s == "who" ? Short3(markVk[i]) : "") + People[i];
            if (chT[i].Text != t) chT[i].Text = t;
        }
        for (int i = 0; i < groups.Count; i++) {
            put(groupT[i], (s == "group" ? Short3(markVk[i]) : "") + groups[i].Title(i));
            groupT[i].Set(map.Marks == groups[i].Set);
        }
        for (int i = 0; i < 7; i++)
            for (int k = 0; k < 2; k++) put(partT[i][k], (s == "p" + i ? Short3(markVk[k]) : "") + SpotText(i, k));
        if (lKeys == null) return;
        string four = markVk[3] == 0 ? "" : KeyName(markVk[3]);
        string back = done.Count > 0 && four != "" ? "\nHold " + four + " to go back." : "";
        bool can = s != "" && s != "who" && !(s == "group" && groups.Count > 3) && four != "";
        lKeys.Text = !hasPress ? "After a restart they mark " + (groups.Count > 0 ? "your spawn group, " : "") + "who you are and then these parts."
            + (groups.Count > 0 ? "" : " For your spawn, make groups first.") : s == "" ? (markVk.All(k => k == 0) ? ""
            : "Every part is marked, skipped or assumed." + back) : "Next with your keys: " + StepName(s).Replace("Who", "who") + "."
            + (can ? " " + four + " skips it." : "") + back;
    }

    // Buried: one thing marked or, with -1, taken back
    void Put(string s, int v) {
        if (s == "drop")
            saw.Drop = v;
        else if (s == "who") {
            chr = v;
            One(chT, chr);
        } else {
            map.Set(v);
            map.Invalidate();
        }
        ShowSaw();
        Marked();
    }

    // the four keys and what comes next, on the Mob of the Dead page
    void MobKeys(Control p, int y) {
        L(p, "Marking keys, while the game is in front", 14, y, 338, 18, 9, Pal.Dim, false);
        markB = new KeyButton[4];
        for (int i = 0; i < 4; i++) {
            markB[i] = KeyB(p, i + 1, 14 + 86 * i, y + 18, 82, 26);
            markB[i].Font = new Font("Segoe UI", 8.25f);
        }
        lKeys = L(p, "", 14, y + 48, 340, 34, 8.5f, Pal.Dim, false);
        ShowKeyBoxes();
    }

    void ShowMobKeys() {
        if (chT == null || chT[0] == null) return;
        string s = NextStep();
        for (int i = 0; i < 4; i++) {
            string t = (s == "who" ? Short3(markVk[i]) : "") + People[i];
            if (chT[i].Text != t) chT[i].Text = t;
        }
        ShowDrops();
        if (lKeys == null) return;
        string back = done.Count > 0 && markVk[3] != 0 ? "\nHold " + KeyName(markVk[3]) + " to take the last one back." : "";
        lKeys.Text = !hasPress ? "After a restart they mark who you are, then your first two drops." : s == ""
            ? "Character and both drops are marked." + back : "Next with your keys: " + StepName(s).ToLower() + "." + back;
    }

    void ShowKeys() {
        if (Core.M == 0) {
            ShowHalf();
            return;
        }
        if (Core.DR) {
            ShowRiseKeys();
            return;
        }
        if (Core.M == 3) {
            ShowMobKeys();
            return;
        }
        if (Core.M == 4) {
            ShowBus();
            return;
        }
        if (lKeys == null) return;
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
            int at = Array.IndexOf(StepPlaces(k), x.V);
            string t = MarkText(k, x.V);
            Hint(x, Def.Items[x.Item].At == null ? "" : Nice(Def.Items[x.Item].Long[x.V]));
            if (s == k && at < 5) t = (k == "drop" ? Short3(markVk[at]).Replace(":", "") : Short3(markVk[at])) + t;
            if (x.Text != t) {
                x.Text = t;
                x.Invalidate();
            }
        }
        if (!hasPress) {
            lKeys.Text = vk == 0 ? "" : "Load Origins solo, then restart it with " + KeyName(vk) + ".";
            return;
        }
        string four = markVk[3] == 0 ? "" : KeyName(markVk[3]);
        lKeys.Text = s == "" ? "Click anything else you find, or add more marks."
            + (done.Count > 0 && four != "" ? "\nHold " + four + " to go back." : "") : "Next with your keys: "
            + (s == "spawn2" ? "which of the two spots?\n" + Short3(markVk[0]) + "nearer the box ("
            + (One1(map.Marks & -map.Marks) + 1) + "), " + Short3(markVk[1]) + "farther (" + (One1(map.Marks & -map.Marks) + 2)
            + ")." : s == "spawn" ? "the side you spawned on." : StepName(s).ToLower() + ".")
            + (s == "who" || s == "spawn" || four == "" ? "" : s != "drop" ? " " + four + " skips it."
            : marks[marks.Length - 1] != "drop" ? " It can't be skipped." : "")
            + (done.Count > 0 && four != "" ? "\nHold " + four + " to go back." : "");
    }

    // Key 4 counts when it is let go, because holding it for half a second takes the last
    // mark back
    class Hold {
        public bool[] Down = { true, true, true, true, true };
        public uint At;
        public bool Undone = true;

        // nothing counts until every key has been let go once
        public void Rest() {
            for (int i = 0; i < Down.Length; i++) Down[i] = true;
            Undone = true;
        }
    }

    void WatchMarks(uint t, Func<int, bool> pressed, Hold z) {
        var v = markVk;
        for (int i = 0; i < v.Length; i++) {
            if (i >= KeyCount) {
                z.Down[i] = true;
                continue;
            }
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
}
