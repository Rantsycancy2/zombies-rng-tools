// Reads the text blocks of Origins, Mob of the Dead and TranZit and works out what a seed gives there.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;

// Origins, Mob of the Dead and TranZit: everything the tool knows about them, one block for each map, worked out from the
// map scripts. All three have been compared with real loads.
// map    name in the settings file | name on screen | 1 once its runs may teach the other maps | what the page says about it
// assume the spawns and places that are taken for granted until you say otherwise: spawn numbers | item place
// join   what the two possible join timings add: rolls before the spawn, frames before the later parts
// floor  the ground for the little map: 64 unit squares. pane: which stretch the spawn map shows. spawn: x y facing side, in the
// game's order. mark: landmarks
// deck   the power-ups; ? = can't always drop, - = never dropped by a zombie
// item   key | label | flags | places, each "x y:short name:long name" or just a name. A ? at the end = the name is a guess from
// the coordinates
//        q quick entry, m can be marked, r can be a restart rule, u less certain, s of little use, h fixed, n a
//        number that starts at the one after it, f first drop: leaves out what can't always drop
// start  the box places it can start at. ask: a yes or no question instead of all places. row: the lines of the "This seed" list;
// > = what comes after it
// roll   the rolls in order. "to 57": the next one is roll 57 after the seed. pick = one of the item's places. For a shift,
// change the number after "to" (or after "sounds" and "wobble", in frames)
// body   for every spawn: how many rolls the shuffle takes when your body is placed (one for each path point near it), / the
// frame of the wobble it comes before (20 frames a second, 0 = you get control). A second frame = it can come then too. ? = an
// estimate
// door   opening the first door before the key is picked takes rolls as well: the chance for every spawn in percent, how many
// rolls, then the frames it can happen at, each with its share. Without this line only "body" counts
// first  the first door open before the body comes: how many rolls the body then takes at every spawn (0 = not measured, -1 = can't
// happen) / the frame of the door / the frame of the body, and the share in percent of the main case below, among loads with an early door
// main   what the page takes for granted about the first door, for every spawn. 0 = nothing (shut until the key is picked),
// 1 = opened after your body appears, in the first second, 2 = opened before your body appears. Change a number to change it
// Keep the order of the places when you correct one: saved runs point to them by number
public static class NewMaps {
    public const string Data = OriginsData.Data + MobData.Data + TranZitData.Data;
}

// what one seed gives on one of the new maps
public class Out {
    // Join: which of the map's two join timings, or which way the body and the door came (0 = as usual). Can: one bit for every power-up that could drop first
    public int Join, Spawn, Char, Can;
    public int[] Box, Deck, Val, Due = new int[4];
    // where the rolls stood before the body came
    public uint Mid;

    public Out(MapDef m) {
        Box = new int[Math.Max(m.Boxes, 1)];
        Deck = new int[m.Deck.Length];
        Val = new int[m.Items.Count];
    }
}

public class Item {
    // At: where each option is, null = nowhere on the map
    public string Key, Label, Flags;
    public string[] Short = { }, Long = { };
    public int[][] At;
    public int Base;
    public string[] Ask;
    public int AskAt;
    // the names from the map's text block, while Short and Long can hold your own
    public string[] FirstShort, FirstLong;
    public bool Renamed(int i) { return Short[i] != FirstShort[i] || Long[i] != FirstLong[i]; }

    // "" = the first name again
    public void Name1(int i, string own) {
        Short[i] = own == "" ? FirstShort[i] : own;
        Long[i] = own == "" ? FirstLong[i] : own;
    }

    // the name two places would share, or null
    public static string Twice(Item n, string[] own) {
        var all = own.Select((x, i) => (x == "" ? n.FirstShort[i] : x).TrimEnd('?').Trim()).ToArray();
        return all.GroupBy(x => x.ToLower()).Where(g => g.Count() > 1).Select(g => g.First()).FirstOrDefault();
    }

