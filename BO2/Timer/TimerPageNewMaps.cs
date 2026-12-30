// The parts of the timer page that belong to Origins, Mob of the Dead and TranZit.

using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    // ---- the timer page
    void WantMap(Panel p) {
        L(p, "Spawns that are fine (none marked = any)", 14, 0, 300, 18, 9, Pal.Dim, false);
        var s = new SpawnMap();
        s.SetBounds(14, 20, 300, 200);
        s.Changed = delegate {
            G.Spawns = s.Marks;
            Wish();
        };
        p.Controls.Add(s);
        wantMap = s;
        L(p, "Character (click again for any)", 328, 0, 180, 18, 9, Pal.Dim, false);
        wantChr = new Tog[4];
        for (int i = 0; i < 4; i++) {
            int q = i;
            wantChr[i] = T(p, People[i], 328 + 91 * (i % 2), 20 + 31 * (i / 2), 87, 28, delegate {
                G.Char = G.Char == q ? -1 : q;
                Wish();
            });
        }
        tRule = T(p, "Also meet my restart rule", 328, 90, 178, 26, delegate {
            withRule = !withRule;
            Wish();
        });
        lRuled = L(p, "", 328, 118, 180, 66, 8.25f, Pal.Dim, false);
        T(p, "Clear all", 328, 192, 178, 28, Clear);
        L(p, "Places that are fine (click to choose)", 14, 230, 300, 18, 9, Pal.Dim, false);
        wishT = new Tog[Def.Items.Count];
        int y = MarkGrid(p, wishT, i => (Def.Items[i].Has('q') || Def.Items[i].Has('m')) && !Def.Items[i].Has('s'), 14, 250, 492,
            3, 28, 1);
        if (Def.Joins > 1)
            L(p,
                "The game has two possible join timings here. Until your own runs show which one yours uses, only seeds that give all of this with both count as good.",
                14, y + 4, 492, 34, 8.25f, Pal.Dim, false);
    }

    void GotNew(Panel p) {
        map = new SpawnMap();
        GotMap(p, 282, 190);
        Who(p, 0, 95, 32, 312);
        Expects(p, 312, 86, 194, false);
        tAdd = T(p, "Add run to calibration", 312, 176, 130, 26, SaveCal);
        tAdd.BackColor = Pal.Good;
        tUndo = T(p, "Undo last", 445, 176, 61, 26, Undo);
        tAdd.Font = tUndo.Font = new Font("Segoe UI", 8.25f);
        lDelay = L(p, "", 312, 206, 194, 70, 8.25f, Pal.Tx, false);
        lOne = L(p, "", 14, 214, 288, 48, 8.25f, Pal.Tx, false);
        lFit = L(p, "", 14, 264, 288, 18, 9, Pal.Tx, false);
        lAssumed = L(p, "Assumed from your rule:", 14, 286, 152, 18, 8.5f, Pal.Guess, false);
        RuleButtons(p, 172, 284, 165, 21);
        markT = new Tog[Def.Items.Count];
        MarkGrid(p, markT, i => Def.Items[i].Has('q') || Def.Items[i].Has('m'), 14, 309, 492, 3, 20, 0);
        lCal = L(p, "", 14, 491, 492, 29, 8.25f, orange, false);
        Picker(pWant.Parent, 6, 138, 508, 522);
    }

    void ShowGoalNew() {
        filling = true;
        var g = G;
        wantMap.Marks = g.Spawns;
        wantMap.Invalidate();
        One(wantChr, g.Char);
        tRule.Enabled = HasRule;
        tRule.Set(Ruled);
        string cl = ClashNew;
        lRuled.ForeColor = cl != "" ? orange : Pal.Dim;
        lRuled.Text = !HasRule ? "No rule set. You set it on the normal page." : cl != "" ? cl
            + ": your rule and what you picked below don't agree." : RuleTextNew.Replace("  ", "\n");
        for (int i = 0; i < wishT.Length; i++)
            if (wishT[i] != null) {
                wishT[i].Text = Cut(wishT[i], Def.Items[i].Label
                    + (g.Masks[i] == 0 ? "" : ": " + MaskText(Def.Items[i], g.Masks[i], Def.Allowed(i)).TrimEnd('?')));
                wishT[i].Set(g.Masks[i] != 0);
            }
        filling = false;
    }
}
