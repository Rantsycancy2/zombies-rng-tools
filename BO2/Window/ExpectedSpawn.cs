// The spawn and character to expect before anything is marked.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    void Expects(Panel p, int x, int y, int w, bool side) {
        lExp = L(p, "", x, y, w - (side ? 142 : 0), 17, side ? 9 : 8.25f, Pal.Dim, false);
        lPair = L(p, "", x, y + (side ? 17 : 15), w - (side ? 142 : 0), side ? 20 : 18, side ? 10.5f : 9.5f, Pal.Guess, true);
        lOther = L(p, "", x, y + (side ? 38 : 33), w, side ? 17 : 29, 8.25f, Pal.Dim, false);
        tYes = T(p, "Yes, that's what I got", side ? x + w - 138 : x, side ? y + 3 : y + 63, side ? 138 : w, side ? 30 : 23,
            delegate {
            if (pairs.Count == 0) return;
            int k = pairs[0].Key;
            map.Set(k / 4);
            chr = k % 4;
            One(chT, chr);
            Solve();
        });
        tYes.Font = new Font("Segoe UI", 8.5f);
        tYes.Visible = false;
    }

    void ShowExpected() {
        if (lExp == null) return;
        if (Core.M > 1) {
            ExpectedNew();
            return;
        }
        var m = (RiseMap)map;
        var t = Learned(false);
        var w = new Dictionary<int, double>();
        double tot = 0;
        Action<int, double> add = (k, v) => {
            double o;
            w.TryGetValue(k, out o);
            w[k] = o + v;
            tot += v;
        };
        bool ready = Ready(t);
        if (hasPress && ready && (m.Pick < 0 || chr < 0)) {
            if (cands.Count > 0)
                foreach (var c in cands) add(4 * c.S.Spawn + c.S.Char, c.W);
            else if (!Entered) {
                var pk = new Peek(shift);
                for (int d = from; d <= to; d++) {
                    pk.Read(unchecked(press + (uint)d));
                    add(4 * pk.Spawn + pk.Char, t.Next[d - Timing.Lo] + 1e-12);
                }
            }
        }
        pairs = w.OrderByDescending(x => x.Value).Select(x => new KeyValuePair<int, double>(x.Key, x.Value / tot)).ToList();
        bool on = pairs.Count > 0;
        int best = on ? pairs[0].Key : -1;
        string or = Timed ? "\n" : "   ";
        lExp.Text = !on ? "" : Found ? "Only match. Expect:" : "If you keep this one, expect:";
        lPair.Text = on ? PairName(best) + (Found ? "" : "  " + Pc(pairs[0].Value)) : "";
        tYes.Visible = on;
        lOther.Text = !on ? (!ready ? (m.Pick >= 0 && chr >= 0 && hasPress ? ""
            : "Expected spawn: needs your restart delay first (3 to 5 runs).") : hasPress ? ""
            : "After a restart, your likely spawn and character show here.") : pairs[0].Value > 0.75 ? ""
            : string.Join(or, pairs.Skip(1).Take(2).Where(x => x.Value >= 0.03)
            .Select(x => "or " + PairName(x.Key).ToLower().Replace(Core.Chars[x.Key % 4].ToLower(), Core.Chars[x.Key % 4]) + "  "
            + Pc(x.Value)).ToArray());
        m.Expect = on && m.Pick < 0 ? best / 4 : -1;
        m.Invalidate();
        for (int i = 0; i < 4; i++) chT[i].Frame(on && chr < 0 && i == best % 4);
    }
}