    public bool Has(char f) { return Flags.IndexOf(f) >= 0; }
    public int All { get { return (1 << Short.Length) - 1; } }
    public string Name(int v) { return Has('n') ? (Base + v).ToString() : v < 0 ? "" : Long[v]; }
}

// Kind: > = what comes after it, - = a gap
public class Row {
    public string Label;
    public int[] Items = { };
    public char Kind = ' ';
}

public partial class MapDef {
    public string File, Name, Note = "Not checked in the game yet";
    // what is taken for granted: one bit for each spawn, and for each place of every item
    public int Take;
    public int[] TakeMarks, Body, BodyAt;
    public int Unsure;
    // Vary: the chance in percent, for every spawn, that the first door is opened early. Ways: 1 = the body comes at its second
    // moment, the frame of the door (-1 = shut), share
    public int[] Vary, BodyOr;
    public int DoorRolls;
    const double Late = 0.15;
    // FirstBody: the rolls for the body once the door is open. FirstWay: the way that stands for it, -1 = none
    public int[] FirstBody;
    public int FirstWay = -1;
    double mainShare;
    int[] firstDoor, firstAt;
    // the case taken for granted at every spawn
    public int[] MainCase;
    public int[][] Ways;
    int split = -1, early;
    public bool Checked;
    public string[] People;
    public int[] JoinRolls, JoinFrames;
    public int[][] Spawns;
    public int[] Side;
    public List<KeyValuePair<string, int[]>> Panes = new List<KeyValuePair<string, int[]>>(),
        Marks = new List<KeyValuePair<string, int[]>>();
    public string[] Deck;
    public char[] May;
    bool sureDrop; // a power-up that can't always drop is never taken for the first one
    public List<Item> Items = new List<Item>();
    public List<Row> Rows = new List<Row>();
    public int Boxes, BoxItem = -1, DropItem = -1, Drop2 = -1;
    public int[] Starts;
    public string Floor;
    bool[] cells;
    public int FX, FY, FW, FH;
    readonly List<int[]> ops = new List<int[]>();
    int spawnAt;
    string[] assume;
    readonly List<string> rolls = new List<string>();
    public bool Moves { get { return Vary != null || JoinFrames.Any(x => x != 0); } }
    public int Joins { get { return JoinRolls.Length; } }
    public static readonly MapDef[] All = Load();
    public static MapDef Cur { get { return All[Core.M]; } }
    public int Find(string key) { return Items.FindIndex(x => x.Key == key); }

