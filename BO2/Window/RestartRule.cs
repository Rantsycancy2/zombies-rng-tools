// The "I restart unless" rule.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

public partial class Helper {
    Tog[] viewT, limT;
    TowerPanel tower;
    Label lTower, lNote, lPower;
    Label[] lSpot;
    readonly Color orange = Color.FromArgb(240, 160, 70);
    bool GoodRise(SeedInfo s) { return Rise.OnPower(s).Length < limit; }

    // ---- what you really saw, and learning the restart delay from it ----
    List<Seen> cals = new List<Seen>();
    Seen saw = new Seen();
    Tog[][] partT;
    Tog[] dropT;
    Tog tClear, tUndo, tAdd;
    Label lCal, lOne;
    bool pinned, marking;
    readonly Dictionary<string, Timing> learned = new Dictionary<string, Timing>();
    // the first drop was a Carpenter or Fire Sale, so the other four all come one later
    bool Extra1 { get { return saw.Drop > 3; } }

    // ---- the spawn and character to expect, before you have seen them: the likeliest seeds, those with the same pair taken
    // together. Only a prediction, never counted as seen
    // key: 4 * spawn + character
    Label lExp, lPair, lOther;
    Tog tYes;
    List<KeyValuePair<int, double>> pairs = new List<KeyValuePair<int, double>>();
    static string PairName(int k) { return "Spawn " + (k / 4 + 1) + ", " + People[k % 4]; }

    // ---- your restart rule: parts that must, or must not, be in the spawn room. You restart every game that breaks it, so in
    // the others these parts are known without a click.
    // An assumed part is never used to learn the restart delay; "These are right" turns it into one you marked
    // the parts that can be in the spawn room, and which of their two spots that is. RuleRow: in the order of the part list. The
    // bellows came last, so older files leave them out
    static readonly int[] RulePart = { 0, 2, 3, 1 }, RuleSpot = { 0, 0, 1, 1 }, RuleRow = { 0, 3, 1, 2 };
    // rule: 1 = must be in spawn, 0 = must not, -1 = any. ruleOff: "Not true this game". ruleMiss: no seed fits with it
    int[] rule = { -1, -1, -1, -1 };
    bool ruleOff, ruleMiss, withRule = true;
    Label lComp, lRule, lOdds, lAssumed;
    Tog tOff, tRight;
    Panel pRule;
    Tog[][] ruleT;
    bool HasRule { get { return Core.M > 1 ? Rule.Any(x => x != 0) : rule.Any(x => x >= 0); } }
    int Needs(int i) { return rule[i] == 1 ? RuleSpot[i] : 1 - RuleSpot[i]; }
    bool Assumed(int i) { return Core.DR && hasPress && !ruleOff && !ruleMiss && rule[i] >= 0 && saw.Parts[RulePart[i]] < 0; }
    bool Assuming { get { return Core.M > 1 ? Rule.Where((x, i) => AssumedNew(i)).Any() : RuleRow.Any(Assumed); } }

    // the parts you marked that break the rule
    string Broken {
        get {
            return Core.M > 1 ? BrokenNew : !Core.DR || ruleOff ? ""
                : string.Join(", ", RuleRow.Where(i => rule[i] >= 0 && saw.Parts[RulePart[i]] >= 0
                && saw.Parts[RulePart[i]] != Needs(i))
                .Select(i => Rise.PartNames[RulePart[i]].ToLower() + (rule[i] == 1 ? " not in spawn" : " in spawn")).ToArray());
        }
    }

    string RuleText {
        get {
            if (Core.M > 1) return RuleTextNew;
            Func<int, string> n = v => string.Join(", ",
                RuleRow.Where(i => rule[i] == v).Select(i => Rise.PartNames[RulePart[i]].ToLower()).ToArray());
            string a = n(1), b = n(0);
            return (a == "" ? "" : "In spawn: " + a + ".") + (a != "" && b != "" ? "  " : "")
                + (b == "" ? "" : "Not in spawn: " + b + ".");
        }
    }

