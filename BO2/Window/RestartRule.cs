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
    // bellows came last, so older files leave them out. The last three are the Sliquifier parts. Nothing is assumed of them any
    // more; the line an older version saved for them (rule2) does nothing, but stays in the file
    static readonly int[] RulePart = { 0, 2, 3, 1, 4, 5, 6 }, RuleSpot = { 0, 0, 1, 1, 0, 0, 1 }, RuleRow = { 0, 3, 1, 2, 4, 5, 6 };
    // rule: 1 = must be in spawn, 0 = must not, -1 = any. ruleOff: "Not true this game". ruleMiss: no seed fits with it
    int[] rule = { -1, -1, -1, -1, -1, -1, -1 };
    bool ruleOff, ruleMiss;
    Label lRule, lOdds;
    Tog tOff, tRight;
    Panel pRule;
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
                .Select(i => Rise.PartNames[RulePart[i]].ToLower() + (rule[i] == 1 ? " not " : " ") + PlaceOf(i)).ToArray());
        }
    }

    void ReadRule(string s, int at = 0) {
        if (s.Length != 3 && (s.Length != 4 || at > 0) || s.Any(c => "-01".IndexOf(c) < 0)) return;
        for (int i = 0; i < s.Length; i++) rule[at + i] = "-01".IndexOf(s[i]) - 1;
    }

    void RuleButtons(Panel p, int x, int y, int w, int h) {
        tOff = T(p, "Not true this game", x, y, w, h, delegate {
            ruleOff = true;
            Marked();
        });
        tRight = T(p, "These are right", x + w + 4, y, w, h, delegate {
            if (Core.M > 1)
                ConfirmNew();
            else {
                for (int i = 0; i < 7; i++)
                    if (Assumed(i)) saw.Parts[RulePart[i]] = Needs(i);
                ShowSaw();
            }
            Marked();
        });
        foreach (var t in new[] { tOff, tRight }) {
            t.Font = new Font("Segoe UI", 8.5f);
            t.Visible = false;
        }
    }

    // Die Rise: what the tool may assume of the four Trample Steam parts
    void RuleRows(Panel b, int y) {
        L(b, "Assume, restart if not", 14, y + 2, 138, 18, 9, Pal.Dim, false);
        RuleButtons(b, 154, y, 104, 21);
        Look.Put(tRight, new Rectangle(262, y, 90, 21));
        tOff.Font = tRight.Font = new Font("Segoe UI", 7.75f);
        assumeT = new Tog[4][];
        for (int row = 0; row < 4; row++) {
            int part = RulePart[RuleRow[row]], q = part, at = y + 24 + 23 * row;
            L(b, Rise.PartNames[part], 14, at + 1, 76, 20, 9f, Pal.Tx, false);
            assumeT[part] = new Tog[3];
            for (int k = 0; k < 3; k++) {
                int v = k - 1;
                assumeT[part][k] = T(b, k == 0 ? "Ask me" : AlwaysText(part, v), k == 0 ? 92 : 146 + 104 * v, at, k == 0 ? 50 : 102, 21,
                    delegate { SetRule(q, v); });
                assumeT[part][k].Font = new Font("Segoe UI", 7.75f);
            }
        }
    }

    void ShowRule() {
        if (Core.M > 1) {
            ShowRuleNew();
            return;
        }
        ShowAssume();
    }

    void Tell(string t) { if (lCal != null) lCal.Text = t; }

    // ---- which runs teach which map. A map with 5 runs of its own uses only those; with fewer it uses the others' runs too. A
    // map that is not checked in the game yet never lends
    int Own { get { return cals.Count(x => x.Map == Core.M && (Core.DR || x.Exact > -1000)) + (Core.M > 0 ? 0 : delays.Count); } }
    bool Alone { get { return Own >= 5; } }
    const int Wide = 150;
    bool Settled(Timing t) { return t != null && t.Sure >= 0.8 && Used(false).Count + Typed(false).Count > 2; }
    static string UndoText { get { return Core.M > 1 ? "Undo last run" : Core.DR ? "Undo last Die Rise" : "Undo last Buried"; } }

    // rules from an older version that no page shows any more: they do nothing, but stay in the file
    readonly List<string> unused = new List<string>();

    void ReadRuleNew(string l) {
        var q = l.Split(' ');
        int k = Array.IndexOf(Files, q[0]);
        if (k == 4) {
            unused.Add("rule_" + l);
            return;
        }
        if (k < 2 || q.Length != 2) return;
        var r = MapDef.Unpack(MapDef.All[k], q[1]);
        if (r == null) return;
        for (int i = 0; i < r.Length; i++)
            if (MapDef.All[k].TakeMarks[i] != 0) r[i] = 0;
        rules[k] = r;
    }

    IEnumerable<string> RuleLines() {
        for (int k = 2; k < 4; k++)
            if (rules[k].Any(x => x != 0)) yield return "rule_" + Files[k] + " " + MapDef.Pack(MapDef.All[k], rules[k]);
        foreach (var l in unused) yield return l;
    }

    void ConfirmNew() {
        for (int i = 0; i < Rule.Length; i++)
            if (AssumedNew(i)) {
                saw.Marks[i] = Rule[i];
                // on Origins a mark never works unseen
                if (Core.M == 2 && !marks.Contains(Def.Items[i].Key)) SetMarks(With(Def.Items[i].Key));
            }
    }

    string BrokenNew {
        get {
            return ruleOff || Core.M == 4 ? "" : string.Join(", ",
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