    static MapDef[] Load() {
        var res = new MapDef[2].ToList();
        MapDef m = null;
        foreach (var raw in NewMaps.Data.Split('\n')) {
            string l = raw.Trim();
            if (l == "") continue;
            int sp = l.IndexOf(' ');
            string w = sp < 0 ? l : l.Substring(0, sp), rest = sp < 0 ? "" : l.Substring(sp + 1);
            var q = rest.Split('|');
            if (w == "map") {
                m = new MapDef { File = q[0], Name = q[1], Checked = q[2] == "1" };
                if (q.Length > 3) m.Note = q[3];
                res.Add(m);
            } else if (w == "people")
                m.People = q;
            else if (w == "assume")
                m.assume = q;
            else if (w == "body") {
                var b = rest.Split(' ');
                m.Body = b.Select(x => int.Parse(x.Split('/')[0])).ToArray();
                m.BodyAt = b.Select(x => int.Parse(x.Split('/')[1].TrimEnd('?'))).ToArray();
                m.BodyOr = b.Select(x => x.Split('/')).Select(x => x.Length < 3 ? -1 : int.Parse(x[2])).ToArray();
                m.Unsure = b.Select((x, i) => x.EndsWith("?") ? 1 << i : 0).Sum();
            }
            else if (w == "door") {
                m.Vary = Num(q[0]);
                m.DoorRolls = int.Parse(q[1]);
                m.Ways = new[] { new[] { -1, 100 } }.Concat(q.Skip(2).Select(Num))
                    .SelectMany(x => new[] { new[] { 0, x[0], x[1] }, new[] { 1, x[0], x[1] } }).ToArray();
                if (m.Ways.Sum(x => x[2]) != 400 || m.Vary.Length != m.Body.Length) throw new Exception("map data: " + l);
                m.JoinRolls = m.JoinFrames = new int[m.Ways.Length];
            } else if (w == "first") {
                var f = q[0].Split(' ').Select(x => x.Split('/').Select(int.Parse).ToArray()).ToArray();
                m.FirstBody = f.Select(x => x[0]).ToArray();
                m.firstDoor = f.Select(x => x.Length < 3 ? 0 : x[1]).ToArray();
                m.firstAt = f.Select(x => x.Length < 3 ? 0 : x[2]).ToArray();
                m.mainShare = int.Parse(q[1]) / 100.0;
                m.FirstWay = m.Ways.Length;
                m.Ways = m.Ways.Concat(new[] { new[] { 0, 0, 0 } }).ToArray();
                m.JoinRolls = m.JoinFrames = new int[m.Ways.Length];
            } else if (w == "main") {
                m.MainCase = Num(q[0]);
            } else if (w == "join") {
                m.JoinRolls = q.Select(x => Num(x)[0]).ToArray();
                m.JoinFrames = q.Select(x => Num(x)[1]).ToArray();
            } else if (w == "pane")
                m.Panes.Add(new KeyValuePair<string, int[]>(q[1], Num(q[0])));
            else if (w == "spawn") {
                m.Spawns = q.Select(Num).ToArray();
                m.Side = m.Spawns.Select(x => x[3]).ToArray();
            } else if (w == "mark")
                foreach (var x in q) {
                    var p = x.Split(new[] { ' ' }, 3);
                    m.Marks.Add(new KeyValuePair<string, int[]>(p[2], new[] { int.Parse(p[0]), int.Parse(p[1]) }));
                }
            else if (w == "deck") {
                m.May = q.Select(x => x[0] == '?' || x[0] == '-' ? x[0] : ' ').ToArray();
                m.Deck = q.Select(x => x.TrimStart('?', '-')).ToArray();
            } else if (w == "item") {
                var i = new Item { Key = q[0], Label = q[1], Flags = q[2] };
                if (i.Has('n')) i.Base = int.Parse(q[2].Substring(q[2].IndexOf('n') + 1));
                var o = q.Skip(3).Select(x => x.Split(':')).ToArray();
                if (i.Key == "drop" || i.Key == "drop2") {
                    if (i.Key == "drop")
                        m.DropItem = m.Items.Count;
                    else
                        m.Drop2 = m.Items.Count;
                    m.sureDrop = i.Has('f');
                    o = Enumerable.Range(0, m.Deck.Length).Where(k => m.CanLead(k)).Select(k => new[] { m.Deck[k] }).ToArray();
                }
                bool at = o.Length > 0 && o[0].Length > 1;
                i.At = at ? o.Select(x => Num(x[0])).ToArray() : null;
                i.Short = o.Select(x => x[at ? 1 : 0]).ToArray();
                i.Long = o.Select(x => x[x.Length - 1]).ToArray();
                i.FirstShort = (string[])i.Short.Clone();
                i.FirstLong = (string[])i.Long.Clone();
                if (i.Key == "box") {
                    m.BoxItem = m.Items.Count;
                    m.Boxes = o.Length;
                }
                m.Items.Add(i);
            } else if (w == "start")
                m.Starts = Num(rest.Substring(4));
            else if (w == "ask") {
                var p = q[0].Split(new[] { ' ' }, 3);
                var i = m.Items[m.Find(p[0])];
                i.AskAt = int.Parse(p[1]);
                i.Ask = new[] { p[2], q[1] };
            } else if (w == "gap")
                m.Rows.Add(new Row { Kind = '-' });
            else if (w == "row")
                m.Rows.Add(new Row { Label = q[0], Kind = q[1][0] == '>' ? '>' : ' ',
                    Items = q[1].TrimStart('>').Split(',').Select(x => Must(m, x)).ToArray() });
            else if (w == "floor") {
                m.Floor = q[4];
                m.FX = int.Parse(q[0]);
                m.FY = int.Parse(q[1]);
                m.FW = int.Parse(q[2]);
                m.FH = int.Parse(q[3]);
            } else if (w == "roll")
                m.rolls.AddRange(rest.Split(';').Select(x => x.Trim()));
            else
                throw new Exception("map data: " + l);
        }
        foreach (var x in res)
            if (x != null)
                foreach (var r in x.rolls) x.Compile(r);
        foreach (var x in res)
            if (x != null) {
                x.TakeMarks = new int[x.Items.Count];
                if (x.assume == null) continue;
                x.Take = Num(x.assume[0]).Sum(k => 1 << k - 1);
                foreach (var r in x.assume.Skip(1)) x.TakeMarks[Must(x, r.Split(' ')[0])] = 1 << int.Parse(r.Split(' ')[1]);
            }
        return res.ToArray();
    }