    void ReadRule(string s) {
        if (s.Length != 3 && s.Length != 4 || s.Any(c => "-01".IndexOf(c) < 0)) return;
        for (int i = 0; i < s.Length; i++) rule[i] = "-01".IndexOf(s[i]) - 1;
    }

    void RuleButtons(Panel p, int x, int y, int w, int h) {
        tOff = T(p, "Not true this game", x, y, w, h, delegate {
            ruleOff = true;
            Marked();
        });
        tRight = T(p, "These are right", x + w + 4, y, w, h, delegate {
            if (Core.M > 1)
                ConfirmNew();
            else
                for (int i = 0; i < 4; i++)
                    if (Assumed(i)) saw.Parts[RulePart[i]] = Needs(i);
            Marked();
        });
        foreach (var t in new[] { tOff, tRight }) {
            t.Font = new Font("Segoe UI", 8.5f);
            t.Visible = false;
        }
    }

    void RuleRows(Panel b) {
        L(b, "I also restart unless these parts are right", 14, 554, 260, 18, 9, Pal.Dim, false);
        T(b, "Change", 280, 551, 72, 21, delegate {
            pRule.Visible = !pRule.Visible;
            if (pRule.Visible) pRule.BringToFront();
        });
        lRule = L(b, "", 14, 574, 338, 18, 9, Pal.Tx, false);
        RuleButtons(b, 14, 594, 167, 25);
        pRule = new Panel { BackColor = Pal.Bg, Visible = false };
        pRule.SetBounds(6, 116, 354, 382);
        b.Controls.Add(pRule);
        L(pRule, "I restart unless", 12, 10, 300, 24, 11.5f, Pal.Tx, true);
        L(pRule,
            "After each restart the tool then takes these parts as known, which narrows your seed at once. What you mark yourself always wins.",
            12, 36, 330, 50, 9, Pal.Dim, false);
        ruleT = new Tog[4][];
        string[] at = { "by the door", "by the lift", "at Olympia", "on the stairs" };
        for (int row = 0; row < 4; row++) {
            int i = RuleRow[row], q = i, y = 86 + 56 * row;
            L(pRule, Rise.PartNames[RulePart[i]] + "  (" + at[i] + ")", 12, y, 320, 20, 9.5f, Pal.Tx, false);
            ruleT[i] = new Tog[3];
            for (int k = 0; k < 3; k++) {
                int v = k == 0 ? -1 : 2 - k;
                ruleT[i][k] = T(pRule, k == 0 ? "Any" : k == 1 ? "Must be in spawn" : "Must not be in spawn", k == 0 ? 12 : k == 1
                    ? 76 : 206, y + 21, k == 0 ? 60 : k == 1 ? 126 : 136, 27, delegate {
                    rule[q] = v;
                    ruleOff = false;
                    Save();
                    ShowRule();
                    Marked();
                    ShowSaw();
                });
                ruleT[i][k].Font = new Font("Segoe UI", 8.5f);
            }
        }
        lOdds = L(pRule, "", 12, 314, 330, 20, 9, Pal.Tx, false);
        T(pRule, "Done", 12, 340, 330, 30, delegate { pRule.Visible = false; });
    }

    void ShowRule() {
        if (Timed) {
            ShowGoal();
            return;
        }
        if (Core.M > 1) {
            ShowRuleNew();
            return;
        }
        int n = rule.Count(x => x >= 0);
        lRule.Text = n == 0 ? "No rule set for parts in spawn." : RuleText;
        for (int i = 0; i < 4; i++) One(ruleT[i], rule[i] < 0 ? 0 : 2 - rule[i]);
        lOdds.Text = n == 0 ? "Every restart passes." : "About 1 in " + (1 << n) + " random restarts pass ("
            + (100.0 / (1 << n)).ToString("0.#", CultureInfo.InvariantCulture) + "%).";
    }

    void Tell(string t) { if (lCal != null) lCal.Text = t; }

