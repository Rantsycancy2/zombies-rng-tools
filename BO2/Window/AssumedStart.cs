// The start that Mob of the Dead and Buried (on its half map) take for granted: the spawns, and on Mob the key side, you always wait for.

using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;

public partial class Helper {
    // an older version's setting for one assumed spawn. It does nothing now, but stays in the file
    int[] assume = new int[Files.Length];
    // startOff: "Not this game". startUsed: something still rests on the assumption. startMiss: no usual delay gives such a start
    bool startOff, startUsed, startMiss;
    Label lStart, lAsk;
    Tog tStart;
    Panel pQuick, pDoor;
    Label lDoor;
    const int QuickTop = 368;
    static int TakeSpawns { get { return Core.M == 0 ? whole ? 0 : Core.Take : Core.M > 1 ? Def.Take : 0; } }
    static bool HasStart { get { return TakeSpawns != 0; } }
    bool TakeStart { get { return HasStart && hasPress && !startOff; } }
    bool TakenAt(int i) { return TakeStart && !startMiss && saw.Marks[i] == 0 && Def.TakeMarks[i] != 0; }

    // what you marked, plus the assumed start. Your own marks always win. It is never saved with a run
    Seen WithStart(Seen s) {
        if (!TakeStart) return s;
        var q = s.Copy();
        if (q.Spawns == 0) q.Spawns = TakeSpawns;
        for (int i = 0; q.Marks != null && i < q.Marks.Length; i++)
            if (q.Marks[i] == 0) q.Marks[i] = Def.TakeMarks[i];
        return q;
    }

    // It only counts if one of the usual delays gives such a start. If they only fit without it, this most likely is another
    // start: then the page says so and doesn't look further out, because that would find a wrong seed. If they don't fit without
    // it either, the delay was unusual, and the search widens as on the other maps
    void CheckStart(Seen plain) {
        int tk = Core.M == 0 ? shift : 0;
        startMiss = TakeStart && Seeds(WithStart(plain), tk, from, to).Length == 0 && Seeds(plain, tk, from, to).Length > 0;
        startUsed = TakeStart && !startMiss
            && (plain.Spawns == 0 || plain.Marks != null && plain.Marks.Where((x, i) => x == 0 && Def.TakeMarks[i] != 0).Any());
    }

    static string SpotsText {
        get {
            var n = Enumerable.Range(0, 19).Where(i => (TakeSpawns >> i & 1) == 1).Select(i => "" + (i + 1)).ToArray();
            return "spawn " + string.Join(", ", n.Take(n.Length - 1).ToArray()) + " or " + n[n.Length - 1];
        }
    }

    static string SideText {
        get {
            int k = Def.Find("key");
            return MaskText(Def.Items[k], Def.TakeMarks[k], Def.Allowed(k));
        }
    }

    static string StartText { get { return Core.M == 0 ? SpotsText : SpotsText + " and the key on the " + SideText; } }

    void ShowStart() {
        if (lStart == null) {
            if (Core.M == 0) ShowHalf();
            return;
        }
        lStart.ForeColor = startMiss ? orange : startOff ? Pal.Dim : Pal.Guess;
        lStart.Text = startMiss ? "None of your usual delays gives your start here." : startOff
            ? "Nothing assumed this game. Mark your spawn." : "Assumes " + StartText + ".";
        tStart.Visible = hasPress;
        tStart.Text = startOff ? "Assume it again" : "Not this game";
        if (Core.M == 0) {
            ShowHalf();
            return;
        }
        bool ask = hasPress && startOff;
        if (pDoor != null) pDoor.Visible = !ask;
        if (lAsk != null) lAsk.Visible = ask;
        if (tClear != null) tClear.Visible = ask;
        map.Visible = ask;
        if (pQuick != null) Look.Put(pQuick, new Rectangle(0, ask ? 512 : QuickTop, 368, 81));
    }

    void StartButton(Control p, int x, int y, int w, int h) {
        tStart = T(p, "Not this game", x, y, w, h, delegate {
            startOff = !startOff;
            if (!startOff && (Core.M > 0 || map.Pick >= 0 && (Core.Take >> map.Pick & 1) == 0)) map.Set(-1);
            map.Invalidate();
            Marked();
        });
        tStart.Visible = false;
    }

    string StartDoubt { get { return "Right only for " + StartText + "."; } }
    string StartGone { get { return "Restart, or press Not this game and mark your spawn."; } }
}