    static int Must(MapDef m, string key) {
        int i = m.Find(key);
        if (i < 0) throw new Exception("map data: no item " + key);
        return i;
    }

    static int[] Num(string s) { return s.Trim().Split(' ').Select(int.Parse).ToArray(); }

    static int[] Jump(int kind, int n) {
        uint a = 0, m = 1;
        unchecked {
            for (int i = 0; i < n; i++) {
                a = a * 0x343FDu + 0x269EC3u;
                m *= 0x343FDu;
            }
            return new[] { kind, (int)m, (int)a };
        }
    }

    void Compile(string r) {
        var q = r.Split(' ');
        Func<int, int> n = i => int.Parse(q[i]);
        Func<int> it = () => Must(this, q[1]);
        switch (q[0]) {
            case "spawn":
                spawnAt = n(1);
                sm = new uint[Joins];
                sa = new uint[Joins];
                for (int j = 0; j < Joins; j++) {
                    var o = Jump(0, spawnAt - 1 + JoinRolls[j]);
                    sm[j] = unchecked((uint)o[1]);
                    sa[j] = unchecked((uint)o[2]);
                }
                break;
            case "to":
                ops.Add(Jump(0, n(1) - 1));
                break;
            case "skip":
                ops.Add(Jump(1, n(1)));
                break;
            case "box":
                ops.Add(new[] { 2 });
                break;
            case "deck":
                ops.Add(new[] { 3 });
                break;
            case "pick":
                ops.Add(new[] { 4, it(), Items[it()].Short.Length });
                break;
            case "num":
                ops.Add(new[] { 4, it(), n(2) });
                break;
            case "half":
                ops.Add(new[] { 5, it() });
                break;
            case "idle":
                ops.Add(new[] { 6, n(1) });
                break;
            case "sounds":
                ops.Add(new[] { 7, n(1) });
                break;
            case "claim":
                ops.Add(new[] { 8, it(), n(2) }.Concat(q[3].Select(c => c - '0')).ToArray());
                break;
            case "wobble":
                split = ops.Count;
                foreach (var p in ops)
                    if (p[0] == 4 || p[0] == 5) early |= 1 << p[1];
                early |= 1 << BoxItem | 1 << DropItem;
                if (Drop2 >= 0) early |= 1 << Drop2;
                ops.Add(new[] { 9, n(1), n(2), n(3), n(4) });
                break;
            case "nixie":
                ops.Add(new[] { 10, it() });
                break;
            default:
                throw new Exception("map data: roll " + r);
        }
    }

    uint[] sm, sa;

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

    [ThreadStatic] static int[] order, who;

    // spawn and character
    public void Start(uint T, int join, Out o) {
        if (order == null || order.Length != Spawns.Length) order = new int[Spawns.Length];
        if (who == null) who = new int[4];
        uint s = unchecked(T * sm[join] + sa[join]);
        Mix(order, ref s, true);
        int side = I(ref s, 100) > 50 ? 1 : 2;
        o.Join = join;
        o.Spawn = -1;
        foreach (int x in order)
            if (Side[x] == side) {
                o.Spawn = x;
                break;
            }
        Mix(who, ref s, true);
        o.Char = who[0];
    }

