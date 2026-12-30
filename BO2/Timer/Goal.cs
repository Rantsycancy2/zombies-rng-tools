// What the restart timer aims for, and quick rolls to test it.

using System;
using System.IO;
using System.Linq;

// ---- the restart timer: what you want, the exact millisecond to press for it, and what that press gives ----
public class Goal {
    // Spawns: a bit for every spawn that is fine, 0 = all. Signs: a bit for every sign to avoid. -1 = any
    public bool Rise;
    public int Spawns, Char = -1, Max = 3, Signs, Maze = -1, Box = -1;
    // Order: the tower on Die Rise (places in Rise.Legs), the four usual drops on Buried (places in Core.Droppable)
    public int[] Order = { -1, -1, -1, -1 }, Parts = { -1, -1, -1, -1, -1, -1, -1 };
    // on the maps from the Maps folder: which map, and for every item one bit for each place that is fine, 0 = all
    public int New;
    public int[] Masks;

    public static Goal For(int map) {
        return map < 2 ? new Goal { Rise = map == 1 } : new Goal { New = map, Masks = new int[MapDef.All[map].Items.Count] };
    }

    public bool Empty {
        get {
            return (Masks == null || Masks.All(x => x == 0)) && Spawns == 0 && Char < 0 && Max > 2 && Signs == 0 && Maze < 0
                && Box < 0 && Order.All(x => x < 0) && Parts.All(x => x < 0);
        }
    }

    public bool Meets(Quick q) {
        if (Spawns != 0 && (Spawns >> q.Spawn & 1) == 0 || Char >= 0 && Char != q.Char) return false;
        for (int i = 0; i < 4; i++)
            if (Order[i] >= 0 && Order[i] != q.Order[i]) return false;
        if (!Rise) return (Signs & q.Signs) == 0 && (Maze < 0 || Maze == q.Maze) && (Box < 0 || Box == q.Box);
        for (int i = 0; i < 7; i++)
            if (Parts[i] >= 0 && Parts[i] != q.Parts[i]) return false;
        return q.Power <= Max;
    }

    // each value can only be in one place
    public void SetOrder(int at, int v) {
        if (v >= 0)
            for (int i = 0; i < 4; i++)
                if (Order[i] == v) Order[i] = -1;
        Order[at] = v;
    }

    static string Pack(int[] a) { return string.Concat(a.Select(x => x < 0 ? "-" : x.ToString()).ToArray()); }

    static bool Read(string s, int[] a, int top) {
        if (s.Length != a.Length) return false;
        for (int i = 0; i < a.Length; i++) {
            int v = "-0123456789".IndexOf(s[i]) - 1;
            if (v < -1 || v >= top) return false;
            a[i] = v;
        }
        return true;
    }

    // one line in the timer's settings file for each map
    public override string ToString() {
        return New > 1 ? "goal " + MapDef.All[New].File + " " + Spawns + " " + Char + " " + MapDef.Pack(MapDef.All[New], Masks)
            : Rise ? "rise " + Max + " " + Pack(Order) + " " + Pack(Parts) + " " + Spawns : "buried " + Spawns + " " + Char + " "
            + Pack(Order) + " " + Signs + " " + Maze + " " + Box;
    }

    public static Goal Parse(string line) {
        var q = line.Split(' ');
        if (q[0] == "goal") return MapDef.ReadGoal(q);
        var g = new Goal { Rise = q[0] == "rise" };
        if (g.Rise)
            return q.Length == 5 && int.TryParse(q[1], out g.Max) && g.Max >= 0 && g.Max < 4 && Read(q[2], g.Order, 4)
                && Read(q[3], g.Parts, 2) && int.TryParse(q[4], out g.Spawns) && g.Spawns >= 0 && g.Spawns < 1 << 19 ? g : null;
        return q[0] == "buried" && q.Length == 7 && int.TryParse(q[1], out g.Spawns) && g.Spawns >= 0 && g.Spawns < 1 << 10
            && int.TryParse(q[2], out g.Char) && g.Char >= -1 && g.Char < 4 && Read(q[3], g.Order, 4)
            && int.TryParse(q[4], out g.Signs) && g.Signs >= 0 && g.Signs < 32 && int.TryParse(q[5], out g.Maze) && g.Maze >= -1
            && g.Maze < 6 && int.TryParse(q[6], out g.Box) && g.Box >= -1 && g.Box < 4 ? g : null;
    }
}

// Everything a goal can ask for, straight from a seed: the same rolls as Core.Load / Rise.Load and Begin, but quick enough for
// the next 15 minutes of seeds
public class Quick {
    readonly bool rise;
    readonly int ticks;
    readonly Peek p;
    readonly uint mul = 1, add = 0;
    readonly int[] box = new int[7], deck = new int[10], maze = new int[6], sign = new int[5], at = new int[10], who = new int[4];
    static readonly int[] Side = { 2, 1, 1, 2, 2, 2, 2, 1, 1, 1 };
    public int Spawn, Char, Signs, Maze, Box, Power;
    public readonly int[] Order = new int[4], Parts = new int[7];

    public Quick(bool rise, int ticks) {
        this.rise = rise;
        this.ticks = ticks;
        if (rise) p = new Peek(ticks);
        unchecked {
            for (int i = 0; i < 35; i++) {
                add = add * 0x343FDu + 0x269EC3u;
                mul *= 0x343FDu;
            }
        }
    }

    static int I(ref uint s, int k) {
        unchecked { s = s * 0x343FDu + 0x269EC3u; }
        return (int)(((s >> 17) * k) >> 15);
    }

    static void Mix(int[] l, ref uint s, bool fill) {
        if (fill)
            for (int i = 0; i < l.Length; i++) l[i] = i;
        for (int i = 0; i < l.Length; i++) {
            int j = I(ref s, l.Length), t = l[i];
            l[i] = l[j];
            l[j] = t;
        }
    }

    public Quick Read(uint T) {
        uint s;
        if (rise) {
            p.Read(T);
            Spawn = p.Spawn;
            Char = p.Char;
            for (int i = 0; i < 7; i++) Parts[i] = p.Parts[i];
            Power = (Parts[4] == 0 ? 1 : 0) + (Parts[5] == 0 ? 1 : 0) + (Parts[6] == 1 ? 1 : 0);
            unchecked { s = T * mul + add; }
            Mix(Order, ref s, true);
            return this;
        }
        s = T;
        I(ref s, 1);
        Mix(box, ref s, true);
        Box = -1;
        bool past = false;
        foreach (int x in box) {
            if (x == 6)
                past = true;
            else if (past && x < 4) {
                Box = x;
                break;
            }
        }
        for (int i = 0; i < 6; i++) I(ref s, 1);
        Mix(deck, ref s, true);
        Mix(deck, ref s, false);
        int n = 0;
        foreach (int x in deck)
            if (x < 4) Order[n++] = x;
        Mix(maze, ref s, true);
        Maze = maze[1];
        for (int i = 0; i < 5; i++) sign[i] = 4 - i;
        Mix(sign, ref s, false);
        Signs = 1 << sign[3] | 1 << sign[4] | 1 << sign[0];
        for (int i = 0; i < 6 + ticks; i++) I(ref s, 1);
        Mix(at, ref s, true);
        int side = I(ref s, 100) > 50 ? 1 : 2;
        Spawn = -1;
        foreach (int x in at)
            if (Side[x] == side) {
                Spawn = x;
                break;
            }
        Mix(who, ref s, true);
        Char = who[0];
        return this;
    }
}
