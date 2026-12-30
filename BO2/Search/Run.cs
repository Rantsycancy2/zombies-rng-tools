// What was seen on one restart. It is also one saved run, one line in the settings file.

using System;
using System.IO;
using System.Linq;

public class Seen {
    // Map: as in Core.M. Marks: only on the maps from the Maps folder, for every item one bit for each place it could be, 0 = not
    // checked
    public int Map = 1;
    public bool Buried { get { return Map == 0; } set { Map = value ? 0 : 1; } }
    public int[] Marks;
    // which map it was; Drop: the first drop on Buried, a place in Core.FirstDrops; Exact: the delay of the one seed that fitted,
    // -1000 = more than one did
    public int Drop = -1, Exact = -1000;
    // Spawns: one bit for every spawn it could have been, 0 = unknown. -1 = not entered
    public uint Press;
    public int Spawns, Char = -1;
    public int[] Parts = { -1, -1, -1, -1, -1, -1, -1 };

    public bool Any {
        get { return Spawns != 0 || Char >= 0 || Drop >= 0 || Parts.Any(x => x >= 0) || Marks != null && Marks.Any(x => x != 0); }
    }

    public bool Fits(int spawn, int chr, int[] parts) {
        if (Spawns != 0 && (Spawns >> spawn & 1) == 0) return false;
        if (Char >= 0 && Char != chr) return false;
        for (int i = 0; i < 7; i++)
            if (Parts[i] >= 0 && Parts[i] != parts[i]) return false;
        return true;
    }

    public bool Fits(Peek p) { return Fits(p.Spawn, p.Char, p.Parts); }

    public bool Fits(PeekB p) {
        return (Spawns == 0 || (Spawns >> p.Spawn & 1) == 1) && (Char < 0 || Char == p.Char)
            && (Drop < 0 || (p.First >> Drop & 1) == 1);
    }

    public Seen Copy() {
        return new Seen { Map = Map, Marks = Marks == null ? null : (int[])Marks.Clone(), Drop = Drop, Exact = Exact,
            Press = Press, Spawns = Spawns, Char = Char, Parts = (int[])Parts.Clone() };
    }

    // one line in the settings file:  cal <key press> <spawns> <character> <parts, - = not entered>   from Die Rise
    //                                calb <key press> <spawns> <character> <first drop> <delay>     from Buried (older ones have
    //                                no delay)
    //                                calm <map> <key press> <spawns> <character> <delay> <item=places,...>   from the maps in
    //                                the Maps folder
    public override string ToString() {
        return Map > 1 ? "calm " + MapDef.All[Map].File + " " + Press + " " + Spawns + " " + Char + " " + Exact + " "
            + MapDef.Pack(MapDef.All[Map], Marks) : Buried ? "calb " + Press + " " + Spawns + " " + Char + " " + Drop
            + (Exact > -1000 ? " " + Exact : "") : "cal " + Press + " " + Spawns + " " + Char + " "
            + string.Concat(Parts.Select(x => x < 0 ? "-" : x.ToString()).ToArray());
    }

    public static Seen Parse(string line) {
        var q = line.Split(' ');
        if (q[0] == "calm") return MapDef.ReadRun(q);
        var s = new Seen { Buried = q[0] == "calb" };
        if (s.Buried)
            return (q.Length == 5 || q.Length == 6 && int.TryParse(q[5], out s.Exact) && s.Exact >= -50 && s.Exact <= 4000
                && (s.Exact >= 0 || (s.Exact = -1000) < 0)) && uint.TryParse(q[1], out s.Press)
                && int.TryParse(q[2], out s.Spawns) && int.TryParse(q[3], out s.Char) && int.TryParse(q[4], out s.Drop)
                && s.Spawns >= 0 && s.Spawns < 1 << 10 && s.Char >= -1 && s.Char < 4 && s.Drop >= -1 && s.Drop < 6 && s.Any ? s
                : null;
        if (q.Length != 5 || q[0] != "cal" || !uint.TryParse(q[1], out s.Press) || !int.TryParse(q[2], out s.Spawns)
            || !int.TryParse(q[3], out s.Char) || q[4].Length != 7)
            return null;
        if (s.Spawns < 0 || s.Spawns >= 1 << 19 || s.Char < -1 || s.Char > 3) return null;
        for (int i = 0; i < 7; i++) {
            int v = "-01".IndexOf(q[4][i]);
            if (v < 0) return null;
            s.Parts[i] = v - 1;
        }
        return s.Any ? s : null;
    }
}