    // everything else, following the "roll" lines
    public void Rest(uint T, int join, Out o) { Rolls(T, join, o, 0); }

    // the walkable squares, with one-square holes closed so that the ground reads as rooms and not as dots. For drawing only
    public bool Floor2(int x, int y) {
        return Ground(x, y) || Ground(x - 1, y) && Ground(x + 1, y) || Ground(x, y - 1) && Ground(x, y + 1)
            || Ground(x - 1, y - 1) && Ground(x + 1, y + 1) || Ground(x - 1, y + 1) && Ground(x + 1, y - 1);
    }

    // the same seed with the body or the door coming another way: only what comes after it is rolled again
    void Again(uint T, int join, Out o) {
        if (Vary == null)
            Rolls(T, join, o, 0);
        else
            Rolls(o.Mid, join, o, split);
    }

    void Rolls(uint T, int join, Out o, int first) {
        uint s = T;
        int f = JoinFrames[join];
        int[] v = o.Val, due = o.Due;
        int used1 = 0, used2 = 0;
        for (int at0 = first; at0 < ops.Count; at0++) {
            var p = ops[at0];
            switch (p[0]) {
                case 0:
                    s = unchecked(T * (uint)p[1] + (uint)p[2]);
                    break;
                case 1:
                    s = unchecked(s * (uint)p[1] + (uint)p[2]);
                    break;
                case 2:
                    Mix(o.Box, ref s, true);
                    foreach (int x in o.Box)
                        if (Array.IndexOf(Starts, x) >= 0) {
                            v[BoxItem] = x;
                            break;
                        }
                    break;
                case 3:
                    Mix(o.Deck, ref s, true);
                    Mix(o.Deck, ref s, false);
                    o.Can = 0;
                    int at = 0;
                    foreach (int x in o.Deck) {
                        if (!CanLead(x)) continue;
                        int k = 0;
                        for (int i = 0; i < x; i++)
                            if (CanLead(i)) k++;
                        o.Can |= 1 << k;
                        if (May[x] == ' ') {
                            at = k;
                            break;
                        }
                    }
                    if (DropItem >= 0) v[DropItem] = at;
                    // the second one that can really fall
                    if (Drop2 >= 0) {
                        int sure = 0;
                        foreach (int x in o.Deck)
                            if (May[x] == ' ' && ++sure == 2) {
                                v[Drop2] = Enumerable.Range(0, x).Count(CanLead);
                                break;
                            }
                    }
                    break;
                case 4:
                    v[p[1]] = I(ref s, p[2]);
                    break;
                case 5:
                    v[p[1]] = I(ref s, 100) >= 50 ? 1 : 0;
                    break;
                    // TranZit: four idle zombies roll a wait before every sound they make
                case 6:
                    for (int i = 0; i < 4; i++) due[i] = p[1] + Wait(ref s);
                    break;
                case 7:
                    while (true) {
                        int a = 0;
                        for (int i = 1; i < 4; i++)
                            if (due[i] < due[a]) a = i;
                        if (due[a] >= p[1] + f) break;
                        due[a] += Wait(ref s);
                    }
                    break;
                    // a part whose place may be taken already rolls again among the rest
                case 8:
                    {
                        int n = p.Length - 3, used = p[2] == 1 ? used1 : used2, left = (1 << n) - 1;
                        while (left != 0) {
                            int k = 0;
                            for (int i = 0; i < n; i++) k += left >> i & 1;
                            int j = I(ref s, k), x = 0;
                            while (true) {
                                if ((left >> x & 1) == 1 && j-- == 0) break;
                                x++;
                            }
                            left &= ~(1 << x);
                            int g = 1 << p[3 + x];
                            if ((used & g) != 0) continue;
                            used |= g;
                            v[p[1]] = x;
                            break;
                        }
                        if (p[2] == 1)
                            used1 = used;
                        else
                            used2 = used;
                    }
                    break;
                    // Mob: three power-ups wobble in the cells, five rolls each time
                case 9:
                    o.Mid = s;
                    due[0] = p[1];
                    due[1] = p[2];
                    due[2] = p[3];
                    int body = Body[o.Spawn], before = BodyAt[o.Spawn];
                    int door = Vary != null && Ways[join][1] >= 0 ? DoorRolls : 0;
                    if (Vary != null && Ways[join][0] == 1 && BodyOr[o.Spawn] >= 0) before = BodyOr[o.Spawn];
                    int opens = Ways == null ? 0 : Ways[join][1];
                    if (join == FirstWay) {
                        body = FirstBody[o.Spawn];
                        before = firstAt[o.Spawn];
                        opens = firstDoor[o.Spawn];
                    }
                    while (true) {
                        int a = 0;
                        for (int i = 1; i < 3; i++)
                            if (due[i] < due[a]) a = i;
                        if (body > 0 && due[a] >= before) {
                            while (body-- > 0) unchecked { s = s * 0x343FDu + 0x269EC3u; }
                            body = 0;
                        }
                        if (door > 0 && due[a] >= opens)
                            for (; door > 0; door--) unchecked { s = s * 0x343FDu + 0x269EC3u; }
                        if (due[a] >= p[4]) break;
                        double len = 2.5 + I(ref s, 32768) / 32768.0 * 2.5;
                        I(ref s, 1);
                        I(ref s, 1);
                        I(ref s, 1);
                        due[a] += Math.Max(1, (int)(20 * (I(ref s, 32768) / 32768.0 * (len - 0.1)) + 0.5));
                    }
                    break;
                    // the code has no digit twice, and four codes are never used: their last digit is rolled again
                case 10:
                    {
                        int left = 1023, n = 10, code = 0;
                        for (int i = 0; i < 4; i++) {
                            if (i == 3 && code != 935 && code != 386 && code != 481 && code != 872) break;
                            int j = I(ref s, n--), x = 0;
                            while (true) {
                                if ((left >> x & 1) == 1 && j-- == 0) break;
                                x++;
                            }
                            left &= ~(1 << x);
                            v[p[1] + Math.Min(i, 2)] = x;
                            code = code * 10 + x;
                        }
                    }
                    break;
            }
        }
    }