    // ---- which runs teach which map. A map with 5 runs of its own uses only those; with fewer it uses the others' runs too. A
    // map that is not checked in the game yet never lends
    int Own { get { return cals.Count(x => x.Map == Core.M && (Core.DR || x.Exact > -1000)) + (Core.M > 0 ? 0 : delays.Count); } }
    bool Alone { get { return Own >= 5; } }
    const int Wide = 150;
    bool Settled(Timing t) { return t != null && t.Sure >= 0.8 && Used(false).Count + Typed(false).Count > 2; }
    static string UndoText { get { return Core.M > 1 ? "Undo last run" : Core.DR ? "Undo last Die Rise" : "Undo last Buried"; } }

    void ReadRuleNew(string l) {
        var q = l.Split(' ');
        int k = Array.IndexOf(Files, q[0]);
        if (k < 2 || q.Length != 2) return;
        var r = MapDef.Unpack(MapDef.All[k], q[1]);
        if (r != null) rules[k] = r;
    }

    IEnumerable<string> RuleLines() {
        for (int k = 2; k < rules.Length; k++)
            if (rules[k].Any(x => x != 0)) yield return "rule_" + Files[k] + " " + MapDef.Pack(MapDef.All[k], rules[k]);
    }

    void ConfirmNew() {
        for (int i = 0; i < Rule.Length; i++)
            if (AssumedNew(i)) saw.Marks[i] = Rule[i];
    }

    string BrokenNew {
        get {
            return ruleOff ? "" : string.Join(", ",
                Enumerable.Range(0, Rule.Length).Where(i => Rule[i] != 0 && saw.Marks[i] != 0 && (saw.Marks[i] & Rule[i]) == 0)
                .Select(i => Def.Items[i].Label.ToLower() + " "
                + MaskText(Def.Items[i], saw.Marks[i], Def.Allowed(i)).TrimEnd('?')).ToArray());
        }
    }

    string RuleTextNew {
        get {
            return string.Join("  ", Enumerable.Range(0, Rule.Length).Where(i => Rule[i] != 0)
                .Select(i => Def.Items[i].Label + ": " + MaskText(Def.Items[i], Rule[i], Def.Allowed(i)).TrimEnd('?') + ".")
                .ToArray());
        }
    }

    Goal WantNew {
        get {
            var g = Goal.For(Mi);
            g.Spawns = G.Spawns;
            g.Char = G.Char;
            for (int i = 0; i < Rule.Length; i++)
                g.Masks[i] = Rule[i] == 0 || (Rule[i] & G.Masks[i]) == 0 && G.Masks[i] != 0 ? G.Masks[i] : G.Masks[i] == 0
                    ? Rule[i] : Rule[i] & G.Masks[i];
            return g;
        }
    }

    string ClashNew {
        get {
            return !Ruled ? "" : string.Join(", ",
                Enumerable.Range(0, Rule.Length).Where(i => Rule[i] != 0 && G.Masks[i] != 0 && (Rule[i] & G.Masks[i]) == 0)
                .Select(i => Def.Items[i].Label).ToArray());
        }
    }

    void ShowRuleNew() {
        if (ruleB == null) return;
        double p = 1;
        for (int i = 0; i < ruleB.Length; i++) {
            int all = Def.Allowed(i);
            if (ruleB[i] == null) continue;
            ruleB[i].Text = Cut(ruleB[i], Def.Items[i].Label + ":  "
                + (Rule[i] == 0 ? "any" : MaskText(Def.Items[i], Rule[i], all).TrimEnd('?')));
            ruleB[i].Set(Rule[i] != 0);
            if (Rule[i] != 0)
                p *= Enumerable.Range(0, 31).Count(k => (Rule[i] >> k & 1) == 1) / (double)Enumerable.Range(0, 31)
                    .Count(k => (all >> k & 1) == 1);
        }
        lRule.Text = HasRule ? RuleTextNew : "No rule set.";
        lOdds.Text = !HasRule ? "Every restart passes." : "About 1 in " + (1 / p).ToString("0.#", CultureInfo.InvariantCulture)
            + " random restarts pass.";
    }
}
