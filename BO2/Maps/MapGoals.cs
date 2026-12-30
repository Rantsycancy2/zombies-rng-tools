// Timer goals on Origins, Mob of the Dead and TranZit.

using System;
using System.IO;
using System.Linq;

// ---- Origins, Mob of the Dead and TranZit: one page and one timer page for all of them, filled from the data in the Maps folder
// ----
public partial class MapDef {
    // the walkable squares, with one-square holes closed so that the ground reads as rooms and not as dots. For drawing only
    public bool Floor2(int x, int y) {
        return Ground(x, y) || Ground(x - 1, y) && Ground(x + 1, y) || Ground(x, y - 1) && Ground(x, y + 1)
            || Ground(x - 1, y - 1) && Ground(x + 1, y + 1) || Ground(x - 1, y + 1) && Ground(x + 1, y - 1);
    }

    public static Goal ReadGoal(string[] q) {
        int k = q.Length == 5 ? Array.FindIndex(All, x => x != null && x.File == q[1]) : -1;
        if (k < 0) return null;
        var g = global::Goal.For(k);
        g.Masks = Unpack(All[k], q[4]);
        return int.TryParse(q[2], out g.Spawns) && g.Spawns >= 0 && g.Spawns < 1 << All[k].Spawns.Length
            && int.TryParse(q[3], out g.Char) && g.Char >= -1 && g.Char < 4 && g.Masks != null ? g : null;
    }

    // a wished first drop has to come for sure, unless it is one that can't always drop
    bool Wish(Out o, int[] masks) {
        for (int i = 0; i < masks.Length; i++)
            if (masks[i] != 0 && (1 << o.Val[i] & masks[i]) == 0 && (i != DropItem || (o.Can & masks[i] & Maybe) == 0))
                return false;
        return true;
    }

    int maybe = -1;

    int Maybe {
        get {
            if (maybe < 0)
                maybe = Enumerable.Range(0, Items[DropItem].Long.Length)
                    .Where(k => May[Array.IndexOf(Deck, Items[DropItem].Long[k])] == '?').Sum(k => 1 << k);
            return maybe;
        }
    }

    static bool Starts2(Goal g, Out o) {
        return (g.Spawns == 0 || (g.Spawns >> o.Spawn & 1) == 1) && (g.Char < 0 || g.Char == o.Char);
    }

    public bool Meets(Goal g, Out o) { return Starts2(g, o) && Wish(o, g.Masks); }

    // which of the next n seeds give the goal, with every join timing in "joins" (one bit each)
    public bool[] Scan(Goal g, int joins, uint from, int n) {
        var o = new Out(this);
        var h = new bool[n];
        bool any = g.Masks.Any(x => x != 0), start = g.Spawns != 0 || g.Char >= 0;
        for (int i = 0; i < n; i++) {
            uint T = unchecked(from + (uint)i);
            bool ok = true, done = false;
            for (int j = 0; j < Joins && ok; j++) {
                if ((joins >> j & 1) == 0) continue;
                if (start) {
                    Start(T, j, o);
                    ok = Starts2(g, o);
                }
                if (ok && any && (!done || Moves)) {
                    Rest(T, j, o);
                    ok = Wish(o, g.Masks);
                    done = true;
                }
            }
            h[i] = ok;
        }
        return h;
    }
}