    // the chance of this way for body and door, among all ways at this spawn
    public double Way(int spawn, int join) {
        var w = Ways[join];
        double door = Vary[spawn] / 100.0, first = FirstWay < 0 || FirstBody[spawn] <= 0 ? 0
            : door * (MainCase[spawn] == 2 ? mainShare : 1 - mainShare);
        if (join == FirstWay) return first;
        double body = BodyOr[spawn] < 0 ? 1 - w[0] : w[0] == 1 ? Late : 1 - Late;
        return body * (w[1] < 0 ? 1 - door : (door - first) * w[2] / 100.0);
    }

    // what happened with the first door in this way: 0 = shut until the key was picked, 1 = opened after your body appeared,
    // 2 = opened before that
    public int Case(Out o) { return Vary == null ? 0 : o.Join == FirstWay ? 2 : Ways[o.Join][1] >= 0 ? 1 : 0; }

    // the tool takes an early door for granted at this spawn
    public bool Early(int spawn) { return Vary != null && MainCase[spawn] > 0; }
    public bool Main(Out o) { return Vary == null || Case(o) == MainCase[o.Spawn]; }

    static int Wait(ref uint s) { return (I(ref s, 32768) * 60 + 671744) >> 15; }

    // everything this seed gives, once for each join timing
    public Out[] Read(uint T) {
        return Enumerable.Range(0, Joins).Select(j => {
            var o = new Out(this);
            Start(T, j, o);
            Rest(T, j, o);
            return o;
        }).Where(o => Vary == null || Way(o.Spawn, o.Join) > 0).ToArray();
    }

    public bool Meets(Out o, int[] masks) { return Meets(o, masks, false); }

