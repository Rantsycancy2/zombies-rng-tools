// The spawn and character to expect before anything is marked.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    void Expects(Panel p, int x, int y, int w) {
        lExp = L(p, "", x, y, w - 142, 17, 9, Pal.Dim, false);
        lPair = L(p, "", x, y + 17, w - 142, 20, 10.5f, Pal.Guess, true);
        lOther = L(p, "", x, y + 38, w, 17, 8.25f, Pal.Dim, false);
        tYes = T(p, "Yes, that's what I got", x + w - 138, y + 3, 138, 30,
            delegate {
            if (pairs.Count == 0) return;
            int k = pairs[0].Key;
            if (!TakeStart || map.Any) map.Set(k / 4);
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
        lExp.Text = !on ? "" : Found ? "Only match. Expect:" : "If you keep this one, expect:";
        lPair.Text = on ? PairName(best) + (Found ? "" : "  " + Pc(pairs[0].Value)) : "";
        tYes.Visible = on;
        lOther.Text = !on ? (!ready ? (m.Pick >= 0 && chr >= 0 && hasPress ? ""
            : "Expected spawn: needs your restart delay first (3 to 5 runs).") : hasPress ? ""
            : "After a restart, your likely spawn and character show here.") : pairs[0].Value > 0.75 ? ""
            : string.Join("   ", pairs.Skip(1).Take(2).Where(x => x.Value >= 0.03)
            .Select(x => "or " + PairName(x.Key).ToLower().Replace(Core.Chars[x.Key % 4].ToLower(), Core.Chars[x.Key % 4]) + "  "
            + Pc(x.Value)).ToArray());
        m.Expect = on && m.Pick < 0 ? best / 4 : -1;
        m.Invalidate();
        for (int i = 0; i < 4; i++) chT[i].Frame(on && chr < 0 && i == best % 4);
    }
}