    // "sure": only what doesn't depend on the body
    bool Meets(Out o, int[] masks, bool sure) {
        for (int i = 0; i < masks.Length; i++)
            if (!sure || (early >> i & 1) == 1)
            if (masks[i] != 0 && ((i == DropItem ? o.Can : 1 << o.Val[i]) & masks[i]) == 0) return false;
        return true;
    }

    // one bit for each join timing with which this seed fits
    public int Fits(uint T, int spawns, int chr, int[] masks, bool any, Out o) {
        int r = 0;
        bool rest = false, ok = true;
        for (int j = 0; j < Joins; j++) {
            if ((spawns != 0 || chr >= 0 || Body != null) && (j == 0 || Vary == null)) {
                Start(T, j, o);
                if (spawns != 0 && (spawns >> o.Spawn & 1) == 0 || chr >= 0 && chr != o.Char) {
                    if (Vary != null) return 0;
                    continue;
                }
            }
            if (Vary != null && Way(o.Spawn, j) == 0) continue;
            if (any && (!rest || Moves)) {
                if (rest)
                    Again(T, j, o);
                else
                    Rest(T, j, o);
                if (Vary != null && j == 0 && !Meets(o, masks, true)) return 0;
                ok = Meets(o, masks);
                rest = true;
            }
            if (ok) r |= 1 << j;
        }
        return r;
    }

    // where the box goes after its first places, in order
    public int[] After(Out o) {
        int i = Array.IndexOf(o.Box, o.Val[BoxItem]);
        return o.Box.Skip(i + 1).ToArray();
    }

    public bool Ground(int x, int y) {
        if (cells == null) {
            var c = new bool[FW * FH];
            using (var z = new System.IO.Compression.DeflateStream(new MemoryStream(Convert.FromBase64String(Floor)),
                System.IO.Compression.CompressionMode.Decompress))
                for (int i = 0, b; (b = z.ReadByte()) >= 0; i += 8)
                    for (int k = 0; k < 8 && i + k < c.Length; k++) c[i + k] = (b >> k & 1) == 1;
            cells = c;
        }
        return x >= 0 && y >= 0 && x < FW && y < FH && cells[y * FW + x];
    }

    public static string Pack(MapDef m, int[] masks) {
        return string.Join(",", m.Items.Select((x, i) => masks[i] == 0 ? "" : x.Key + "=" + masks[i]).Where(x => x != "")
            .DefaultIfEmpty("-").ToArray());
    }

    bool CanLead(int x) { return May[x] == ' ' || May[x] == '?' && !sureDrop; }

    public int Allowed(int i) { return i == BoxItem ? Starts.Sum(x => 1 << x) : Items[i].All; }

    // a saved run:  calm <map> <key press> <spawns> <character> <delay> <item=places,...>
    public static Seen ReadRun(string[] q) {
        int k = q.Length == 7 ? Array.FindIndex(All, x => x != null && x.File == q[1]) : -1;
        var s = new Seen { Map = k };
        if (k < 0 || !uint.TryParse(q[2], out s.Press) || !int.TryParse(q[3], out s.Spawns) || !int.TryParse(q[4], out s.Char)
            || !int.TryParse(q[5], out s.Exact))
            return null;
        s.Marks = Unpack(All[k], q[6]);
        return s.Marks != null && s.Spawns >= 0 && s.Spawns < 1 << All[k].Spawns.Length && s.Char >= -1 && s.Char < 4
            && s.Exact >= 0 && s.Exact <= 4000 && s.Any ? s : null;
    }

    // items or places that are gone from the data are left out
    public static int[] Unpack(MapDef m, string s) {
        var r = new int[m.Items.Count];
        if (s == "-") return r;
        foreach (var p in s.Split(',')) {
            var q = p.Split('=');
            int v, i;
            if (q.Length != 2 || !int.TryParse(q[1], out v)) return null;
            if ((i = m.Find(q[0])) >= 0) r[i] = v & m.Items[i].All;
            if (i >= 0 && r[i] == m.Items[i].All) r[i] = 0;
        }
        return r;
    }
}
