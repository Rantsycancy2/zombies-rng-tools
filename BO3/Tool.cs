using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// The roll numbers below are for a restart. The first load from the lobby picks the box 12 rolls earlier and the parts and snow 2 later, because the player joins at another moment.
// ---- the things you can mark, and at which roll the game picks each one ----
public class Item {
    public string Name, Short; public int N, At, Back; public bool Late, Ent; public string[] Spots; public int[] XY;   // At: the roll, counted from 1. Back: the roll if the game walks its shovel zones the other way round
    public int Full { get { return (1 << N) - 1; } }
}
public class Layout { public int Zone, Ent, Early, Late; public double Prior; }
public static class Core {
    static Item It(string name, string brief, int at, int back, bool late, bool ent, int[] xy, params string[] spots) { return new Item { Name = name, Short = brief, At = at, Back = back == 0 ? at : back, Late = late, Ent = ent, N = spots.Length, Spots = spots, XY = xy }; }
    // The spots are in the game's own order. Don't change it. Items 0 to 11 are picked while the map loads, at a known roll.
    public const int Fixed = 12, Box = 11, Fizz = 12, Part = 13;
    public static readonly Item[] Items = {
        It("Ice record", "Ice", 8, 0, false, false, new[] { -515, 3946, -33, 4351, 39, 3859 }, "Tank Station, right of the box spot", "Tank Station, shelf nearest the GobbleGums", "Tank Station, shelf nearest the Wunderfizz"),
        It("Wind record", "Wind", 9, 0, false, false, new[] { -2678, 751, -2344, 40, -2458, -67 }, "Boxes in front of the Lightning tunnel", "Table inside the Lightning tunnel", "Generator 5, next to Stamin-Up"),
        It("Lightning record", "Lightning", 10, 0, false, false, new[] { 2558, 44, 3488, 1248, 1476, 229 }, "Generator 4, next to the Wunderfizz", "End of the Wind tunnel", "Generator 4, on the wooden cart"),
        It("Fire record", "Fire", 11, 0, false, false, new[] { 1168, -3545, 775, -2417, 571, -2507 }, "Generator 6, by the challenge boxes", "Church upstairs, burning pews", "Church, between the tank and the stairs"),
        It("Black record", "Black", 12, 0, false, false, new[] { -136, 903, 162, 156, -314, -947 }, "Under the Excavation Site sign", "Next to Pack-a-Punch", "Pillar on the path to the church"),
        It("Gramophone", "Gramophone", 13, 0, false, false, new[] { -343, -6, -273, 262 }, "Excavation middle level, church side", "Excavation middle level, spawn side"),
        It("Shovel, middle", "Shovel", 5, 6, false, false, new[] { 2447, 707, -2359, 152 }, "Wind tunnel, by the building table", "Lightning tunnel, by the table"),
        It("Shovel, church", "Shovel", 4, 7, false, false, new[] { 301, -2532, 161, -2837 }, "In front of torch 3", "By the building table"),
        It("First torch", "", 46, 0, true, true, null, "5", "11"),
        It("Second torch", "", 45, 0, true, true, null, "9", "7"),
        It("Third torch", "", 44, 0, true, true, null, "6", "3"),
        It("First box", "Box", 69, 0, true, false, new[] { 360, 2544, -528, 3832 }, "Generator 3", "Generator 2"),
        It("First Wunderfizz", "Wunderfizz", 0, 0, false, false, new[] { 2660, 76, -2360, 176 }, "Generator 4", "Generator 5"),
        It("Shield bottom", "Shield bottom", 0, 0, false, false, new[] { 942, 4263, -1672, 3900, -291, 4316 }, "First room right, on the way to Generator 2", "Dead end past Generator 2", "Tank Station roof"),
        It("Shield middle", "Shield middle", 0, 0, false, false, new[] { 3288, -144, 1257, -85, -1236, -192 }, "Footprint past Generator 4", "Footprint, middle to Generator 4", "Footprint, middle to Generator 5"),
        It("Shield top", "Shield top", 0, 0, false, false, new[] { 3184, 4191, 1694, 3976, 431, 2654 }, "Fire tunnel, right of the portal", "First room right, on the way to Generator 3", "Generator 3, by the wall gun"),
        It("Drone body", "Drone body", 0, 0, false, false, new[] { 1336, -1867, -999, -1408, 1699, -1283 }, "Ice tunnel", "Between the church and Generator 5", "Between the church and Generator 4"),
        It("Drone rotor", "Rotor", 0, 0, false, false, new[] { -284, -191, 142, -97, -152, 376 }, "Excavation, ground level", "Bottom staircase, near Mule Kick", "Excavation, high up"),
    };
    public static readonly int[] Gens = { 2169, 4784, -352, 3448, 526, 2340, 2368, 240, -2626, 176, 960, -3712 };
    public static readonly string[] Who = { "Dempsey", "Nikolai", "Richtofen", "Takeo" }, Sky = { "Clear", "Rain", "Snow" }, Spawns = { "By the wall gun", "By the table with the drone brain", "By the window, facing the table", "By the box spot, facing the wall gun" };
    public static readonly string[] BoxSpots = { "Generator 3", "spawn", "Generator 2", "Generator 4", "Generator 5", "church" };
    const int Boxes = 6, BoxAt = 69, RingAt = 40; static readonly int[] RingOrder = { 1, 2, 3, 0 };   // ring 0 is the smallest
    // Picked later. Each group sits together at one roll: 0 character, 1 Wunderfizz, 2 parts, 3 snow and weather (counted from the parts), 4 where you spawn.
    // Spot is the usual roll. The last three move by a roll or two with the seed, see Rolls. With Seed rolls off, the tool doesn't use that and looks around the usual roll, From to To
    public static readonly int[] From = { 55, 72, 76, 5, 50 }, To = { 140, 110, 700, 90, 140 }; static readonly int[] Spot = { 64, 88, 103, 11, 59 }; const int Far = 802;
    static readonly double[] Free = { 0.2, 0.4, 0.4 };   // a round the game leaves open: clear, rain, snow

    // Checked in the game: 4 restarts and 1 first load with the debug script, and 1 normal restart without it. All of them fit this one order
    public static readonly Layout[] Layouts = { new Layout { Prior = 1 } };

    // ---- the game's random generator: the state after a number of rolls, in one step
    static readonly uint[] JM = Jump(true), JA = Jump(false);
    static uint[] Jump(bool mul) { var m = new uint[Far + 20]; var a = new uint[Far + 20]; m[0] = 1; unchecked { for (int i = 1; i < m.Length; i++) { m[i] = m[i - 1] * 214013u; a[i] = a[i - 1] * 214013u + 2531011u; } } return mul ? m : a; }
    public static int Pick(uint seed, int at, int n) { unchecked { return (int)((((seed * JM[at] + JA[at]) >> 17) * (uint)n) >> 15); } }
    public static int[] Shuffle(uint seed, int at, int n) { var l = new int[n]; for (int i = 0; i < n; i++) l[i] = i; for (int i = 0; i < n; i++) { int j = Pick(seed, at + i, n), t = l[i]; l[i] = l[j]; l[j] = t; } return l; }
    static int First(int[] l, int a, int b) { for (int i = 0; i < l.Length; i++) if (l[i] == a || l[i] == b) return i; return 0; }

    public static int RollOf(int id, Layout y) { var t = Items[id]; return (y.Zone == 1 ? t.Back : t.At) + y.Early + (t.Late ? y.Late : 0); }
    public static int Value(uint seed, int id, Layout y) { return Value(seed, id, RollOf(id, y), y.Ent == 1 && Items[id].Ent); }
    static int Value(uint seed, int id, int at, bool flip) {
        if (id == Box) { var l = Shuffle(seed, at, Boxes); return l[First(l, 0, 2)] == 0 ? 0 : 1; }
        int n = Items[id].N, v = Pick(seed, at, n); return flip ? n - 1 - v : v;
    }
    // every box spot in the order it will visit them, until the list runs out and is shuffled again
    public static int[] Route(uint seed, Layout y) { var l = Shuffle(seed, BoxAt + y.Early + y.Late, Boxes); return l.Skip(First(l, 0, 2)).ToArray(); }
    // how many hits each Wind Staff ring needs, smallest ring first
    public static int[] Rings(uint seed, Layout y) { var o = new int[4]; for (int i = 0; i < 4; i++) o[RingOrder[y.Ent == 1 ? 3 - i : i]] = 3 - Pick(seed, RingAt + y.Early + y.Late + i, 3); return o; }
    static bool Heads(uint seed, int at) { return Pick(seed, at, 100) >= 50; }

    // ---- does a seed fit what was marked (or what is wanted)
    public class Test {
        readonly int[] id, at, mask; readonly bool[] flip; public readonly double Room = 1; public readonly string Key = "";   // Room: how many of all seeds fit
        public Test(int[] open, Layout y) {
            var l = Enumerable.Range(0, Fixed).Where(i => open[i] != Items[i].Full && (open[i] & Items[i].Full) != 0).ToArray(); id = l; at = l.Select(i => RollOf(i, y)).ToArray(); mask = l.Select(i => open[i]).ToArray(); flip = l.Select(i => y.Ent == 1 && Items[i].Ent).ToArray();
            for (int i = 0; i < l.Length; i++) { int k = 0; for (int v = 0; v < Items[l[i]].N; v++) k += mask[i] >> v & 1; Room *= k / (double)Items[l[i]].N; Key += at[i] + (flip[i] ? "r" : "") + ","; }
        }
        public bool Empty { get { return id.Length == 0; } }
        public bool Fits(uint seed) { for (int i = 0; i < id.Length; i++) if ((mask[i] >> Value(seed, id[i], at[i], flip[i]) & 1) == 0) return false; return true; }
    }

    // ---- learning the restart delay and the layout. The seed is the PC's uptime a little after your key press; "delay" is that little
    public const int Lo = 0, Hi = 9000, N = Hi - Lo + 1, Pad = 700, Recent = 20; const double Mistake = 0.2;   // Mistake: the chance that an entry is wrong or the restart was odd. Recent: how many of the last marked games count
    public static readonly double[] Sds = { 5, 8, 11, 15, 20, 25, 35 }; static readonly double[] SdPrior = { 0.02, 0.03, 0.05, 0.1, 0.2, 0.25, 0.35 };   // how much single restarts vary, in ms
    // spreads every value over its neighbours: three passes of a moving average, close to a bell curve
    static double[] Blur(double[] a, double sd) {
        int r = Math.Max(1, (int)Math.Round((Math.Sqrt(4 * sd * sd + 1) - 1) / 2)), w = 2 * r + 1, n = a.Length;
        for (int pass = 0; pass < 3; pass++) { var o = new double[n]; double sum = 0; for (int i = 0; i < r && i < n; i++) sum += a[i]; for (int i = 0; i < n; i++) { if (i + r < n) sum += a[i + r]; if (i - r - 1 >= 0) sum -= a[i - r - 1]; o[i] = Math.Max(0, sum) / w; } a = o; }
        return a;
    }
    // Before any game is marked, the delay is 35 ms, give or take 25 (the average of Sds). Marked games refine both. A little chance goes to everything else, for another PC or restarting from the pause menu
    const double Usual = 35, UsualSd = 6; static double DelayPrior(int i) { double d = Lo + i, z = (d - Usual) / UsualSd; return 0.97 * Math.Exp(-z * z / 2) / (UsualSd * 2.5066) + 0.03 * (0.5 / N + 0.5 / 800 * Math.Exp(-Math.Max(0, d) / 800.0)); }
    public class Known { public Layout Y; public double[][] P; public double Sum, Top; }
    public class Model {
        public List<Known> Kept; public double Trust, Delay, Spread, Sure, Order; public int Games, Give;   // Trust: the chance that the roll positions are right at all. Sure: that the delay is about there. Order: that the likeliest layout is the right one. Give: your own give or take, 0 = auto
    }
    // does a seed agree with the character, spawn, Wunderfizz, parts and weather that were marked, at the rolls this seed picks them
    static bool LateFits(uint seed, Seen s) {
        if (s.Has(0) && CharAt(seed, Spot[0]) != s.Char || s.Has(4) && (s.Spawn >> CharAt(seed, Spot[4]) & 1) == 0) return false; if (!s.Has(1) && !s.Has(2) && !s.Has(3)) return true;
        var at = Rolls(seed); if ((s.Open[Fizz] >> FizzAt(seed, at[1]) & 1) == 0) return false; for (int k = 0; k < 5; k++) if ((s.Open[Part + k] >> Pick(seed, at[2] + k, 3) & 1) == 0) return false; return !s.Has(3) || SkyFits(seed, at[2] + at[3], s.Sky);
    }
    static bool SkyFits(uint seed, int at, int[] sky) { int sure = Heads(seed, at) ? 0 : 1; if (sky[sure] >= 0 && sky[sure] != 2) return false; for (int r = 2; r < 7; r++) if (sky[r] >= 0 && sky[r] != (Heads(seed, at + r - 1) ? 0 : 1)) return false; return true; }
    // how many of all seeds pass LateFits, counted on a sample
    static double LateRoom(Seen s) { int n = 0; for (uint i = 1; i <= 2000; i++) if (LateFits(unchecked(i * 2654435761u), s)) n++; return Math.Max(n, 1) / 2000.0; }
    // whole: also use the marks that depend on Rolls, the character and the spawn. Without it only the marks picked while the map loads count
    public static Model Learn(IList<Seen> games, bool whole) {
        games = games.Where(g => whole && Enumerable.Range(0, 5).Any(g.Has) || !new Test(g.Open, Layouts[0]).Empty).ToList(); games = games.Skip(games.Count - Recent).ToList();
        var kept = Layouts.Select(y => new Known { Y = y, P = Sds.Select((s, k) => Enumerable.Range(0, N).Select(i => Math.Log(y.Prior * SdPrior[k] * DelayPrior(i))).ToArray()).ToArray() }).ToList();
        double plain = 0; int used = 0;
        foreach (var g in games) {
            var done = new Dictionary<string, double[][]>(); double best = double.MinValue, room = 1; bool any = false;
            foreach (var x in kept) {
                var t = new Test(g.Open, x.Y); any = true; room = t.Room * (whole ? LateRoom(g) : 1); double[][] add;
                if (!done.TryGetValue(t.Key, out add)) {
                    var hit = new double[N + 2 * Pad]; for (int i = Pad; i < hit.Length; i++) { uint seed = unchecked(g.Press + (uint)(Lo + i - Pad)); if (t.Fits(seed) && (!whole || LateFits(seed, g))) hit[i] = 1; }   // never before the key press
                    add = new double[Sds.Length][]; for (int k = 0; k < Sds.Length; k++) { var b = Blur(hit, Sds[k]); var l = add[k] = new double[N]; for (int i = 0; i < N; i++) l[i] = Math.Log((1 - Mistake) * b[i + Pad] + Mistake * room); }
                    done[t.Key] = add;
                }
                x.Top = double.MinValue; for (int k = 0; k < Sds.Length; k++) { var p = x.P[k]; var l = add[k]; for (int i = 0; i < N; i++) { p[i] += l[i]; if (p[i] > x.Top) x.Top = p[i]; } } best = Math.Max(best, x.Top);
            }
            if (!any) continue; used++; plain += Math.Log(room); kept.RemoveAll(x => x.Top < best - 16);
        }
        double top = kept.Max(x => x.P.Max(p => p.Max())), all = 0; foreach (var x in kept) { x.Sum = 0; foreach (var p in x.P) for (int i = 0; i < N; i++) x.Sum += p[i] = Math.Exp(p[i] - top); all += x.Sum; }
        var mid = new double[N]; foreach (var x in kept) { x.Sum /= all; foreach (var p in x.P) for (int i = 0; i < N; i++) mid[i] += p[i] /= all; }
        // how much better the roll positions explain the games than pure luck does
        double r = Math.Exp(Math.Min(50, top + Math.Log(all) - plain)); var m = new Model { Kept = kept.OrderByDescending(x => x.Sum).ToList(), Trust = 0.98 * r / (0.98 * r + 0.02), Games = used }; m.Order = m.Kept[0].Sum;
        int at = 0; double run = 0, most = -1; for (int i = 0; i < N; i++) { run += mid[i]; if (i > 80) run -= mid[i - 81]; if (run > most + 1e-12) { most = run; at = i; } }
        double c = 0, sp = 0; for (int i = Math.Max(0, at - 80); i <= at; i++) { c += mid[i] * (Lo + i); foreach (var x in kept) for (int k = 0; k < Sds.Length; k++) sp += x.P[k][i] * Sds[k]; } m.Sure = most; m.Delay = c / most; m.Spread = sp / most; return m;
    }
    // where the next seed will land: for every layout, the chance of each delay from Lo - Pad on. press: how much your own timing varies on top, for the restart timer
    public class Forecast { public List<KeyValuePair<Layout, double[]>> By = new List<KeyValuePair<Layout, double[]>>(); public double[] W = new double[N + 2 * Pad]; public int Width; }
    public static Forecast Ahead(Model m, double press) {
        var f = new Forecast(); foreach (var x in m.Kept) {
            if (x.Sum < 0.0005) continue; var mine = new double[N + 2 * Pad]; for (int k = 0; k < Sds.Length; k++) { var row = new double[N + 2 * Pad]; Array.Copy(x.P[k], 0, row, Pad, N); var b = Blur(row, Math.Sqrt(Sds[k] * Sds[k] + press * press)); for (int i = 0; i < b.Length; i++) mine[i] += b[i]; }
            if (press == 0) Array.Clear(mine, 0, Pad - Lo);   // the restart can't come before the key press. With the timer it can come before the beep, if you press early
            for (int i = 0; i < mine.Length; i++) f.W[i] += mine[i]; f.By.Add(new KeyValuePair<Layout, double[]>(x.Y, mine));
        }
        // the narrowest stretch that holds 80% of the chance
        double total = f.W.Sum(), sum = 0; int a = 0; f.Width = f.W.Length; for (int b = 0; b < f.W.Length; b++) { sum += f.W[b]; while (sum - f.W[a] >= 0.8 * total) sum -= f.W[a++]; if (sum >= 0.8 * total) f.Width = Math.Min(f.Width, b - a + 1); } return f;
    }

    // ---- where the later groups are picked: the measured spots, corrected by your own games
    static readonly double[][] Start = Enumerable.Range(0, 5).Select(g => Enumerable.Range(0, To[g] + 1).Select(i => i < From[g] ? 0 : 1.0 / (To[g] - From[g] + 1)).ToArray()).ToArray();
    // Exact stands for "every seed has one single answer": Own then works out that seed's rolls
    public static readonly double[][] Exact = new double[0][];
    static double[][] Own(uint seed, double[][] prior) { if (prior != Exact) return prior; var at = Rolls(seed); return at.Select((x, g) => { var a = new double[To[g] + 1]; a[x] = 1; return a; }).ToArray(); }
    // From when you spawn, one script in the game makes a roll and waits 0.5 to 1 second before its next one, and the roll decides how long. The other scripts always roll on the same frames (20 a second).
    // So the seed decides how many of these extra rolls come before the Wunderfizz, the parts and the snow. Measured in 6 restarts with the roll counting script. For restarts only
    static readonly int[] When = { 4, 6, 7, 12, 23, 34, 45, 46, 56, 62, 67, 106, 108, 110 }, Many = { 1, 1, 1, 2, 1, 1, 1, 1, 1, 7, 1, 11, 3, 0 }; const int FizzOn = 62, PartsOn = 106, SnowOn = 110;   // the frames after the load, and how many rolls the other scripts make on each
    static int Wait(uint seed, int at) { return (int)(10.5 + Pick(seed, at, 32768) * 10 / 32768.0); }
    // the roll where each later group is picked for this seed, in the order of Spot
    public static int[] Rolls(uint seed) {
        var o = (int[])Spot.Clone(); int next = 75, extra = 2 + Wait(seed, 68);   // next: the next roll nobody has used. extra: the frame of the next extra roll
        for (int i = 0; i < When.Length; i++) {
            int f = When[i]; bool last = f == FizzOn || f >= PartsOn;   // on these frames the extra roll comes after the others, on the rest before them
            while (extra < f || extra == f && !last) extra += Wait(seed, next++);
            if (f == FizzOn) o[1] = next; if (f == PartsOn) o[2] = next + 4; if (f == SnowOn) o[3] = next + 1 - o[2]; next += Many[i];
        }
        return o;
    }
    static int CharAt(uint seed, int at) { return Shuffle(seed, at, 4)[0]; }   // the spawn is the first of four shuffled spots, just like the character
    static int FizzAt(uint seed, int at) { var l = Shuffle(seed, at, 6); return l[First(l, 3, 4)] == 3 ? 0 : 1; }
    // first coin: the sure snow is round 4 on heads, round 5 on tails. Then five coins for rounds 6 to 10
    static double SkyChance(uint seed, int at, int[] sky) {
        int sure = Heads(seed, at) ? 0 : 1; double p = 1; for (int i = 0; i < 2; i++) if (sky[i] >= 0) p *= i == sure ? (sky[i] == 2 ? 0.98 : 0.01) : Free[sky[i]];
        for (int i = 2; i < 7; i++) if (sky[i] >= 0) p *= sky[i] == (Heads(seed, at + i - 1) ? 0 : 1) ? 0.98 : 0.01; return p;
    }
    // the chance of each position of each later group for one seed, given what was marked. P: how well the seed explains those marks
    public class Later { public double P = 1; public double[][] G = new double[5][]; }
    static Later LaterFor(uint seed, Seen s, double[][] prior) {
        prior = Own(seed, prior);
        var o = new Later(); foreach (int g in new[] { 0, 1, 4 }) {
            var a = (double[])prior[g].Clone(); o.G[g] = a; if (!s.Has(g)) continue; double sum = 0;
            for (int i = From[g]; i <= To[g]; i++) { bool ok = g == 0 ? CharAt(seed, i) == s.Char : g == 4 ? (s.Spawn >> CharAt(seed, i) & 1) == 1 : (s.Open[Fizz] >> FizzAt(seed, i) & 1) == 1; sum += a[i] *= ok ? 0.99 : 0.01; } for (int i = 0; i < a.Length; i++) a[i] /= sum; o.P *= sum;
        }
        var parts = (double[])prior[2].Clone(); o.G[2] = parts; o.G[3] = prior[3]; bool sky = s.Has(3); if (!s.Has(2) && !sky) return o;
        double[] wet = null, gap = null, joint = null; if (sky) { wet = new double[To[2] + To[3] + 1]; for (int i = From[2] + From[3]; i < wet.Length; i++) wet[i] = SkyChance(seed, i, s.Sky); gap = new double[To[3] + 1]; joint = new double[To[3] + 1]; }
        double all = 0; for (int i = From[2]; i <= To[2]; i++) {
            if (parts[i] < 1e-9) { parts[i] = 0; continue; }
            for (int k = 0; k < 5; k++) if (s.Open[Part + k] != 7) parts[i] *= (s.Open[Part + k] >> Pick(seed, i + k, 3) & 1) == 1 ? 0.99 : 0.01;
            if (sky) { double z = 0; for (int j = From[3]; j <= To[3]; j++) z += joint[j] = prior[3][j] * wet[i + j]; for (int j = From[3]; j <= To[3]; j++) gap[j] += parts[i] * joint[j]; parts[i] *= z; }
            all += parts[i];
        }
        for (int i = 0; i < parts.Length; i++) parts[i] /= all; if (sky) { for (int j = 0; j < gap.Length; j++) gap[j] /= all; o.G[3] = gap; } o.P *= all; return o;
    }
    // every seed that fits one restart, likeliest first
    public class Found { public uint Seed; public Layout Y; public double P; public Later L; }
    public static List<Found> Explain(Forecast f, Seen s, double[][] prior, out double covered) {
        var l = new List<Found>(); covered = 0; foreach (var x in f.By) { var t = new Test(s.Open, x.Key); for (int i = 0; i < x.Value.Length; i++) { if (x.Value[i] < 1e-10) continue; uint seed = unchecked(s.Press + (uint)(Lo - Pad + i)); if (t.Fits(seed)) l.Add(new Found { Seed = seed, Y = x.Key, P = x.Value[i] }); } }
        double all = l.Sum(x => x.P); l = l.OrderByDescending(x => x.P).Take(240).ToList(); double part = l.Sum(x => x.P), sum = 0; if (part <= 0) return l; covered = part / all;
        var done = new Dictionary<uint, Later>(); foreach (var o in l) { if (!done.TryGetValue(o.Seed, out o.L)) done[o.Seed] = o.L = LaterFor(o.Seed, s, prior); sum += o.P *= o.L.P; } foreach (var o in l) o.P /= sum; return l.OrderByDescending(x => x.P).ToList();
    }
    // does a seed agree with every mark of the later groups, at a roll where the game is known to pick them
    static bool Agrees(uint seed, Seen s, double[][] prior) {
        prior = Own(seed, prior); const double real = 0.03; Func<int, Func<int, bool>, bool> any = (g, ok) => { if (!s.Has(g)) return true; for (int i = From[g]; i <= To[g]; i++) if (prior[g][i] >= real && ok(i)) return true; return false; };
        if (!any(0, i => CharAt(seed, i) == s.Char) || !any(4, i => (s.Spawn >> CharAt(seed, i) & 1) == 1) || !any(1, i => (s.Open[Fizz] >> FizzAt(seed, i) & 1) == 1)) return false; if (!s.Has(2) && !s.Has(3)) return true;
        for (int i = From[2]; i <= To[2]; i++) {
            if (prior[2][i] < real) continue; bool ok = true; for (int k = 0; k < 5; k++) if ((s.Open[Part + k] >> Pick(seed, i + k, 3) & 1) == 0) ok = false; if (!ok) continue; if (!s.Has(3)) return true;
            for (int j = From[3]; j <= To[3]; j++) { if (prior[3][j] < real) continue; if (SkyFits(seed, i + j, s.Sky)) return true; }
        }
        return false;
    }
    // the delays that are searched first: the learned one, give or take what the window shows
    // Your games can make that narrower than the starting 25 ms, not wider: odd restarts are found by stepping out
    const int Widest = 25;
    public static bool Range(Model m, out int lo, out int hi) { int d = (int)Math.Round(m.Delay), s = m.Give > 0 ? m.Give : Math.Max(1, Math.Min(Widest, (int)Math.Round(m.Spread))); lo = Math.Max(0, d - s); hi = d + s; return m.Sure > 0.8 || m.Give > 0; }
    // Only the seeds in that range that agree with every mark. If there is just one, it is taken as the seed (hit).
    // While there are several, the chance that the real seed lies outside comes off "covered", so the percentages stay honest.
    // If there are none (wide), it steps out 1 ms at a time on both sides and stops at the first seed that agrees. Both sides can agree at the same step, which leaves two
    // Nothing past a delay of 175 ms is tried
    public const int Longest = 175;
    public static List<Found> Search(Model m, Forecast f, Seen s, double[][] prior, out double covered, out bool wide, out bool hit) {
        var all = Explain(f, s, prior, out covered); int lo, hi; wide = hit = false; if (!Range(m, out lo, out hi)) return all;
        var near = all.Where(x => { int d = unchecked((int)(x.Seed - s.Press)); return d >= lo && d <= hi && Agrees(x.Seed, s, prior); }).ToList(); double part = near.Sum(x => x.P);
        if (part > 0) { foreach (var x in near) x.P /= part; hit = near.All(x => x.Seed == near[0].Seed); covered = hit ? 1 : covered * part; return near; }
        wide = true; var y = m.Kept[0].Y; var t = new Test(s.Open, y); near.Clear();
        for (int k = 1; k <= Longest && near.Count == 0; k++) foreach (int d in new[] { lo - k, hi + k }) {
            if (d < 0 || d > Longest) continue; uint seed = unchecked(s.Press + (uint)d); if (t.Fits(seed) && Agrees(seed, s, prior)) { var later = LaterFor(seed, s, prior); near.Add(new Found { Seed = seed, Y = y, P = later.P, L = later }); }   // the restart can't come before the key press
        }
        if (near.Count == 0) return prior == Exact ? near : all; part = near.Sum(x => x.P); foreach (var x in near) x.P /= part; hit = near.Count == 1; covered = 1; return near;
    }
    // the chance of every answer
    public class Guess { public double[][] Item = Items.Select(x => new double[x.N]).ToArray(), Sky = Enumerable.Range(0, 7).Select(x => new double[3]).ToArray(), Rings = Enumerable.Range(0, 4).Select(x => new double[4]).ToArray(); public double[] Char = new double[4], Spawn = new double[4]; public int[] Route; public double RouteP, Meets, Snow4; public uint Seed; public double SeedP; public int Seeds; }
    public static Guess Predict(List<Found> l, double covered, double trust, int[] goal) {
        var o = new Guess(); if (l.Count == 0) return null; o.Seed = l[0].Seed; var seeds = new Dictionary<uint, double>(); var routes = new Dictionary<string, double>(); var tests = new Dictionary<Layout, Test>(); double left = 1 - covered * trust;
        foreach (var x in l) {
            double c = x.P, had; for (int i = 0; i < Fixed; i++) o.Item[i][Value(x.Seed, i, x.Y)] += c; var r = Rings(x.Seed, x.Y); for (int k = 0; k < 4; k++) o.Rings[k][r[k]] += c;
            string way = string.Concat(Route(x.Seed, x.Y)); routes.TryGetValue(way, out had); routes[way] = had + c; seeds.TryGetValue(x.Seed, out had); seeds[x.Seed] = had + c; Test t; if (!tests.TryGetValue(x.Y, out t)) tests[x.Y] = t = new Test(goal, x.Y); if (t.Fits(x.Seed)) o.Meets += c;
            for (int i = From[0]; i <= To[0]; i++) if (x.L.G[0][i] > 1e-9) o.Char[CharAt(x.Seed, i)] += c * x.L.G[0][i]; for (int i = From[4]; i <= To[4]; i++) if (x.L.G[4][i] > 1e-9) o.Spawn[CharAt(x.Seed, i)] += c * x.L.G[4][i]; for (int i = From[1]; i <= To[1]; i++) if (x.L.G[1][i] > 1e-9) o.Item[Fizz][FizzAt(x.Seed, i)] += c * x.L.G[1][i];
            var when = new double[Far + 1]; for (int i = From[2]; i <= To[2]; i++) { double p = x.L.G[2][i]; if (p < 1e-7) continue; for (int k = 0; k < 5; k++) o.Item[Part + k][Pick(x.Seed, i + k, 3)] += c * p; for (int j = From[3]; j <= To[3]; j++) when[i + j] += p * x.L.G[3][j]; }
            for (int i = 0; i <= Far - 6; i++) { if (when[i] < 1e-8) continue; int sure = Heads(x.Seed, i) ? 0 : 1; if (sure == 0) o.Snow4 += c * when[i]; for (int q = 0; q < 2; q++) for (int v = 0; v < 3; v++) o.Sky[q][v] += c * when[i] * (q == sure ? (v == 2 ? 1 : 0) : Free[v]); for (int q = 2; q < 7; q++) o.Sky[q][Heads(x.Seed, i + q - 1) ? 0 : 1] += c * when[i]; }
        }
        double snow = o.Item[Part].Sum(); o.Snow4 = (snow > 0 ? o.Snow4 / snow * (1 - left) : 0) + (snow > 0 ? left : 1) / 2;
        // what the tool can't be sure of counts as "could be anything"
        foreach (var a in o.Item.Concat(new[] { o.Char, o.Spawn })) Level(a, left, 0, a.Length); foreach (var a in o.Rings) Level(a, left, 1, 3); for (int q = 0; q < 7; q++) Level(o.Sky[q], left, 0, q < 2 ? 3 : 2);
        var best = routes.OrderByDescending(x => x.Value).First(); o.Route = best.Key.Select(x => x - '0').ToArray(); o.RouteP = best.Value * (1 - left); var top = seeds.OrderByDescending(x => x.Value).First(); o.Seed = top.Key; o.SeedP = top.Value * (1 - left); o.Seeds = seeds.Count(x => x.Value > 0.001);
        o.Meets = o.Meets * (1 - left) + left * new Test(goal, Layouts[0]).Room; return o;
    }
    static void Level(double[] a, double left, int from, int n) { double s = a.Sum(); for (int i = from; i < from + n; i++) a[i] = (s > 0 ? a[i] / s * (1 - left) : 0) + (s > 0 ? left : 1) / n; }
    // The later groups' positions, learned from the finished games one after the other. Every measured restart used the same number of rolls up to each of them.
    // So each group has one position of its own, which single games miss by a little; how little is learned too
    static readonly double[] Miss = { 0.35, 0.8, 1.6, 3.5, 9 }; const int Reach = 30;
    static readonly double[] Firm = { 0.85, 0.1, 0.03, 0.01, 0.01 }, Loose = { 0.55, 0.33, 0.08, 0.02, 0.02 };   // how likely each of those is: the parts and the snow move a little more often
    static readonly double[][] Bells = Miss.Select(sd => { var b = Enumerable.Range(-Reach, 2 * Reach + 1).Select(i => Math.Exp(-i * i / (2 * sd * sd)) + 0.0004).ToArray(); double sum = b.Sum(); return b.Select(x => x / sum).ToArray(); }).ToArray();
    static double[] Smear(double[] a, double[] bell, int from) { var o = new double[a.Length]; for (int i = from; i < a.Length; i++) { if (a[i] <= 0) continue; for (int k = Math.Max(-Reach, from - i); k <= Reach && i + k < a.Length; k++) o[i + k] += a[i] * bell[k + Reach]; } return o; }
    public static double[][] LearnLate(Forecast f, IList<Seen> games) {
        var post = Start.Select((a, g) => Miss.Select((m, k) => a.Select((v, i) => (g == 2 || g == 3 ? Loose : Firm)[k] * (0.03 * v + (i == Spot[g] ? 0.97 : 0))).ToArray()).ToArray()).ToArray();
        var prior = Start.Select((a, g) => Next(post[g], From[g])).ToArray();
        foreach (var s in games) {
            if (!Enumerable.Range(0, 5).Any(s.Has)) continue; double cov; var l = Explain(f, s, prior, out cov); if (l.Count == 0 || cov < 0.5) continue;
            var next = (double[][])prior.Clone(); for (int g = 0; g < 5; g++) {
                if (!s.Has(g)) continue; var like = new double[To[g] + 1]; foreach (var o in l) { if (o.P < 1e-4) continue; var w = o.L.G[g]; for (int i = From[g]; i <= To[g]; i++) if (prior[g][i] > 0) like[i] += o.P * w[i] / prior[g][i]; }
                double mean = like.Sum() / (To[g] - From[g] + 1), all = 0; for (int k = 0; k < Miss.Length; k++) { var c = Smear(like, Bells[k], From[g]); for (int i = From[g]; i <= To[g]; i++) all += post[g][k][i] *= 0.97 * c[i] + 0.03 * mean; } foreach (var p in post[g]) for (int i = 0; i < p.Length; i++) p[i] /= all; next[g] = Next(post[g], From[g]);
            }
            prior = next;
        }
        return prior;
    }
    static double[] Next(double[][] post, int from) { var o = new double[post[0].Length]; for (int k = 0; k < Miss.Length; k++) { var c = Smear(post[k], Bells[k], from); for (int i = 0; i < o.Length; i++) o[i] += c[i]; } double all = o.Sum(); for (int i = 0; i < o.Length; i++) o[i] /= all; return o; }

    // ---- the restart timer: the best moments to press
    public class Moment { public uint Press; public double Chance; }
    public static List<Moment> Plan(Forecast f, int[] goal, uint from, int[] limits, double trust, out double random) {
        int total = limits[limits.Length - 1]; random = new Test(goal, Layouts[0]).Room; double top = f.W.Max(); int a = Array.FindIndex(f.W, x => x > top * 0.01), z = Array.FindLastIndex(f.W, x => x > top * 0.01), span = z - a + 1; var score = new double[total]; double kept = 0;
        foreach (var x in f.By) {
            var w = new double[span]; Array.Copy(x.Value, a, w, 0, span); double sum = w.Sum(); if (sum < 0.01) continue; kept += sum; var t = new Test(goal, x.Key); uint first = unchecked(from + (uint)(Lo - Pad + a));
            for (int i = 0; i < total + span; i++) { if (!t.Fits(unchecked(first + (uint)i))) continue; int hi = Math.Min(i, total - 1); for (int j = Math.Max(0, i - span + 1); j <= hi; j++) score[j] += w[i - j]; }
        }
        var l = new List<Moment>(); int q = 0; Moment best = null; for (int j = 0; j < total; j++) { double c = trust * (score[j] + Math.Max(0, 1 - kept) * random) + (1 - trust) * random; if (best == null || c > best.Chance + 1e-9) best = new Moment { Press = unchecked(from + (uint)j), Chance = c }; if (j + 1 == limits[q]) { q++; if (l.Count == 0 || best.Chance > l[l.Count - 1].Chance * 1.05) l.Add(best); } }
        return l;
    }
}
// ---- one restart: when you pressed and what you marked ----
public class Seen {
    public uint Press; public int[] Open = Core.Items.Select(x => x.Full).ToArray(), Sky = { -1, -1, -1, -1, -1, -1, -1 }; public int Char = -1, Spawn = 15;   // Spawn: one bit for every spawn spot it could be, 15 = not marked. Open: one bit for every spot it could still be. Sky: rounds 4 to 10
    public bool Any { get { return Char >= 0 || Spawn != 15 || Sky.Any(x => x >= 0) || Marked > 0; } } public int Marked { get { return Enumerable.Range(0, Open.Length).Count(i => Open[i] != Core.Items[i].Full); } }
    public bool Has(int g) { return g == 0 ? Char >= 0 : g == 4 ? Spawn != 15 : g == 1 ? Open[Core.Fizz] != 3 : g == 2 ? Open.Skip(Core.Part).Any(x => x != 7) : Sky.Any(x => x >= 0); }
    public Seen Copy() { return new Seen { Press = Press, Open = (int[])Open.Clone(), Sky = (int[])Sky.Clone(), Char = Char, Spawn = Spawn }; }
    static string Pack(int[] a) { return string.Concat(a.Select(x => x < 0 ? "-" : x.ToString()).ToArray()); }
    // one line in the settings file:  game <key press> <spots still open, one digit an item> <character> <rounds 4 to 10> <spawn>
    public override string ToString() { return "game " + Press + " " + Pack(Open) + " " + (Char < 0 ? "-" : "" + Char) + " " + Pack(Sky) + " " + (Spawn == 15 ? "-" : Spawn == 1 ? "0" : Spawn == 2 ? "1" : Spawn == 4 ? "2" : Spawn == 8 ? "3" : "" + (char)('a' + Spawn)); }
    public static Seen Parse(string line) {
        var q = line.Split(' '); var s = new Seen(); if (q.Length < 5 || q.Length > 6 || q[0] != "game" || !uint.TryParse(q[1], out s.Press) || !ReadOpen(q[2], s.Open) || q[3].Length != 1 || q[4].Length != 7) return null; s.Char = "0123".IndexOf(q[3][0]); if (q.Length > 5 && q[5].Length == 1) { int k = "0123".IndexOf(q[5][0]), v = q[5][0] - 'a'; s.Spawn = k >= 0 ? 1 << k : v > 0 && v < 15 ? v : 15; }   // games from the first version have no spawn
       
        for (int i = 0; i < 7; i++) { s.Sky[i] = "012".IndexOf(q[4][i]); if (i > 1 && s.Sky[i] > 1) return null; } return s;
    }
    public static bool ReadOpen(string t, int[] open) { if (t.Length != open.Length) return false; for (int i = 0; i < t.Length; i++) { int v = t[i] - '0'; if (v < 1 || v > Core.Items[i].Full) return false; open[i] = v; } return true; }
}
public class Pal { public static Color Bg = Color.FromArgb(24, 26, 31), Card = Color.FromArgb(34, 37, 44), Line = Color.FromArgb(62, 67, 78), Tx = Color.FromArgb(232, 234, 238), Dim = Color.FromArgb(158, 165, 178), On = Color.FromArgb(64, 120, 210), Good = Color.FromArgb(38, 128, 84), Guess = Color.FromArgb(94, 200, 196), Bad = Color.FromArgb(156, 62, 58), Warn = Color.FromArgb(150, 112, 34), Btn = Color.FromArgb(48, 52, 62); }
public class Tog : Button {
    public bool Sel; public Tog(string t, int x, int y, int w, int h) { Text = t; SetBounds(x, y, w, h); UseMnemonic = false; FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0; Font = new Font("Segoe UI", 9f); ForeColor = Pal.Tx; TabStop = false; Set(false); }
    bool here; public void Point(bool on) { if (on == here) return; here = on; Invalidate(); }   // the three keys are on it
    public void Set(bool on) { Sel = on; BackColor = on ? Pal.On : Pal.Btn; }
    // assumed, not entered: only a frame
    public void Frame(bool on) { FlatAppearance.BorderSize = !on ? 0 : Height < 22 ? 1 : 2; if (on) FlatAppearance.BorderColor = Pal.Guess; ForeColor = on ? Pal.Guess : Pal.Tx; }
    // Windows draws the words of a disabled button in black, unreadable here
    bool over; protected override void OnMouseEnter(EventArgs e) { over = true; base.OnMouseEnter(e); } protected override void OnMouseLeave(EventArgs e) { over = false; base.OnMouseLeave(e); }
    protected override void OnPaint(PaintEventArgs e) { Body(e); if (here) using (var p = new Pen(Color.FromArgb(240, 160, 70), 3 * Look.K)) e.Graphics.DrawRectangle(p, 1, 1, Width - 3, Height - 3); }
    void Body(PaintEventArgs e) {
        var none = Color.FromArgb(120, 127, 140); if (Look.K != 1 && FindForm() is ToolForm) {   // the usual button leaves words out if it is small
            var g = e.Graphics; g.Clear(over && Enabled ? ControlPaint.Light(BackColor, 0.2f) : BackColor); int b = FlatAppearance.BorderSize, w = Math.Max(1, Width - 4); if (b > 0) using (var p = new Pen(FlatAppearance.BorderColor, b)) g.DrawRectangle(p, b / 2, b / 2, Width - b, Height - b);
            var f = TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix; int h = TextRenderer.MeasureText(g, Text, Font, new Size(w, 1000), f).Height; TextRenderer.DrawText(g, Text, Font, new Rectangle(2, Math.Max(0, (Height - h) / 2), w, Height), Enabled ? ForeColor : none, f); return;
        }
        base.OnPaint(e); if (Enabled) return; e.Graphics.Clear(BackColor); TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, none, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
// the PC's uptime as the key catcher and the game count it (timeGetTime), but in fractions of a millisecond
public static class Uptime {
    [DllImport("winmm.dll")] static extern uint timeGetTime(); static double off; static bool set;
    static double Sw() { return System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency; }
    // just after the counter steps it is exact, so the largest difference is the right one
    public static void Sync() { double best = double.MinValue, a = Sw(), b; do { b = Sw(); best = Math.Max(best, timeGetTime() - b); } while (b - a < 4); off = best; set = true; }
    public static double Now() { if (!set) Sync(); return Sw() + off; }
    public static double Qpc(double up) { return (up - off) * 10000; }   // the same moment on the sound card's clock, in units of 100 ns
}
// ---- the beeps. They are written into the sound buffer half a second ahead at the exact sample, so a busy PC can't make them late ----
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] public class MMDevices { }
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IMMDevices { void Enum(int a, int b, out IntPtr c); void GetDefault(int flow, int role, out IMMDevice d); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IMMDevice { void Activate(ref Guid id, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IAudioClient {
    void Initialize(int share, uint flags, long buffer, long period, IntPtr format, IntPtr session); void GetBufferSize(out uint n); void GetStreamLatency(out long t); void GetCurrentPadding(out uint n); void IsFormatSupported(int share, IntPtr f, out IntPtr c); void GetMixFormat(out IntPtr f); void GetDevicePeriod(out long a, out long b); void Start(); void Stop(); void Reset(); void SetEventHandle(IntPtr h); void GetService(ref Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
[ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IAudioRender { void GetBuffer(uint n, out IntPtr p); void ReleaseBuffer(uint n, int flags); }
[ComImport, Guid("CD63314F-3FBA-4A1B-812C-EF96358728E7"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] public interface IAudioClock { void GetFrequency(out ulong f); void GetPosition(out ulong pos, out ulong qpc); }
public class Beeper {
    public static float Volume = 0.35f; public string Error; public volatile bool Off; public long Latency; readonly double cue;   // cue: the long beep, in 100 ns units of the PC's precise clock
    public Beeper(double cue) { this.cue = cue; new Thread(Run) { IsBackground = true, Priority = ThreadPriority.Highest }.Start(); }
    public static IAudioClient Open(uint flags, out int rate, out int ch) {
        IMMDevice d; ((IMMDevices)new MMDevices()).GetDefault(0, 0, out d); object o; var id = typeof(IAudioClient).GUID; d.Activate(ref id, 23, IntPtr.Zero, out o); var c = (IAudioClient)o; IntPtr f; c.GetMixFormat(out f);
        bool plain = Marshal.ReadInt16(f, 14) == 32 && (Marshal.ReadInt16(f, 0) == 3 || Marshal.ReadInt16(f, 0) == -2 && Marshal.ReadInt32(f, 24) == 3);
        if (!plain) { f = Marshal.AllocCoTaskMem(18); Marshal.Copy(new short[] { 3, 2, -17536, 0, -9216, 5, 8, 32, 0 }, 0, f, 9); flags |= 0x88000000; }   // 48,000 samples a second, two channels, floats; Windows converts it
        rate = Marshal.ReadInt32(f, 4); ch = Marshal.ReadInt16(f, 2); c.Initialize(0, flags, 5000000, 0, f, IntPtr.Zero); Marshal.FreeCoTaskMem(f); return c;
    }
    void Run() {
        IAudioClient c = null; try {
            int rate, ch; c = Open(0, out rate, out ch); uint size; c.GetBufferSize(out size); c.GetStreamLatency(out Latency); object o; var id = typeof(IAudioRender).GUID; c.GetService(ref id, out o); var r = (IAudioRender)o; id = typeof(IAudioClock).GUID; c.GetService(ref id, out o); var k = (IAudioClock)o;
            ulong freq; k.GetFrequency(out freq); long done = 0; IntPtr p; r.GetBuffer(size / 2, out p); r.ReleaseBuffer(size / 2, 2); done = size / 2; c.Start(); var zero = new List<double>(); var start = new long[5]; var buf = new float[size * ch];
            while (!Off) {
                ulong pos, q; k.GetPosition(out pos, out q); if (pos > 0) zero.Add(q - pos * 1e7 / freq); if (zero.Count > 25) zero.RemoveAt(0);
                double z = zero.Count == 0 ? 0 : zero.OrderBy(x => x).ElementAt(zero.Count / 2); uint pad; c.GetCurrentPadding(out pad); int n = (int)(size - pad); if (zero.Count < 5) n = Math.Min(n, Math.Max(0, (int)(size / 2 - pad)));
                if (n > 0) {
                    Array.Clear(buf, 0, buf.Length); if (zero.Count > 0) for (int b = 4; b >= 0; b--) {
                        if (start[b] == 0) { long s = (long)Math.Round((cue - b * 1e7 - z) / 1e7 * rate); if (s > done + n) continue; start[b] = s < done ? -1 : s; }   // fixed once the writing gets there; -1 = too late for this one
                        if (start[b] < 0) continue; int len = rate * (b > 0 ? 60 : 180) / 1000; double hz = b > 0 ? 660 : 1320; for (long i = Math.Max(done, start[b]); i < Math.Min(done + n, start[b] + len); i++) { long t = i - start[b]; double e = Math.Min(1, Math.Min((t + 1) / (rate * 0.001), (len - t) / (rate * 0.01))); for (int x = 0; x < ch; x++) buf[(i - done) * ch + x] = (float)(Volume * e * Math.Sin(2 * Math.PI * hz * t / rate)); }
                    }
                    r.GetBuffer((uint)n, out p); Marshal.Copy(buf, 0, p, n * ch); r.ReleaseBuffer((uint)n, 0); done += n;
                }
                if (zero.Count > 0 && q > cue + 4e6) break; Thread.Sleep(15);
            }
        } catch (Exception e) { Error = e.Message; } finally { if (c != null) try { c.Stop(); Marshal.ReleaseComObject(c); } catch { } }
    }
}
// ---- what the timer page draws itself ----
public class ClockPanel : Panel, IDrawn { new int Width { get { return (int)Math.Round(base.Width / Look.K); } } new int Height { get { return (int)Math.Round(base.Height / Look.K); } }
    public string Big = "", Small = ""; public int Lamps; public bool Go; public double Went;   // Went: when it switched to GO, for the tests
    public ClockPanel() { DoubleBuffered = true; BackColor = Pal.Bg; }
    public void Set(string big, string small, int lamps, bool go) { if (big == Big && small == Small && lamps == Lamps && go == Go) return; Big = big; Small = small; Lamps = lamps; if (go && !Go) Went = Uptime.Now(); Go = go; Invalidate(); }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.ScaleTransform(Look.K, Look.K); g.SmoothingMode = SmoothingMode.AntiAlias; if (Go) g.Clear(Pal.Good); using (var f = new Font("Segoe UI", Big.Length > 7 ? 42 : 50, FontStyle.Bold)) Look.DrawText(g, Big, f, new Rectangle(0, 0, Width, 92), Pal.Tx, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        for (int i = 0; i < 5; i++) using (var b = new SolidBrush(i < Lamps ? (Go ? Pal.Tx : Color.FromArgb(240, 160, 70)) : Pal.Btn)) g.FillEllipse(b, Width / 2 - 14 + (i - 2) * 46, 94, 28, 28);
        using (var f = new Font("Segoe UI", 9f)) Look.DrawText(g, Small, f, new Rectangle(0, 126, Width, 22), Go ? Pal.Tx : Pal.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
// the window where you put the marking steps in your own order. Every change counts right away
public class OrderBox : Form {
    public static int[] Read(string line, int[] normal, int gone = -1, int instead = 0) { try { var l = line.Substring(6).Split(',').Select(int.Parse).ToArray(); if (gone >= 0 && l.Contains(gone)) l = l.Where(x => x != gone).Concat(new[] { instead }).ToArray(); if (l.Distinct().Count() == l.Length && l.All(x => normal.Contains(x))) l = l.Concat(normal.Where(x => !l.Contains(x))).ToArray(); return l.OrderBy(x => x).SequenceEqual(normal.OrderBy(x => x)) ? l : null; } catch { return null; } }   // null: not an order of these steps
    public static string Write(int[] steps) { return "order " + string.Join(",", steps.Select(x => "" + x).ToArray()); }
    public OrderBox(string map, int[] normal, int[] steps, Func<int, string> name, Action<int[]> changed, Action reset) {
        var now = (int[])steps.Clone(); int n = now.Length; BackColor = Pal.Card; ForeColor = Pal.Tx; Font = new Font("Segoe UI", 9f); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent; Text = "Marking order - " + map; ClientSize = new Size(430, 98 + 36 * n);
        Controls.Add(new Label { Text = "Your keys go through these from top to bottom. You can drag a row by its title too.", ForeColor = Pal.Dim, Bounds = new Rectangle(14, 12, 412, 18) }); var row = new Label[n]; Action show = () => { for (int i = 0; i < n; i++) { string t = name(now[i]); row[i].Text = (i + 1) + ".  " + char.ToUpper(t[0]) + t.Substring(1); } };
        Action<int, int> swap = (i, k) => { if (k < 0 || k >= n) return; int t = now[i]; now[i] = now[k]; now[k] = t; show(); changed((int[])now.Clone()); };
        for (int i = 0; i < n; i++) { int q = i, y = 40 + 36 * i; row[i] = new Label { BackColor = Pal.Btn, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0), UseMnemonic = false, Bounds = new Rectangle(14, y, 280, 32) }; Controls.Add(row[i]); var up = new Tog("Up", 298, y, 56, 32); up.Click += delegate { swap(q, q - 1); }; up.Enabled = i > 0; Controls.Add(up); var down = new Tog("Down", 358, y, 58, 32); down.Click += delegate { swap(q, q + 1); }; down.Enabled = i < n - 1; Controls.Add(down); }
        var back = new Tog("Normal order", 14, 52 + 36 * n, 130, 30); back.Click += delegate { now = (int[])normal.Clone(); show(); reset(); changed((int[])now.Clone()); }; Controls.Add(back); var done = new Tog("Done", 298, 52 + 36 * n, 118, 30); done.Click += delegate { Close(); }; Controls.Add(done); show(); Shown += delegate { ActiveControl = null; };
    }
}
// ==== the window: any size, and see-through if you like ====
// There is no Windows title bar: drag any empty spot to move it, an edge or corner to resize it
// Everything is laid out for 1296 x 746 and drawn K times that size
public interface IDrawn { }   // it draws its own words, through Look, in the sizes of the 1296 x 746 window
public static class Look {
    public static float K = 1; static readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();
    public static Font Big(Font f) { return K == 1 ? f : Get(f.Size, f.Style); }
    public static Font Get(float size, FontStyle style) { string key = K + "|" + size + "|" + style; Font f; if (!fonts.TryGetValue(key, out f)) fonts[key] = f = new Font("Segoe UI", size * K, style); return f; }
    static readonly Dictionary<float, Font> plain = new Dictionary<float, Font>(); public static Font Plain(float size) { Font f; if (!plain.TryGetValue(size, out f)) plain[size] = f = new Font("Segoe UI", size); return f; }
    public static int Up(float x) { return (int)Math.Round(x * K); }
    public static Rectangle Up(Rectangle r) { int x = Up(r.X), y = Up(r.Y); return new Rectangle(x, y, Up(r.Right) - x, Up(r.Bottom) - y); }
    public static void DrawText(Graphics g, string t, Font f, Rectangle r, Color c, TextFormatFlags flags) { var s = g.Save(); g.ResetTransform(); TextRenderer.DrawText(g, t, Big(f), Up(r), c, flags | TextFormatFlags.NoPrefix); g.Restore(s); }   // the words are placed in real pixels
    public static void DrawText(Graphics g, string t, Font f, Point p, Color c, TextFormatFlags flags) { var s = g.Save(); g.ResetTransform(); TextRenderer.DrawText(g, t, Big(f), new Point(Up(p.X), Up(p.Y)), c, flags | TextFormatFlags.NoPrefix); g.Restore(s); }
    public static Size MeasureText(Graphics g, string t, Font f, Size s, TextFormatFlags flags) { if (K == 1) return TextRenderer.MeasureText(g, t, f, s, flags); var w = g.Save(); g.ResetTransform(); var z = TextRenderer.MeasureText(g, t, Big(f), s.IsEmpty ? s : new Size(Up(s.Width), Up(s.Height)), flags); g.Restore(w); return new Size((int)Math.Ceiling(z.Width / K), (int)Math.Ceiling(z.Height / K)); }
}
public class Slider : Control, IDrawn {
    public int Value; public readonly int Max; public event Action Moved; public Slider(int max) { Max = max; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.Selectable, false); Cursor = Cursors.Hand; TabStop = false; }
    void To(int x) { float side = 8 * Look.K; int v = Math.Max(0, Math.Min(Max, (int)Math.Round((x - side) / (Width - 2 * side) * Max))); if (v == Value) return; Value = v; Invalidate(); if (Moved != null) Moved(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) To(e.X); } protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (e.Button == MouseButtons.Left) To(e.X); }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.Clear(BackColor); g.SmoothingMode = SmoothingMode.AntiAlias; float k = Look.K, y = Height / 2f, x = 8 * k + (Width - 16 * k) * Value / Max;
        using (var a = new Pen(Pal.Line, 4 * k)) g.DrawLine(a, 8 * k, y, Width - 8 * k, y); using (var a = new Pen(Pal.On, 4 * k)) if (Value > 0) g.DrawLine(a, 8 * k, y, x, y); using (var b = new SolidBrush(Pal.Tx)) g.FillEllipse(b, x - 7 * k, y - 7 * k, 14 * k, 14 * k);
    }
}
public abstract partial class ToolForm : Form {
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l); public struct Edges { public int Left, Top, Right, Bottom; }
    public Func<int, bool> Mute; protected override bool ProcessCmdKey(ref Message m, Keys k) { return Mute != null && Mute((int)(k & Keys.KeyCode)) || base.ProcessCmdKey(ref m, k); }   // keys the tool listens to don't press its buttons too
    class Part { public Control C; public Rectangle R; public float Size; public FontStyle Style; public int Drop; }
    const int W = 1296, H = 746, Bar = 18; const float Least = 0.6f; List<Part> parts; string lookFile; Slider clear; Label lClear; bool dragging; int applied; static Point? last; int grab; bool full; Point from; Rectangle start, normal;   // grab: 9 = moving, 1 to 8 = an edge or corner. normal: where it was before it filled the screen
    // call it when everything is on the window
    protected void Finish(string data) {
        lookFile = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(data)), "rng_tool_window.txt"); FormBorderStyle = FormBorderStyle.None; ResizeRedraw = true; Look.K = 1; foreach (Control c in Controls) c.Top += Bar;
        Word(Text, 26, 400).Top = 7; Button("\u2013", 1184, delegate { WindowState = FormWindowState.Minimized; }); Button("\u25A1", 1218, delegate { Fill(!full); }); Button("\u00D7", 1252, Close);
        Word("Transparency", 26, 86); clear = new Slider(80) { BackColor = Pal.Bg }; clear.SetBounds(112, 697 + Bar, 200, 22); Controls.Add(clear); lClear = Word("0%", 318, 40); clear.Moved += See; var t = new Tog("Normal size", 366, 696 + Bar, 100, 24); t.Click += delegate { full = false; ClientSize = Fits(1); }; Controls.Add(t); var q0 = new Tog("Rename places", 474, 696 + Bar, 112, 24); q0.Click += delegate { Rename(); }; Controls.Add(q0); var q1 = new Tog("Spawn groups", 594, 696 + Bar, 104, 24); q1.Click += delegate { Regroup(); }; Controls.Add(q1);
        parts = new List<Part>(); Note(this); float zoom = 1; int v; float z; bool max = false;
        try { if (File.Exists(lookFile)) foreach (var l in File.ReadAllLines(lookFile)) { if (l.StartsWith("zoom ") && float.TryParse(l.Substring(5), NumberStyles.Float, CultureInfo.InvariantCulture, out z) && z >= Least && z < 10) zoom = z; else if (l.StartsWith("transparency ") && int.TryParse(l.Substring(13), out v)) clear.Value = Math.Max(0, Math.Min(clear.Max, v)); else if (l == "maximized") max = true; else if (l.StartsWith("place ") && last == null) { var q = l.Substring(6).Split(' '); last = new Point(int.Parse(q[0]), int.Parse(q[1])); } } } catch { }
        ClientSize = Fits(zoom); See(); Apply(); StartPosition = FormStartPosition.CenterScreen;
        if (last != null && Screen.AllScreens.Any(s => s.WorkingArea.Contains(new Point(last.Value.X + 60, last.Value.Y + 10)))) { StartPosition = FormStartPosition.Manual; Location = last.Value; }   // another map opens where this one was
        if (max) Shown += delegate { Fill(true); }; Hold(this); foreach (var p in parts) if (p.C is Label && !IsTitle(p.C) || p.C is Panel) Hold(p.C); Handles();
        FormClosing += delegate { var b = full ? normal : WindowState == FormWindowState.Normal ? Bounds : RestoreBounds; last = b.Location; try { File.WriteAllLines(lookFile, new[] { "zoom " + Math.Max(Least, b.Width / (float)W).ToString("0.0000", CultureInfo.InvariantCulture), "transparency " + clear.Value, "place " + b.X + " " + b.Y }.Concat(full ? new[] { "maximized" } : new string[0]).ToArray()); } catch { } };
    }
    void Button(string t, int x, Action a) { var b = new Tog(t, x, 5, 32, 20); b.BackColor = Pal.Bg; b.Click += delegate { a(); }; Controls.Add(b); }
    // Windows minimizes it from the taskbar only with these two
    protected override CreateParams CreateParams { get { var c = base.CreateParams; c.Style |= 0x20000 | 0x80000; return c; } }
    protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); using (var p = new Pen(Pal.Line)) e.Graphics.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1); }
    void Fill(bool on) { if (on == full) return; if (on) { normal = Bounds; full = true; Bounds = Screen.FromControl(this).WorkingArea; } else { full = false; Bounds = normal; } }
    // moving and resizing
    int Side(Point p) {
        if (full) return 0; float m = Math.Max(6, 8 * Look.K), c = 20 * Look.K; int w = ClientSize.Width, h = ClientSize.Height; bool l = p.X < m, r = p.X >= w - m, t = p.Y < Math.Min(m, 5 * Look.K), b = p.Y >= h - m; if (!l && !r && !t && !b) return 0;
        bool l2 = p.X < c, r2 = p.X >= w - c, t2 = p.Y < c, b2 = p.Y >= h - c; return t2 && l2 ? 4 : t2 && r2 ? 5 : b2 && l2 ? 7 : b2 && r2 ? 8 : l ? 1 : r ? 2 : t ? 3 : 6;
    }
    void Hold(Control c) {
        c.MouseDown += (o, e) => { if (e.Button != MouseButtons.Left) return; int side = c == this ? Side(e.Location) : 0; if (side == 0 && e.Clicks == 2) { Fill(!full); return; } if (full) return; grab = side == 0 ? 9 : side; from = Cursor.Position; start = Bounds; dragging = grab < 9; };
        c.MouseMove += (o, e) => {
            if (c == this && grab == 0) { int s = Side(e.Location); Cursor = s == 1 || s == 2 ? Cursors.SizeWE : s == 3 || s == 6 ? Cursors.SizeNS : s == 4 || s == 8 ? Cursors.SizeNWSE : s == 5 || s == 7 ? Cursors.SizeNESW : Cursors.Default; } if (grab == 0) return; if (e.Button != MouseButtons.Left) { Drop(); return; }
            var at = Cursor.Position; int dx = at.X - from.X, dy = at.Y - from.Y; if (grab == 9) { Location = new Point(start.X + dx, start.Y + dy); return; }
            var r = new Edges { Left = start.Left, Top = start.Top, Right = start.Right, Bottom = start.Bottom }; if (grab == 1 || grab == 4 || grab == 7) r.Left = Math.Min(r.Left + dx, r.Right - (int)(W * Least)); if (grab == 2 || grab == 5 || grab == 8) r.Right = Math.Max(r.Right + dx, r.Left + (int)(W * Least)); if (grab == 3) r.Top = Math.Min(r.Top + dy, r.Bottom - (int)(H * Least)); if (grab == 6) r.Bottom = Math.Max(r.Bottom + dy, r.Top + (int)(H * Least));
            r = Shape(r, grab); var b = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom); if (b != Bounds) Bounds = b;
        };
        c.MouseUp += (o, e) => Drop(); if (c == this) c.MouseLeave += delegate { if (grab == 0) Cursor = Cursors.Default; };
    }
    void Drop() { bool sized = dragging; grab = 0; dragging = false; if (sized) Apply(); }
    Label Word(string t, int x, int w) { var l = new Label { Text = t, ForeColor = Pal.Dim, Font = new Font("Segoe UI", 9f), UseMnemonic = false }; l.SetBounds(x, 699 + Bar, w, 20); Controls.Add(l); return l; }
    // it can't get so clear that you lose it
    void See() { Opacity = 1 - clear.Value / 100.0; lClear.Text = clear.Value + "%"; }
    // no bigger than the screen
    Size Fits(float k) { var s = Screen.FromPoint(last ?? Cursor.Position).WorkingArea; var edge = SizeFromClientSize(new Size(W, H)) - new Size(W, H); k = Math.Max(Least, Math.Min(k, Math.Min((s.Width - edge.Width) / (float)W, (s.Height - edge.Height) / (float)H))); return new Size((int)Math.Round(W * k), (int)Math.Round(H * k)); }
    void Note(Control c) { foreach (Control x in c.Controls) { var m = x as ComboBox; parts.Add(new Part { C = x, R = x.Bounds, Size = x.Font.Size, Style = x.Font.Style, Drop = m == null ? 0 : m.DropDownWidth }); if (m == null) Note(x); } }
    protected override void OnClientSizeChanged(EventArgs e) { base.OnClientSizeChanged(e); if (parts != null && !(dragging && Math.Abs(unchecked(Environment.TickCount - applied)) < 60)) Apply(); }
    void Apply() {
        var s = ClientSize; if (parts == null || WindowState == FormWindowState.Minimized || s.Width < 50 || s.Height < 50) return; float k = Math.Min(s.Width / (float)W, s.Height / (float)H); k = Math.Abs(k - 1) < 0.005f ? 1 : (float)Math.Floor(k * 100 + 0.01f) / 100; int dx = Math.Max(0, (s.Width - (int)(W * k)) / 2), dy = Math.Max(0, (s.Height - (int)(H * k)) / 2); Look.K = k;
        bool still = false; try { if (Visible) { SendMessage(Handle, 11, IntPtr.Zero, IntPtr.Zero); still = true; } } catch { }
        SuspendLayout(); foreach (var p in parts) { if (!(p.C is IDrawn)) { var f = Look.Get(p.Size, p.Style); if (p.C.Font != f) p.C.Font = f; } var r = Look.Up(p.R); if (p.C.Parent == this) r.Offset(dx, dy); p.C.Bounds = r; if (p.Drop > 0) ((ComboBox)p.C).DropDownWidth = Math.Max(1, Look.Up(p.Drop)); } ResumeLayout();
        if (still) try { SendMessage(Handle, 11, new IntPtr(1), IntPtr.Zero); } catch { } Invalidate(true); applied = Environment.TickCount;
    }
    // dragging an edge keeps the shape, so there are no empty borders
    public static Edges Shape(Edges r, int side) {
        if (side == 3 || side == 6) { r.Right = r.Left + (int)Math.Round((r.Bottom - r.Top) * (double)W / H); return r; }
        int h = (int)Math.Round((r.Right - r.Left) * (double)H / W); if (side == 4 || side == 5) r.Top = r.Bottom - h; else r.Bottom = r.Top + h; return r;
    }
}
// ==== the keys: click a button, then press the key you want ====
public class KeyPick { public string Name, Label; public int Vk, After; public string Shown { get { return Label ?? Name; } } }   // Name: how it is saved. After: 0 = the key restarts right away, otherwise which press of it after Esc confirms the restart in the pause menu
public static class KeyNames {
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint how);
    static KeyPick Kp(string n, int vk, int after) { return new KeyPick { Name = n, Vk = vk, After = after }; }
    public static readonly KeyPick None = Kp("Pick one", 0, 0), Off = Kp("Off", 0, 0);
    public static readonly KeyPick[] Menus = new[] { Kp("click", 1, 0), Kp("Enter", 13, 0), Kp("Space", 32, 0) }.SelectMany(k => new[] { "1st", "2nd", "3rd" }.Select((n, i) => Kp("Menu: " + n + " " + k.Name + " after Esc", k.Vk, i + 1))).ToArray();
    static readonly List<KeyPick> all = Enumerable.Range(1, 24).Select(i => Kp("F" + i, 0x6F + i, 0)).Concat(new[] { Kp("Insert", 0x2D, 0), Kp("Home", 0x24, 0), Kp("End", 0x23, 0), Kp("Page Up", 0x21, 0), Kp("Page Down", 0x22, 0), Kp("Delete", 0x2E, 0), Kp("Mouse 3", 4, 0), Kp("Mouse 4", 5, 0), Kp("Mouse 5", 6, 0),
        Kp("Backspace", 8, 0), Kp("Tab", 9, 0), Kp("Enter", 13, 0), Kp("Pause", 0x13, 0), Kp("Caps Lock", 0x14, 0), Kp("Space", 0x20, 0), Kp("Left", 0x25, 0), Kp("Up", 0x26, 0), Kp("Right", 0x27, 0), Kp("Down", 0x28, 0), Kp("Print Screen", 0x2C, 0), Kp("Num Lock", 0x90, 0), Kp("Scroll Lock", 0x91, 0), Kp("Left Shift", 0xA0, 0), Kp("Right Shift", 0xA1, 0), Kp("Left Ctrl", 0xA2, 0), Kp("Right Ctrl", 0xA3, 0),
        Kp("Numpad *", 0x6A, 0), Kp("Numpad +", 0x6B, 0), Kp("Numpad -", 0x6D, 0), Kp("Numpad .", 0x6E, 0), Kp("Numpad /", 0x6F, 0) }).Concat(Enumerable.Range(0, 10).Select(i => Kp("Numpad " + i, 0x60 + i, 0))).Concat(Enumerable.Range(0, 10).Select(i => Kp("" + i, 0x30 + i, 0))).Concat(Enumerable.Range(0, 26).Select(i => Kp("" + (char)(65 + i), 0x41 + i, 0))).ToList();
    // not the left and right mouse button, Esc, Alt or the Windows key. The game or Windows needs those
    public static bool Fits(int vk) { return vk >= 4 && vk <= 6 || vk >= 8 && vk < 0xE5 && !(vk >= 0x10 && vk <= 0x12 || vk >= 0x15 && vk <= 0x1F && vk != 0x1B || vk == 27 || vk == 0x5B || vk == 0x5C || vk == 0xA4 || vk == 0xA5); }
    // any other key is saved by its number and shown as the sign it has on your keyboard
    public static KeyPick Of(int vk) {
        if (!Fits(vk)) return null; var k = all.Find(x => x.Vk == vk); if (k != null) return k; k = Kp("Key " + vk, vk, 0); try { char c = (char)(MapVirtualKey((uint)vk, 2) & 0x7FFF); if (c > 32) k.Label = "" + char.ToUpper(c); } catch { } all.Add(k); return k;
    }
    public static KeyPick Read(string name) { int vk; return name == Off.Name ? Off : name == None.Name ? None : Menus.FirstOrDefault(k => k.Name == name) ?? all.Find(k => k.Name == name) ?? (name.StartsWith("Key ") && int.TryParse(name.Substring(4), out vk) ? Of(vk) : null); }
    public static string Short(KeyPick k) { return k.Shown.Replace("Numpad ", "Num ").Replace("Page Up", "PgUp").Replace("Page Down", "PgDn").Replace("Insert", "Ins").Replace("Delete", "Del").Replace("Backspace", "Bksp").Replace("Print Screen", "PrtSc").Replace("Scroll Lock", "ScrLk").Replace("Left ", "L ").Replace("Right ", "R ").Replace(" Lock", "Lk"); }
    public static string Hint(KeyPick k) { return k.Vk == 0 ? "" : Short(k).Replace("Num ", "N").Replace("Mouse ", "M") + ": "; }
}
// the restart key and the four marking keys, with their buttons
public class KeySet {
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k); public static bool Down(int vk) { return vk != 0 && (GetAsyncKeyState(vk) & 0x8000) != 0; }
    public volatile KeyPick Restart = KeyNames.None; public readonly KeyPick[] Mark = new[] { "F2", "F3", "F4", "F5" }.Select(KeyNames.Read).ToArray();
    public bool Three; public volatile bool Hush; Tog way; readonly ToolForm form; readonly Tog[] box = new Tog[5]; readonly Action save, show; readonly bool[] was = new bool[256]; volatile int on = -1; volatile bool fresh; int ended = Environment.TickCount - 1000; string note = ""; readonly System.Windows.Forms.Timer quiet = new System.Windows.Forms.Timer { Interval = 6000 };   // on: the button that waits for a key, 0 = restart, 1 to 4 = marking keys, -1 = none
    public KeySet(ToolForm f, Control p, Action save, Action show) {
        form = f; this.save = save; this.show = show; for (int i = 0; i < 5; i++) { int q = i; var b = box[i] = i == 0 ? new Tog("", 92, 42, 160, 26) : new Tog("", 14 + 60 * (i - 1), 604, 58, 24); b.Font = new Font("Segoe UI", 8.25f); b.Click += delegate { if (on == q) End(); else Begin(q); }; b.MouseUp += (o, e) => { if (q > 0 && e.Button == MouseButtons.Right) { on = -1; Set(q, KeyNames.Off); } }; p.Controls.Add(b); }
        var menu = new ContextMenuStrip(); menu.Items.Add(new ToolStripMenuItem("Which press after Esc confirms the restart?") { Enabled = false }); foreach (var k in KeyNames.Menus) { var x = k; menu.Items.Add(k.Name.Substring(6), null, delegate { Set(0, x); }); } box[0].MouseUp += (o, e) => { if (e.Button != MouseButtons.Right) return; End(); menu.Show(box[0], new Point(0, box[0].Height)); };
        way = new Tog("", 14, 580, 92, 21) { Font = new Font("Segoe UI", 8.25f) }; way.Click += delegate { End(); Three = !Three; note = ""; Lay(); this.save(); this.show(); }; p.Controls.Add(way);
        quiet.Tick += delegate { quiet.Stop(); note = ""; this.show(); }; f.Deactivate += delegate { End(); }; f.FormClosing += delegate { on = -1; quiet.Stop(); }; f.Mute = vk => on >= 0 || unchecked(Environment.TickCount - ended) < 400 || Restart.Vk == vk || Mark.Any(k => k.Vk == vk);
    }
    // four keys pick an option each. Three keys: next, confirm, back. They are the first three of the same four, so the two ways can't clash
    void Lay() { for (int i = 1; i < 5; i++) form.Place(box[i], Three ? new Rectangle(14 + 80 * Math.Min(2, i - 1), 604, 78, 24) : new Rectangle(14 + 60 * (i - 1), 604, 58, 24)); box[4].Visible = !Three; }
    public bool Ready { get { return Three ? Mark[1].Vk != 0 : Mark.Any(x => x.Vk != 0); } }
    string Job(int j) { return !Three ? "marking key " + (j + 1) : j == 0 ? "the next key" : j == 1 ? "the confirm key" : j == 2 ? "the back key" : "the fourth of the 4 keys"; }
    void Begin(int i) { quiet.Stop(); note = ""; form.ActiveControl = null; fresh = true; on = i; show(); }
    void End() { if (on < 0) return; on = -1; ended = Environment.TickCount; show(); }
    // a click anywhere but on the waiting button calls it off. A click on that button does so by itself
    void Away() { if (on >= 0 && !box[on].RectangleToScreen(box[on].ClientRectangle).Contains(Cursor.Position)) End(); }
    void Tell(string t) { note = t; quiet.Stop(); quiet.Start(); }
    // one key can only do one thing: the last choice gets it, and what had it before is off
    void Set(int i, KeyPick k) {
        ended = Environment.TickCount; if (k == null) { show(); return; } note = ""; if (i == 0) { Restart = k; Clash(); }
        else {
            if (k.Vk != 0 && k.Vk == Restart.Vk) { Restart = KeyNames.None; Tell(k.Shown + " was your restart key. The restart key is not set now. Click its button to set another."); }
            int j = k.Vk == 0 ? -1 : Array.FindIndex(Mark, x => x.Vk == k.Vk); if (j >= 0 && j != i - 1) { Mark[j] = KeyNames.Off; Tell(k.Shown + " was " + Job(j) + ". That one is off now. Click its button to set another."); } Mark[i - 1] = k;
        }
        save(); show();
    }
    void Clash() { for (int j = 0; j < 4; j++) if (Restart.Vk != 0 && Mark[j].Vk == Restart.Vk) { Tell(Restart.Shown.Replace("Menu: ", "") + " restarts the game now, so " + Job(j) + " is off. Click its button to set another."); Mark[j] = KeyNames.Off; } }
    // for the hint at the top left: what the waiting button wants, or what just happened. Empty most of the time
    public string Say { get { return on == 0 ? "Press your restart key now, the one you bound to fast_restart. Esc keeps it as it was. Pause menu instead? Right-click the button." : on > 0 ? "Press the key or mouse button for " + Job(on - 1) + ". Esc keeps it as it was. Right-click the button to turn it off." : note; } }
    public void Show() { way.Text = Three ? "Mark: 3 keys" : "Mark: 4 keys"; for (int i = 0; i < 5; i++) { var k = i == 0 ? Restart : Mark[i - 1]; string t = on == i ? i == 0 ? "Press a key" : "Press..." : k == KeyNames.None ? "Click to set" : k.After > 0 ? k.Name.Substring(6)   : (!Three || i == 0 ? "" : i == 1 ? "Next: " : i == 2 ? "OK: " : "Back: ") + KeyNames.Short(k); if (box[i].Text != t) box[i].Text = t; if (box[i].Sel != (on == i)) box[i].Set(on == i); } }
    // the saved lines. False: it is another kind of line
    public bool Read(string l) {
        if (l.StartsWith("key ")) { var k = KeyNames.Read(l.Substring(4)); if (k != null && k != KeyNames.Off) Restart = k; } else if (l.StartsWith("marks ")) { var n = l.Substring(6).Split(','); for (int i = 0; i < 4 && i < n.Length; i++) { var k = KeyNames.Read(n[i]); if (k != null && k.After == 0 && k != KeyNames.None) Mark[i] = k; } } else if (l.StartsWith("mode ")) Three = l == "mode 3"; else return false;
        return true;
    }
    public void Settle() { Clash(); note = ""; quiet.Stop(); for (int i = 1; i < 4; i++) if (Mark[i].Vk != 0 && Mark.Take(i).Any(k => k.Vk == Mark[i].Vk)) Mark[i] = KeyNames.Off; Lay(); }
    public string[] Lines { get { return new[] { "key " + Restart.Name, "marks " + string.Join(",", Mark.Select(k => k.Name).ToArray()), Three ? "mode 3" : "mode 4" }; } }
    // called all the time by the thread that watches the keys. True: a button waits for a key, so nothing else may listen
    public bool Poll(Action<Action> send) {
        int i = on; if (i < 0) return Hush; bool start = fresh, alt = Down(0x12); fresh = false; int got = 0;
        for (int vk = 1; vk < 0xE5; vk++) { if (vk != 1 && vk != 27 && !KeyNames.Fits(vk)) continue; bool d = Down(vk); if (d && !was[vk] && !start && got == 0) got = vk; was[vk] = d; }
        if (got == 0 || alt && got > 6) return true; if (got == 1) { send(Away); return true; } if (on != i) return true; if (got == 27) { send(End); return true; } on = -1; send(() => Set(i, KeyNames.Of(got))); return true;
    }
}
// ==== your own order, your own names, and marking with three keys ====
public class NameSet { public int Id; public string Title; public string[] Now, First; static readonly Dictionary<string[], string[]> firsts = new Dictionary<string[], string[]>();
    public NameSet(int id, string title, string[] now) { Id = id; Title = title; Now = now; if (!firsts.TryGetValue(now, out First)) firsts[now] = First = (string[])now.Clone(); First.CopyTo(Now, 0); } }   // First: the names the tool came with
public abstract partial class ToolForm {
    // ---- rows you can drag by their title, up and down within their own part of the window
    class Block { public int Id, Group, Y, H; public Control P; public Label Title; public Control[] C; }
    readonly List<Block> blocks = new List<Block>(); int[][] firstRows; Block held; bool shifted; ToolTip tip; protected KeySet keys; protected int[] steps;   // steps: the order you mark in
    protected static Control[] Since(Control p, int n) { return p.Controls.Cast<Control>().Skip(n).ToArray(); }
    protected void Take(int group, int id, int y, int h, params Control[] c) { blocks.Add(new Block { Id = id, Group = group, Y = y, H = h, P = c[0].Parent, Title = c.OfType<Label>().First(), C = c }); }
    int Groups { get { return blocks.Max(b => b.Group) + 1; } } Block[] Rows(int group) { return blocks.Where(b => b.Group == group).OrderBy(b => b.Y).ToArray(); } protected int[] OrderOf(int group) { return Rows(group).Select(b => b.Id).ToArray(); }
    bool IsTitle(Control c) { return blocks.Any(b => b.Title == c); } protected Label TitleOf(int id) { var b = blocks.Find(x => x.Id == id); return b == null ? null : b.Title; }
    public void Place(Control c, Rectangle r) { var p = parts.Find(x => x.C == c); p.R = r; c.Bounds = Look.Up(r); }
    void Arrange(int group, int[] ids) { var l = Rows(group); if (l.Length == 0) return; int y = l[0].Y; foreach (int id in ids) { var b = l.First(x => x.Id == id); int by = y - b.Y; if (by != 0) foreach (var c in b.C) { var r = parts.Find(x => x.C == c).R; r.Offset(0, by); Place(c, r); } b.Y = y; y += b.H; } }
    void Handles() {
        firstRows = Enumerable.Range(0, Groups).Select(OrderOf).ToArray(); tip = new ToolTip(); foreach (var x in blocks) {
            var b = x; if (Rows(b.Group).Length < 2) continue; b.Title.Cursor = Cursors.SizeNS; tip.SetToolTip(b.Title, "Drag to change the order"); b.Title.MouseDown += (o, e) => { if (e.Button != MouseButtons.Left) return; held = b; shifted = false; b.Title.ForeColor = Pal.Guess; };
            var ink = b.Title.ForeColor; Action drop = () => { if (held == null) return; held = null; b.Title.ForeColor = ink; if (shifted) { for (int g = 0; g < Groups; g++) steps = Refit(steps, OrderOf(g)); Reordered(); } }; b.Title.MouseUp += delegate { drop(); };
            b.Title.MouseMove += (o, e) => { if (held != b) return; if (e.Button != MouseButtons.Left) { drop(); return; } int y = (int)(b.P.PointToClient(Cursor.Position).Y / Look.K); while (true) {
                var l = Rows(b.Group); int i = Array.IndexOf(l, b); if (i + 1 < l.Length && y > b.Y + Math.Max(b.H, l[i + 1].H)) { l[i] = l[i + 1]; l[i + 1] = b; } else if (i > 0 && y < b.Y && y < l[i - 1].Y + b.H) { l[i] = l[i - 1]; l[i - 1] = b; } else break; shifted = true; Arrange(b.Group, l.Select(q => q.Id).ToArray()); } };
        }
    }
    // the things that are in both lists, put in the order of the second one. The rest stays where it is
    static int[] Refit(int[] list, int[] order) { var q = new Queue<int>(order.Where(x => list.Contains(x))); return list.Select(x => order.Contains(x) ? q.Dequeue() : x).ToArray(); }
    protected void Follow() { for (int g = 0; g < Groups; g++) Arrange(g, Refit(OrderOf(g), steps)); }
    protected void FirstRows() { for (int g = 0; g < Groups; g++) Arrange(g, firstRows[g]); }
    protected abstract void Reordered();

    // ---- names. The tool only counts spots by number, so a new name changes nothing else
    protected readonly List<NameSet> named = new List<NameSet>();
    protected string[] OwnLines { get { return new[] { "rows " + string.Join(";", Enumerable.Range(0, Groups).Select(g => string.Join(",", OrderOf(g).Select(x => "" + x).ToArray())).ToArray()) }.Concat(named.SelectMany(n => Enumerable.Range(0, n.Now.Length).Where(i => n.Now[i] != n.First[i]).Select(i => "name " + n.Id + " " + i + " " + n.Now[i]))).Concat(groups.Select(g => "group " + g.Set + " " + g.Name)).ToArray(); } }
    protected int gone = -1, instead;   // a row from an earlier version, and the one that took its place
    protected bool OwnLine(string l) {
        if (l.StartsWith("rows ")) { var g = l.Substring(5).Split(';'); for (int i = 0; i < g.Length && i < Groups; i++) { var o = g[i] == "" ? null : OrderBox.Read("order " + g[i], firstRows[i], gone, instead); if (o != null) Arrange(i, o); } return true; } if (l.StartsWith("group ")) { var a = l.Split(new[] { ' ' }, 3); int set; if (a.Length == 3 && int.TryParse(a[1], out set) && set > 0 && set <= AllSpots) read.Add(new SpawnGroup { Set = set, Name = a[2].Trim() }); return true; } if (!l.StartsWith("name ")) return false;
        var p = l.Split(new[] { ' ' }, 4); int id, v; if (p.Length == 4 && int.TryParse(p[1], out id) && int.TryParse(p[2], out v) && p[3].Trim() != "") { var n = named.Find(x => x.Id == id); if (n != null && v >= 0 && v < n.Now.Length) n.Now[v] = p[3].Trim(); else if (n == null && id == SpawnId && v >= 0 && v < firstGroups.Count) sides[v] = p[3].Trim(); } return true;
    }
    void Rename() { keys.Hush = true; try { using (var f = new NameBox(named)) { f.TopMost = TopMost; f.ShowDialog(this); } } finally { keys.Hush = false; } Reordered(); }

    // ---- spawn groups. Every spawn spot is in one group, and you mark the group: any of its spots. A mark is saved as spots, so it stays right when the groups change
    protected List<SpawnGroup> groups = new List<SpawnGroup>(), firstGroups; readonly string[] sides = new string[4]; readonly List<SpawnGroup> read = new List<SpawnGroup>(); protected string[] spawnSpots; protected const int AllSpots = 15;
    protected static List<SpawnGroup> Single() { return Enumerable.Range(0, 4).Select(i => new SpawnGroup { Set = 1 << i, Name = "" }).ToList(); }
    protected string GroupName(int g) { if (g >= groups.Count) return ""; var x = groups[g]; if (x.Name != "") return x.Name; string t = string.Join(" or ", Enumerable.Range(0, 4).Where(i => (x.Set >> i & 1) == 1).Select(i => spawnSpots[i]).ToArray()); return x.Set != 1 && x.Set != 2 && x.Set != 4 && x.Set != 8 && t.Length > 40 ? "Group " + (g + 1) : t; }
    protected int GroupOf(int set) { return set == AllSpots ? -1 : groups.FindIndex(x => (set & ~x.Set) == 0); }   // -1: not marked, or spots from more than one group
    protected int SetOf(int g) { return groups[g].Set; } protected double GroupP(int g, Func<int, double> p) { return g >= groups.Count ? 0 : Enumerable.Range(0, 4).Where(i => (groups[g].Set >> i & 1) == 1).Sum(p); }
    // left click: this group or nothing. Right click: not this group
    protected int Hit(int set, int g, bool no) { int x = groups[g].Set, v = no ? ((set & x) != 0 ? set & ~x : set | x) : (set & ~x) == 0 && set != AllSpots ? AllSpots : x; return v == 0 ? AllSpots : v; }
    protected void Settle() { int all = 0, sum = 0; foreach (var x in read) { all |= x.Set; sum += x.Set; } groups = (all == AllSpots && sum == AllSpots ? read : firstGroups).Select(x => new SpawnGroup { Set = x.Set, Name = x.Name }).ToList(); for (int i = 0; read.Count == 0 && i < groups.Count; i++) if (sides[i] != null) groups[i].Name = sides[i]; Follow(); LayGroups(); }   // sides: names that the left and right of Shadows of Evil got before there were groups
    protected abstract Control[] GroupButtons { get; } protected abstract int SpawnId { get; }
    void LayGroups() { var b = GroupButtons; int top = blocks.Find(x => x.Id == SpawnId).Y + 18, n = groups.Count, step = SpawnId < 0 ? 40 : 30, h = n < 3 ? step + 10 : step - 3; for (int i = 0; i < b.Length; i++) { Place(b[i], new Rectangle(14 + 121 * (i % 2), top + step * (i / 2), n == 1 ? 238 : 117, h)); b[i].Visible = i < n; } }
    void Regroup() { keys.Hush = true; try { using (var f = new GroupBox4(spawnSpots, groups, firstGroups)) { f.TopMost = TopMost; f.ShowDialog(this); if (f.Result == null) return; groups = f.Result; } } finally { keys.Hush = false; } overId = -99; LayGroups(); Reordered(); }

    // ---- marking. Three keys: one moves to the next option, one confirms, one goes back. The skip comes after the last option
    protected readonly List<int> done = new List<int>(), skipped = new List<int>(); int overId = -99, overAt;   // done: what the keys have handled, for going back. overAt: the option the three keys are on
    protected abstract bool Live { get; } protected abstract int CountOf(int id); protected abstract int PlaceOf(int id); protected abstract bool Preset(int id); protected abstract void Skip(int id); public abstract void Choose(int o); public abstract void Undo(); public abstract void ShowAll(); protected abstract string StepName(int id);   // PlaceOf: which option is marked, -1 = none
    protected virtual int Implied(int id) { return -1; }   // the option that follows from the other marks, -1 = none. The keys pass over it
    protected void Merge() { for (int g = 0; g < Groups; g++) steps = Refit(steps, OrderOf(g)); }   // after a step was added to an older order: it goes where its row is
    protected int Next() { if (!Live) return -1; for (int i = 0; i < steps.Length; i++) if (CountOf(steps[i]) > 1 && PlaceOf(steps[i]) < 0 && Implied(steps[i]) < 0 && !skipped.Contains(steps[i])) return i; return -1; }
    protected int Over(int id) { if (overId != id) { overId = id; overAt = 0; } return overAt; } protected void Restep() { done.Clear(); skipped.Clear(); overId = -99; }
    protected bool Here(int id, int place) { int s = keys.Three && keys.Ready ? Next() : -1; return s >= 0 && steps[s] == id && Over(id) == place; }
    public void Walk(int key) {
        if (!Live) return; int s = Next(), id = s < 0 ? -99 : steps[s], at = s < 0 ? 0 : Over(id); if (key == 0) { if (s < 0) return; overAt = at < CountOf(id) ? at + 1 : 0; ShowAll(); } else if (key == 1) { if (s < 0) return; if (at < CountOf(id)) Choose(at); else Skip(id); } else if (at > 0) { overAt--; ShowAll(); } else Return(s);
    }
    void Return(int s) {
        while (done.Count > 0 && PlaceOf(done[done.Count - 1]) < 0 && !skipped.Contains(done[done.Count - 1])) done.RemoveAt(done.Count - 1);
        if (done.Count == 0) { var l = steps.Take(s < 0 ? steps.Length : s).Where(x => PlaceOf(x) >= 0 && !Preset(x)).ToArray(); if (l.Length == 0) return; done.Add(l[l.Length - 1]); }
        overId = done[done.Count - 1]; overAt = Math.Max(0, PlaceOf(overId)); Undo();
    }
    // the title of the step lights up while the three keys are on its skip
    protected string Steer() {
        int s = keys.Ready ? Next() : -1, id = s < 0 ? -99 : steps[s]; bool skip = s >= 0 && keys.Three && Over(id) == CountOf(id); foreach (var b in blocks) b.Title.BackColor = skip && b.Id == id ? Pal.On : Pal.Card; var m = keys.Mark; bool back = done.Count > 0;
        if (s < 0) return "Marks save by themselves. Click anything else you find." + (keys.Three && keys.Ready && back && m[2].Vk != 0 ? " " + m[2].Shown + " goes back." : "");
        if (keys.Three) return (skip ? "Skip " + StepName(id) + "? " : "Now: " + StepName(id) + ". ") + m[1].Shown + " confirms" + (m[0].Vk == 0 ? "" : ", " + m[0].Shown + (skip ? " starts over" : " is next")) + (m[2].Vk == 0 ? "" : ", " + m[2].Shown + " goes back") + "." + (skip ? "" : " Skip comes after the last one.");
        return "Next with your keys: " + StepName(id) + "." + (m[3].Vk == 0 ? "" : (CountOf(id) < 4 ? " " + m[3].Shown + " skips it." : "") + (back ? " Hold " + m[3].Shown + " to go back." : ""));
    }
}
public class SpawnGroup { public int Set; public string Name; }   // Set: one bit for every spot in it. Name: empty = named after its spots
// the window with the spawn groups: a number for every spot, and a name for every number
public class GroupBox4 : Form {
    public List<SpawnGroup> Result; public GroupBox4(string[] spot, List<SpawnGroup> now, List<SpawnGroup> first) {
        BackColor = Pal.Card; ForeColor = Pal.Tx; Font = new Font("Segoe UI", 9f); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent; Text = "Spawn groups"; ClientSize = new Size(560, 424);
        Action<string, int, int, int, Color> word = (t, x, y, w, c) => Controls.Add(new Label { Text = t, ForeColor = c, UseMnemonic = false, Bounds = new Rectangle(x, y, w, 18) }); word("Spots with the same number are one group. Marking it means you spawned on any of its spots.", 14, 10, 532, Pal.Dim);
        var at = new int[4]; var pick = new Tog[4, 4]; var name = new TextBox[4]; var tag = new Label[4]; Action show = () => { for (int g = 0; g < 4; g++) { bool any = at.Contains(g); for (int i = 0; i < 4; i++) pick[i, g].Set(at[i] == g); name[g].Enabled = any; tag[g].ForeColor = any ? Pal.Tx : Pal.Line; } };
        Action<List<SpawnGroup>> load = l => { for (int g = 0; g < 4; g++) { name[g].Text = g < l.Count ? l[g].Name : ""; for (int i = 0; i < 4 && g < l.Count; i++) if ((l[g].Set >> i & 1) == 1) at[i] = g; } show(); };
        for (int i = 0; i < 4; i++) { int q = i, y = 38 + 34 * i; word(spot[i], 14, y + 6, 330, Pal.Tx); for (int g = 0; g < 4; g++) { int n = g; var b = pick[i, g] = new Tog("" + (g + 1), 352 + 49 * g, y, 46, 28); b.Click += delegate { at[q] = n; show(); }; Controls.Add(b); } }
        word("Names. An empty box shows the spots' own names.", 14, 184, 532, Pal.Dim); for (int g = 0; g < 4; g++) { int y = 210 + 32 * g; tag[g] = new Label { Text = "Group " + (g + 1), Bounds = new Rectangle(14, y + 4, 80, 18) }; Controls.Add(tag[g]); name[g] = new TextBox { MaxLength = 40, BackColor = Pal.Btn, ForeColor = Pal.Tx, BorderStyle = BorderStyle.FixedSingle, Bounds = new Rectangle(100, y, 446, 24) }; Controls.Add(name[g]); }
        Action<string, int, int, Action> key = (t, x, w, a) => { var b = new Tog(t, x, 380, w, 30); b.Click += delegate { a(); }; Controls.Add(b); }; key("No groups", 14, 100, () => load(new[] { 1, 2, 4, 8 }.Select(x => new SpawnGroup { Set = x, Name = "" }).ToList())); if (first.Count < 4) key("Default groups", 122, 116, () => load(first)); key("Cancel", 338, 100, Close);
        key("Save", 446, 100, () => { Result = Enumerable.Range(0, 4).Where(g => at.Contains(g)).Select(g => new SpawnGroup { Name = name[g].Text.Trim(), Set = Enumerable.Range(0, 4).Where(i => at[i] == g).Sum(i => 1 << i) }).ToList(); Close(); }); load(now); Shown += delegate { ActiveControl = null; };
    }
}
// the window with all the names. An empty box brings the first name back
public class NameBox : Form {
    public NameBox(List<NameSet> l) {
        BackColor = Pal.Card; ForeColor = Pal.Tx; Font = new Font("Segoe UI", 9f); AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = ShowInTaskbar = false; StartPosition = FormStartPosition.CenterParent; Text = "Rename places"; ClientSize = new Size(660, 560);
        Controls.Add(new Label { Text = "Type your own names on the right. An empty box brings the original back. Predictions stay the same.", ForeColor = Pal.Dim, Bounds = new Rectangle(14, 10, 632, 18) }); var p = new Panel { AutoScroll = true, Bounds = new Rectangle(0, 36, 660, 470) }; Controls.Add(p); int y = 0; var box = new List<TextBox>();
        foreach (var n in l) { p.Controls.Add(new Label { Text = n.Title, ForeColor = Pal.Guess, UseMnemonic = false, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Bounds = new Rectangle(14, y + 6, 600, 18) }); y += 28; for (int i = 0; i < n.Now.Length; i++) { p.Controls.Add(new Label { Text = n.First[i], UseMnemonic = false, Bounds = new Rectangle(14, y + 4, 300, 18) }); var t = new TextBox { Text = n.Now[i], MaxLength = 40, BackColor = Pal.Btn, ForeColor = Pal.Tx, BorderStyle = BorderStyle.FixedSingle, Bounds = new Rectangle(322, y, 300, 24) }; p.Controls.Add(t); box.Add(t); y += 28; } y += 4; }
        var back = new Tog("Original names", 14, 516, 150, 30); back.Click += delegate { int k = 0; foreach (var n in l) foreach (var x in n.First) box[k++].Text = x; }; Controls.Add(back); var stop = new Tog("Cancel", 402, 516, 118, 30); stop.Click += delegate { Close(); }; Controls.Add(stop);
        var ok = new Tog("Save", 528, 516, 118, 30); ok.Click += delegate { int k = 0; foreach (var n in l) for (int i = 0; i < n.Now.Length; i++) { string t = box[k++].Text.Trim(); n.Now[i] = t == "" ? n.First[i] : t; } Close(); }; Controls.Add(ok);
    }
}
// one spot you can mark: left click = it's here, right click = it's not here
public class Spot : Control, IDrawn { new int Width { get { return (int)Math.Round(base.Width / Look.K); } } new int Height { get { return (int)Math.Round(base.Height / Look.K); } }
    public int Id, V; public double P; public int Mark; public bool Here, Known, Off, Want, Bare, Pick, Soft, Slim, Wrap, Auto; public float[][] Art;   // Auto: filled in by the tool, because the other marks leave nothing else. Slim: no room for the chance.  Soft: not checked in the game yet, so orange instead of green. Pick: the answer for the seed that was taken. Mark: 1 = here, -1 = not here. P: the chance. Known: P means something. Want: on the "What you want" page
    public Spot() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.StandardDoubleClick, false); Cursor = Cursors.Hand; Font = new Font("Segoe UI", 8.25f); }
    static Color Mix(Color a, Color b, double t) { return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
    protected override void OnPaint(PaintEventArgs e) { Body(e); if (Auto) using (var p = new Pen(Pal.On, 2)) { p.DashStyle = DashStyle.Dash; e.Graphics.DrawRectangle(p, 2, 2, Width - 4, Height - 4); } if (Here) using (var p = new Pen(Color.FromArgb(240, 160, 70), 3)) e.Graphics.DrawRectangle(p, 1, 1, Width - 3, Height - 3); }   // Here: the three keys are on it
    void Body(PaintEventArgs e) {
        var g = e.Graphics; g.ScaleTransform(Look.K, Look.K); bool lit = Known && Mark == 0 && !Want, show = lit && !Bare && !Slim; Color back = Auto ? Mix(Pal.Btn, Pal.On, 0.35) : Mark > 0 ? (Want ? Pal.Good : Pal.On) : Mark < 0 || Off ? Pal.Bg : lit ? Pick ? (Soft ? Pal.Warn : Pal.Good) : Mix(Pal.Btn, Soft ? Pal.Warn : Pal.Good, Math.Max(0, Math.Min(1, (P - 0.55) / 0.35))) : Pal.Btn, ink = Mark < 0 || Off ? Color.FromArgb(120, 127, 140) : Pal.Tx;
        g.Clear(back); var f = TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding; bool tiny = Width < 100 && !Wrap; if (Art != null) { Picture(g, back, ink); return; } int w = Width - (show ? 42 : 12);
        // two lines at most; a single line sits in the middle
        var font = Font; var z = Look.MeasureText(g, Text, font, new Size(Bare ? 200 : w, 100), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding); for (float sz = 7.5f; !Bare && z.Height > Height && sz > 6; sz--) { font = Look.Plain(sz); z = Look.MeasureText(g, Text, font, new Size(Bare ? 200 : w, 100), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding); } int top = Math.Max(0, (Height - z.Height) / 2);
        Look.DrawText(g, Text, font, new Rectangle(Bare ? 3 : 6, top, Bare ? Width : w, Height - top), ink, tiny ? f & ~TextFormatFlags.WordBreak & ~TextFormatFlags.VerticalCenter : TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        if (Mark < 0) using (var p = new Pen(ink)) g.DrawLine(p, 4, Height / 2, Width - 5, Height / 2);
        if (show) using (var b = new Font("Segoe UI", 8.5f, P > 0.6 || Pick ? FontStyle.Bold : FontStyle.Regular)) Look.DrawText(g, Helper.Pc(P), b, new Rectangle(Width - 40, 0, 36, Height), P > 0.6 || Pick ? Pal.Tx : Pal.Dim, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
    // a symbol made of the wedges the game carves, instead of words. Art: 0 = nail or 1 = arrowhead, then x, y, width and height in a picture of 256 by 512
    void Picture(Graphics g, Color back, Color ink) {
        g.SmoothingMode = SmoothingMode.AntiAlias; float k = (Height - 10) / 512f, x0 = 12, y0 = 5; using (var b = new SolidBrush(Mark < 0 ? ink : Color.FromArgb(120, 235, 245))) foreach (var a in Art) { float x = x0 + a[1] * k, y = y0 + a[2] * k, w = a[3] * k, h = a[4] * k; Func<float, float, PointF> p = (u, v) => new PointF(x + u * w, y + v * h);
            if (a[0] == 1) g.FillPolygon(b, new[] { p(0, 0), p(0.53f, 0.38f), p(1, 0.03f), p(0.5f, 1) }); else { g.FillPolygon(b, new[] { p(0, 0), p(1, 0), p(0.5f, 0.32f) }); g.FillPolygon(b, new[] { p(0, 0.29f), p(1, 0.29f), p(0.5f, 0.61f) }); g.FillRectangle(b, x + w * 0.42f, y, w * 0.16f, h); } }
        int left = (int)(x0 + 256 * k + 4); Look.DrawText(g, Text, Font, new Rectangle(left, 0, Width - left - 3, Known && Mark == 0 && !Slim ? Height / 2 + 6 : Height), ink, TextFormatFlags.WordBreak | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        if (Known && Mark == 0 && !Slim) using (var b = new Font("Segoe UI", 9.5f, FontStyle.Bold)) Look.DrawText(g, Helper.Pc(P), b, new Rectangle(left, Height / 2 + 8, Width - left - 3, 22), P > 0.6 || Pick ? Pal.Tx : Pal.Dim, TextFormatFlags.NoPadding);
        if (Mark < 0) using (var q = new Pen(ink)) g.DrawLine(q, 4, Height / 2, Width - 5, Height / 2);
    }
}
public class Aim { public uint Press; public double Cue, Chance; public bool Practice; }   // Press: the exact millisecond the key should go down. Cue: when GO comes, earlier or later by your habit
public class Helper : ToolForm {
    [DllImport("winmm.dll")] static extern uint timeGetTime(); [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint p); 
    [StructLayout(LayoutKind.Sequential)] struct Throttle { public uint Version, Control, State; } [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr h, int what, ref Throttle t, int size); [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    // Windows 11 makes a program's clock coarser (about 16 ms) when its window is covered, which is always the case during a game. This asks it not to
    public static void KeepClock() { try { var t = new Throttle { Version = 1, Control = 5, State = 0 }; SetProcessInformation(GetCurrentProcess(), 4, ref t, 12); } catch { } }
    static readonly Color orange = Color.FromArgb(240, 160, 70);
    // Of the shield only the part that can be at the Generator 3 wall gun is on the page, as a yes (V = 2, its place in the game's list) or a no (V = 3)
    const int Gen3 = 15; static int Bits(Spot s) { return s.Id == Gen3 && s.V == 3 ? 3 : 1 << s.V; } static readonly string[] Gen3Words = { "Yes, by the wall gun", "No" };
    // four keys that mark what you see without leaving the game: option 1 to 4 of whatever comes next in this order. -1 character, -2 spawn, the rest are items
    static readonly int[] Normal = { -1, -2, Core.Box, Gen3, 0 };  static readonly string[] StepNames = { "who you are", "where you spawned", "first box", "shield part at the Generator 3 wall gun", "ice record" };
    KeyPick[] mark { get { return keys.Mark; } } KeyPick pick { get { return keys.Restart; } } 
    readonly string file; bool stop, loading, timed, sound = true, wantPage; int restarts;
    List<Seen> games = new List<Seen>(); Seen now; int[] goal = new Seen().Open; readonly List<int> habit = new List<int>();   // games: finished restarts. now: the one you're playing
    Core.Model model; Core.Guess guess; bool nothingFits, wider, hit, exact = true; Tog tExact; uint taken, ruled; int workNo;
    Label lRestart, lHint, lVerdict, lSeed, lLearn, lMore, lSay, lHabit, lNext, lWant, lLater, lRest, lEarly, lSnow; Tog tTimer, tBack, tClear, tForget, top, tStop, tSound; Tog[] who, begin, tabs, plansT; Tog tPractice; Panel pMap, pTimer, pSky; ClockPanel clock; readonly List<Spot> spots = new List<Spot>(); Spot[,] sky = new Spot[2, 3], five = new Spot[1, 3];
    public static string Pc(double p) { return p > 0.995 ? "99%" : p < 0.005 ? "<1%" : (100 * p).ToString("0") + "%"; }
    public static int Only(int open) { return open == 1 ? 0 : open == 2 ? 1 : open == 4 ? 2 : -1; }
    static string Up(uint t) { return string.Format("{0}:{1:00}:{2:00}.{3:000}", t / 3600000, t / 60000 % 60, t / 1000 % 60, t % 1000); }

    // ---- the window
    Label L(Control p, string t, int x, int y, int w, int h, float sz, Color c, bool bold = false) { var l = new Label { Text = t, ForeColor = c, Font = new Font("Segoe UI", sz, bold ? FontStyle.Bold : FontStyle.Regular), AutoSize = false, UseMnemonic = false }; l.SetBounds(x, y, w, h); p.Controls.Add(l); return l; }
    Tog T(Control p, string t, int x, int y, int w, int h, Action a) { var b = new Tog(t, x, y, w, h); b.Click += delegate { a(); }; p.Controls.Add(b); return b; }
    Panel Card(int x, int w, string t, int head) { var p = new Panel { BackColor = Pal.Card }; p.SetBounds(x, 12, w, 676); Controls.Add(p); L(p, t, 14, 10, head, 24, 11.5f, Pal.Tx, true); return p; }
    Spot Mark(Control p, int id, int v, string t, int x, int y, int w, int h) { var s = new Spot { Id = id, V = v, Text = t }; s.SetBounds(x, y, w, h); p.Controls.Add(s); return s; }
    // the map chooser at the top right. Another map has its own window and its own saved games
    public static void MapButton(Control p, Form f, int me) {
        var b = new Tog("Map: " + Maps.Names[me], 176, 9, p.Width - 188, 26); var m = new ContextMenuStrip(); for (int i = 0; i < Maps.Names.Length; i++) { int q = i; m.Items.Add(Maps.Names[i], null, delegate { if (q == me) return; Maps.Next = q; f.Close(); }); } b.Click += delegate { m.Show(b, new Point(0, b.Height)); }; p.Controls.Add(b); b.BringToFront();
    }
    void One(Tog[] t, int i) { for (int k = 0; k < t.Length; k++) t[k].Set(k == i); }
    public Helper(string data) {
        steps = Normal; file = data; BackColor = Pal.Bg; ForeColor = Pal.Tx; Font = new Font("Segoe UI", 9f); AutoScaleMode = AutoScaleMode.None; Text = "BO3 RNG Tool - Origins"; ClientSize = new Size(1296, 746); KeepClock(); timeBeginPeriod(1);
        // --- left: the restart, who you are and what the tool has learned
        var a = Card(12, 266, "1.  Restart", 120); tTimer = T(a, "Restart timer", 142, 9, 110, 26, delegate { timed = !timed; Pages(); });
        L(a, "Restart key", 14, 46, 76, 20, 9, Pal.Dim); keys = new KeySet(this, a, Save, ShowAll);
        lRestart = L(a, "", 14, 76, 240, 24, 11, Pal.Tx, true); lHint = L(a, "", 14, 100, 240, 50, 8.5f, Pal.Dim);
        tBack = T(a, "Not a restart", 14, 152, 117, 24, Back); tClear = T(a, "Clear marks", 135, 152, 117, 24, delegate { if (now == null) return; now = Start(now.Press); Fresh(); Changed(); });
        int n0 = a.Controls.Count; L(a, "Who are you?", 14, 182, 110, 18, 9, Pal.Dim); same = SameBox(a, Core.Who); same.SelectedIndexChanged += delegate { always = same.SelectedIndex - 1; if (loading) return; if (now != null && now.Char < 0) now.Char = always; Changed(); }; who = new Tog[4]; for (int i = 0; i < 4; i++) { int q = i; who[i] = T(a, Core.Who[i], 14 + 121 * (i % 2), 200 + 30 * (i / 2), 117, 27, delegate { if (now == null) return; now.Char = now.Char == q ? -1 : q; Changed(); }); }
        Take(0, -1, 182, 80, Since(a, n0)); n0 = a.Controls.Count; L(a, "Where did you spawn?", 14, 262, 200, 18, 9, Pal.Dim); begin = new Tog[4]; for (int i = 0; i < 4; i++) { int q = i; begin[i] = T(a, Core.Spawns[i], 14 + 121 * (i % 2), 280 + 40 * (i / 2), 117, 37, delegate { if (now == null) return; now.Spawn = Hit(now.Spawn, q, false); Changed(); }); begin[i].Font = new Font("Segoe UI", 8f); }
        Take(0, -2, 262, 100, Since(a, n0)); lVerdict = L(a, "", 14, 364, 238, 42, 13, Pal.Tx, true); lVerdict.TextAlign = ContentAlignment.MiddleCenter; lVerdict.BackColor = Pal.Btn; lSeed = L(a, "", 14, 410, 238, 64, 8.5f, Pal.Dim);
        L(a, "Restart delay", 14, 478, 96, 20, 9.5f, Pal.Tx, true); L(a, "Give or take", 111, 479, 74, 18, 8.75f, Pal.Dim); giveBox = GiveBox(a, 474); giveBox.SelectedIndexChanged += delegate { give = Gives[giveBox.SelectedIndex]; if (loading) return; Save(); Work(); }; lLearn = L(a, "", 14, 498, 238, 82, 8.75f, Pal.Tx);
        T(a, "Order", 110, 580, 42, 21, delegate { using (var f = new OrderBox("Origins", Normal, steps, StepName, x => { steps = x; Follow(); Save(); lHint.Text = ""; ShowAll(); }, FirstRows)) { f.TopMost = TopMost; f.ShowDialog(this); } }).Font = new Font("Segoe UI", 8.25f); tExact = T(a, "", 156, 580, 96, 21, delegate { exact = !exact; Save(); Work(); ShowAll(); }); tExact.Font = new Font("Segoe UI", 8.25f);
        tForget = T(a, "Forget all games", 14, 640, 128, 24, Forget); top = T(a, "Stay on top", 148, 640, 104, 24, delegate { top.Set(!top.Sel); TopMost = top.Sel; });
        // --- middle: every spot
        var b = Card(290, 650, "2.  Where is everything?", 210); lWant = L(b, "", 228, 14, 410, 20, 8.75f, Pal.Dim); lWant.TextAlign = ContentAlignment.TopRight; tabs = new[] { T(b, "What I found", 446, 8, 92, 26, delegate { wantPage = false; Pages(); }), T(b, "What I want", 542, 8, 94, 26, delegate { wantPage = true; Pages(); }) };
        lEarly = L(b, "SEEN EARLY: MARK THESE", 14, 40, 300, 16, 8, orange, true); lRest = L(b, "THE REST: THE TOOL TELLS YOU, OR MARK WHAT YOU SEE", 14, 206, 400, 16, 8, orange, true);
        int[] order = { Core.Box, Gen3, 0, 16, 17, 1, 2, 3, 4, 5 }; for (int r = 0; r < order.Length; r++) { int id = order[r], y = (r < 3 ? 60 : 85) + 47 * r; var t = Core.Items[id]; bool yes = id == Gen3; n0 = b.Controls.Count; L(b, yes ? "Shield at Gen 3" : t.Name, 14, y + 14, 95, 18, 8.75f, Pal.Tx); int n = yes ? 2 : t.N, w = n == 3 ? 174 : 263; for (int v = 0; v < n; v++) spots.Add(Mark(b, id, yes ? v + 2 : v, yes ? Gen3Words[v] : t.Spots[v], 110 + (w + 3) * v, y, w, 44)); Take(r < 3 ? 1 : 2, id, y, 47, Since(b, n0)); }
        int ty = 558; n0 = b.Controls.Count; L(b, "Church torches", 14, ty + 12, 92, 18, 8.75f, Pal.Tx); for (int i = 0; i < 3; i++) for (int v = 0; v < 2; v++) spots.Add(Mark(b, 8 + i, v, Core.Items[8 + i].Spots[v], 110 + 158 * i + 74 * v, ty, 71, 40)); L(b, "then 4", 584, ty + 12, 50, 18, 8.75f, Pal.Dim); Take(2, 8, ty - 2, 47, Since(b, n0));
        pSky = new Panel { BackColor = Pal.Card }; pSky.SetBounds(0, 606, 650, 62); b.Controls.Add(pSky); L(pSky, "Weather", 14, 28, 92, 18, 8.75f, Pal.Tx);
        for (int i = 0; i < 2; i++) { L(pSky, "Round " + (i + 4), 110 + 266 * i, 0, 200, 15, 7.5f, Pal.Dim); for (int v = 0; v < 3; v++) sky[i, v] = Mark(pSky, -1 - i, v, Core.Sky[v], 110 + 266 * i + 88 * v, 17, 85, 40); }
        lLater = L(b, "The grey ones are picked after the load, so the timer can't aim for them. More than one spot in a row is fine.", 14, 618, 620, 34, 8.75f, Pal.Dim);
        foreach (var s in spots.Concat(sky.Cast<Spot>()).ToArray()) { var q = s; s.MouseDown += (o, e) => Click2(q, e.Button == MouseButtons.Right); }
        // --- right: the weather of round 5, or the restart timer
        var c = Card(952, 332, "3.  Best guesses", 180); MapButton(c, this, 0); pMap = new Panel { BackColor = Pal.Card }; pMap.SetBounds(0, 40, 332, 630); c.Controls.Add(pMap); lSnow = L(pMap, "", 12, 4, 308, 64, 14, Pal.Tx, true); lSnow.TextAlign = ContentAlignment.MiddleCenter; lSnow.BackColor = Pal.Btn; for (int v = 0; v < 3; v++) { five[0, v] = Mark(pMap, -2, v, Core.Sky[v], 12 + 103 * v, 78, 102, 50); five[0, v].Cursor = Cursors.Default; } lMore = L(pMap, "", 14, 142, 304, 90, 9, Pal.Tx);
        pTimer = new Panel { BackColor = Pal.Card }; pTimer.SetBounds(0, 40, 332, 630); c.Controls.Add(pTimer); clock = new ClockPanel(); clock.SetBounds(12, 0, 308, 150); pTimer.Controls.Add(clock); lSay = L(pTimer, "", 14, 158, 304, 74, 9, Pal.Tx); lNext = L(pTimer, "", 14, 236, 304, 68, 9, Pal.Dim); plansT = new Tog[4]; for (int i = 0; i < 4; i++) { int q = i; plansT[i] = T(pTimer, "", 14, 308 + 40 * i, 304, 36, delegate { if (q < plans.Count) Arm(plans[q], false); }); plansT[i].Visible = false; }
        tStop = T(pTimer, "Stop the countdown", 14, 308, 304, 36, delegate { Disarm(); lSay.Text = "Stopped."; Replan(); }); tStop.Visible = false; tPractice = T(pTimer, "Practice, 10 seconds", 14, 474, 150, 28, delegate { Arm(new Core.Moment { Press = unchecked((uint)(long)(Uptime.Now() + Bias) + 10000), Chance = -1 }, true); }); tSound = T(pTimer, "Beeps on", 168, 474, 150, 28, delegate { sound = !sound; if (aim != null) Beeps(); ShowHabit(); Save(); }); lHabit = L(pTimer, "", 14, 510, 304, 84, 8.5f, Pal.Dim); T(pTimer, "Reset my timing", 14, 600, 120, 24, delegate { habit.Clear(); Save(); ShowHabit(); Replan(); });
        head = c.Controls.OfType<Label>().First(); clock.Set("Ready", "", 0, false);
        spawnSpots = Core.Spawns; groups = firstGroups = Single(); named.Add(new NameSet(-2, "Where did you spawn?", Core.Spawns)); foreach (int id in order) named.Add(new NameSet(id, id == Gen3 ? "Shield part at Generator 3" : Core.Items[id].Name, id == Gen3 ? Gen3Words : Core.Items[id].Spots));
        Finish(data); Load2(); Pages(); beat = new System.Windows.Forms.Timer { Interval = 33 }; beat.Tick += delegate { Beat(); }; beat.Start(); FormClosing += delegate { stop = true; beat.Stop(); Hush(); Save(); };
        Shown += delegate { ActiveControl = null; };
        HandleCreated += delegate { if (started) return; started = true; new Thread(Watch) { IsBackground = true, Priority = ThreadPriority.AboveNormal }.Start(); Work(); };
    }
    Label head; bool started; System.Windows.Forms.Timer beat;
    void Pages() {
        if (!timed) wantPage = false; tTimer.Set(timed); pTimer.Visible = timed; pMap.Visible = !timed; head.Text = timed ? "3.  Restart timer" : "3.  Best guesses"; foreach (var t in tabs) t.Visible = timed; One(tabs, wantPage ? 1 : 0); lWant.Visible = !timed; lWant.Text = "Click: it's here.   Right-click: it's not here."; pSky.Visible = !wantPage; lLater.Visible = wantPage; lRest.Visible = lEarly.Visible = !wantPage;  if (!timed) Disarm(); ShowHabit(); ShowAll(); if (timed) Replan();
    }
    // the character you restart for: filled in after every restart, so the tool doesn't ask. -1 = ask. A restart with nothing else marked isn't kept, because you may not have got that character
    int always = -1; ComboBox same;
    public static ComboBox SameBox(Control p, string[] who) { var m = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Pal.Btn, ForeColor = Pal.Tx, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8.25f) }; m.Items.Add("Ask every time"); m.Items.AddRange(who.Select(x => "Always " + x.Split(' ')[0]).ToArray()); m.SetBounds(127, 176, 125, 22); p.Controls.Add(m); m.SelectedIndex = 0; return m; }
    // how far around the usual delay the tool looks first. 0 = auto: 25 ms, narrower once your games allow it
    int give; ComboBox giveBox; public static readonly int[] Gives = { 0, 5, 10, 15, 20, 25, 30, 35, 40, 45, 50, 60, 75, 100 };
    public static ComboBox GiveBox(Control p, int y) { var m = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = Pal.Btn, ForeColor = Pal.Tx, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8.25f), DropDownHeight = 420 }; m.Items.AddRange(Gives.Select(x => x == 0 ? "Auto" : x + " ms").ToArray()); m.SetBounds(186, y, 66, 22); p.Controls.Add(m); m.SelectedIndex = 0; return m; }
    public static int GiveAt(string line) { int v; return int.TryParse(line.Substring(5), out v) ? Math.Max(0, Array.IndexOf(Gives, v)) : 0; }
    Seen Start(uint press) { return new Seen { Press = press, Char = always }; }
    bool Worth(Seen s) { if (always < 0 || s.Char != always) return s.Any; var c = s.Copy(); c.Char = -1; return c.Any; }
    void Click2(Spot s, bool no) {
        if (s.Off) return; if (s.Id < 0) { if (now == null) return; int r = -1 - s.Id; if (no) return; now.Sky[r] = now.Sky[r] == s.V ? -1 : s.V; Changed(); return; }
        int full = Core.Items[s.Id].Full, bit = Bits(s); if (wantPage) { goal[s.Id] = goal[s.Id] == full ? bit : goal[s.Id] ^ bit; if (goal[s.Id] == 0) goal[s.Id] = full; Save(); Work(); Replan(); ShowAll(); return; }
        if (now == null) return; int was = now.Open[s.Id], v = no ? was ^ bit : was == bit ? full : bit; if (v == 0) v = full; now.Open[s.Id] = v; Changed();
    }
    void Changed() { Save(); Work(); ShowAll(); }
    // ---- the marking keys
    void Fresh() { Restep(); taken = ruled = 0; }
    protected override bool Live { get { return now != null; } } protected override bool Preset(int id) { return id == -1 && now.Char == always; } protected override int CountOf(int id) { return id == -2 ? groups.Count : id < 0 ? 4 : id == Gen3 ? 2 : Core.Items[id].N; }
    protected override int PlaceOf(int id) { return id == -1 ? now.Char : id == -2 ? GroupOf(now.Spawn) : id == Gen3 ? now.Open[id] == 4 ? 0 : (now.Open[id] & 4) == 0 ? 1 : -1 : Only(now.Open[id]); }
    protected override Control[] GroupButtons { get { return begin; } } protected override int SpawnId { get { return -2; } }
    protected override void Reordered() { Save(); ShowAll(); } protected override void Skip(int id) { skipped.Add(id); done.Remove(id); done.Add(id); Changed(); }
    protected override string StepName(int id) { return StepNames[Array.IndexOf(Normal, id)]; }
    // option 0 to 3 for the next step. On the items key 4 means that you didn't see it
    public override void Choose(int o) {
        int s = Next(); if (s < 0) return; int id = steps[s]; if (id == -1) now.Char = o; else if (id == -2 && o < groups.Count) now.Spawn = SetOf(o); else if (o == 3) { Skip(id); return; } else if (id == -2) return; else if (id == Gen3) { if (o > 1) return; now.Open[id] = o == 0 ? 4 : 3; } else if (o < Core.Items[id].N) now.Open[id] = 1 << o; else return; done.Remove(id); done.Add(id); Changed();
    }
    public override void Undo() { if (now == null || done.Count == 0) return; int id = done[done.Count - 1]; done.RemoveAt(done.Count - 1); skipped.Remove(id); if (id == -1) now.Char = -1; else if (id == -2) now.Spawn = AllSpots; else now.Open[id] = Core.Items[id].Full; Changed(); }
    // the keys are written in front of the options of the step they are on
    void ShowKeys() {
        int s = keys.Ready ? Next() : -1, id = s < 0 ? -99 : steps[s]; Func<int, int, string> key = (x, k) => x == id && !keys.Three && !wantPage && k < 4 ? KeyNames.Hint(mark[k]) : "";
        for (int i = 0; i < 4; i++) { string t = key(-1, i) + Core.Who[i], u = key(-2, i) + GroupName(i); if (who[i].Text != t) who[i].Text = t; if (begin[i].Text != u) begin[i].Text = u; who[i].Point(Here(-1, i)); begin[i].Point(Here(-2, i)); }
        foreach (var x in spots) { int k = x.Id == Gen3 ? x.V - 2 : x.V; x.Text = key(x.Id, k) + (x.Id == Gen3 ? Gen3Words[k] : Core.Items[x.Id].Spots[k]); x.Here = !wantPage && Here(x.Id, k); }
        string say = Steer(); if (now != null && !lHint.Text.StartsWith("Couldn't")) lHint.Text = say;
    }
    void Back() { if (now == null) return; Fresh(); restarts = Math.Max(0, restarts - 1); now = games.Count > 0 && games[games.Count - 1].Any ? games[games.Count - 1] : null; if (now != null) games.RemoveAt(games.Count - 1); Changed(); lHint.Text = now == null ? "Taken back. Waiting for a restart." : "Back to the restart before that one (uptime " + Up(now.Press) + ")."; }
    double asked = -1e9;
    void Forget() { if (Uptime.Now() - asked > 5000) { asked = Uptime.Now(); tForget.Text = "Sure? Click again"; tForget.BackColor = Pal.Bad; return; } asked = -1e9; games.Clear(); if (now != null) now = Start(now.Press); Fresh(); tForget.Text = "Forget all games"; tForget.Set(false); Changed(); }

    // ---- settings: one small text file next to the tool. Every mark is saved right away
    void Load2() {
        loading = true; try { if (File.Exists(file)) foreach (var l in File.ReadAllLines(file)) { int v; if (keys.Read(l) || OwnLine(l)) { } else if (l.StartsWith("want ")) { var w = new Seen().Open; if (Seen.ReadOpen(l.Substring(5), w)) goal = w; } else if (l.StartsWith("always ")) { if (int.TryParse(l.Substring(7), out v) && v >= 0 && v < 4) same.SelectedIndex = v + 1; } else if (l.StartsWith("give ")) giveBox.SelectedIndex = GiveAt(l); else if (l.StartsWith("order ")) steps = OrderBox.Read(l, Normal) ?? steps; else if (l == "beeps off") sound = false; else if (l == "rolls loose") exact = false; else if (l.StartsWith("press ") && int.TryParse(l.Substring(6), out v) && Math.Abs(v) <= 250) habit.Add(v); else { var g = Seen.Parse(l); if (g != null && g.Any) games.Add(g); } } } catch { }
        for (int i = 0; i < goal.Length; i++) if (i >= Core.Fixed || i == 6 || i == 7) goal[i] = Core.Items[i].Full;   // the shovels are no longer on the page
        Settle(); keys.Settle(); loading = false;
        // otherwise a marking key pressed on this window would change the list that was used last
        foreach (var c in new[] { same, giveBox }) c.DropDownClosed += delegate { try { BeginInvoke((Action)(() => ActiveControl = null)); } catch { } };
    }
    void Save() {
        if (loading) return; try { var l = new List<string>(keys.Lines) { "want " + string.Concat(goal.Select(x => "" + x)), sound ? "beeps on" : "beeps off", exact ? "rolls fixed" : "rolls loose", "always " + always, OrderBox.Write(steps), "give " + give }; l.AddRange(OwnLines); l.AddRange(habit.Select(x => "press " + x)); l.AddRange(games.Concat(now != null && Worth(now) ? new[] { now } : new Seen[0]).Select(x => x.ToString())); File.WriteAllLines(file + ".new", l.ToArray()); if (File.Exists(file)) File.Delete(file); File.Move(file + ".new", file); } catch { lHint.Text = "Couldn't save. Put the tool in a folder it can write to, such as Documents."; }
    }

    // ---- catching the restart. It only asks Windows whether the key is down
    void Watch() {
        bool was = true, esc = true; int count = -1; uint since = 0; KeyPick last = null; var held = new uint[4]; var down = new[] { true, true, true, true }; bool undone = false;   // count: presses since Esc, -1 = not in the pause menu
        var own = new KeyPick[4];
        while (!stop) {
            // a key that was just set doesn't count until it is pressed again
            if (keys.Poll(Send)) { was = esc = undone = true; count = -1; for (int i = 0; i < 4; i++) down[i] = true; Thread.Sleep(1); continue; }
            var k = pick; if (k != last) { last = k; was = true; count = -1; } bool d = KeySet.Down(k.Vk), e = k.After > 0 && KeySet.Down(27); uint t = timeGetTime(); if (e && !esc) { count = count >= 0 && unchecked(t - since) < 20000 ? -1 : 0; since = t; }
            if (d && !was) { var x = aim; bool hit = k.After == 0; if (!hit && x != null && Math.Abs(unchecked((int)(t - x.Press))) < 1000) { hit = true; count = -1; } else if (!hit && count >= 0) { if (unchecked(t - since) > 20000) count = -1; else if (++count == k.After) { hit = true; count = -1; } } if (hit) try { BeginInvoke((Action)(() => Pressed(t))); } catch { } }
            // the marking keys. Key 4 counts when it is let go, because holding it for half a second takes the last mark back
            for (int i = 0; i < 4; i++) {
                var y = mark[i]; if (y != own[i]) { own[i] = y; down[i] = true; if (i == 3) undone = true; } bool h = KeySet.Down(y.Vk); int q = i; if (keys.Three) { if (h && !down[i] && i < 3) Send(() => Walk(q)); down[i] = h; undone = true; continue; } if (h && !down[i]) { held[i] = t; undone = false; if (i < 3) Send(() => Choose(q)); } else if (i == 3 && h && !undone && unchecked(t - held[3]) >= 500) { undone = true; Send(Undo); } else if (i == 3 && !h && down[3] && !undone) Send(() => Choose(3)); down[i] = h;
            }
            was = d; esc = e; Thread.Sleep(1);
        }
    }
    void Send(Action a) { try { BeginInvoke(a); } catch { } }
    public void Pressed(uint t) { Fresh(); if (now != null && Worth(now)) { games.Add(now); if (games.Count > 40) games.RemoveAt(0); } now = Start(t); restarts++; lHint.Text = ""; wantPage = false; Caught(t); Pages(); Changed(); }

    // ---- working out the seed, on a thread of its own so that the window never waits
    readonly object gate = new object(); string knownFor; Core.Model m0; Core.Forecast f0; double[][] late0, learned;
    void Work() {
        int no = ++workNo; if (!started) return; var past = games.Select(x => x.Copy()).ToArray(); var s = now == null ? null : now.Copy(); var want = (int[])goal.Clone(); bool ex = exact; int gv = give;
        ThreadPool.QueueUserWorkItem(delegate {
            Core.Guess g = null; bool none = false, far = false, one = false; try { lock (gate) { if (no != workNo) return; string k = ex + string.Join("|", past.Select(x => x.ToString()).ToArray()); if (k != knownFor) { m0 = Core.Learn(past, ex); f0 = Core.Ahead(m0, 0); learned = Core.LearnLate(f0, past); knownFor = k; } late0 = ex ? Core.Exact : learned; m0.Give = gv; if (s != null) { double cov; var l = Core.Search(m0, f0, s, late0, out cov, out far, out one); none = l.Count == 0; g = Core.Predict(l, cov, one ? 1 : m0.Trust, want); } } } catch { return; }
            try { BeginInvoke((Action)(() => { if (no != workNo) return; bool fresh = model != m0; model = m0; guess = g; nothingFits = none; wider = far; hit = one; if (g != null) { if (taken != 0 && far && !(one && g.Seed == taken)) ruled = taken; if (one && g.Seed == ruled || !far) ruled = 0; taken = one ? g.Seed : 0; } ShowAll(); if (fresh && timed) Replan(); })); } catch { }
        });
    }
    // what to look at next: the early sighting that the tool knows least about tells it the most
    string Ask() {
        if (guess.SeedP > 0.85) return "That's enough to know the rest."; double best = 0.35; string name = ""; Action<double[], string> ask = (p, t) => { double h = p.Where(x => x > 0).Sum(x => -x * Math.Log(x, 2)); if (h > best + 0.02) { best = h; name = t; } };
        if (now.Char < 0) return "Next: pick who you are."; if (groups.Count > 1 && PlaceOf(-2) < 0) return "Next: pick where you spawned."; if (PlaceOf(Gen3) < 0) ask(new[] { guess.Item[Gen3][2], 1 - guess.Item[Gen3][2] }, "the shield part at Generator 3"); foreach (int i in new[] { 0, 11 }) if (Only(now.Open[i]) < 0) ask(guess.Item[i], Core.Items[i].Name); if (name == "") foreach (int i in new[] { 16, 1, 2, 17, 4, 5 }) if (Only(now.Open[i]) < 0) ask(guess.Item[i], Core.Items[i].Name); return name == "" ? "" : "Helps most next: " + name.Replace("First", "first").Replace(" record", " record") + ".";
    }
    bool Wanted { get { return Enumerable.Range(0, Core.Fixed).Any(i => goal[i] != Core.Items[i].Full); } }
    // a blue button is your mark, a frame is what the tool expects
    void Pick4(Tog[] t, int mine, double[] p) { One(t, mine); int b = p == null || mine >= 0 ? -1 : Array.IndexOf(p, p.Max()); for (int i = 0; i < 4; i++) { t[i].Enabled = now != null; t[i].Frame(now != null && i == b && p[b] > 0.6); } }
    public override void ShowAll() {
        tBack.Enabled = tClear.Enabled = now != null; Pick4(who, now == null ? -1 : now.Char, guess == null ? null : guess.Char); Pick4(begin, now == null ? -1 : GroupOf(now.Spawn), guess == null || groups.Count < 2 ? null : Enumerable.Range(0, 4).Select(g => GroupP(g, i => guess.Spawn[i])).ToArray());
        foreach (var s in spots) { int full = Core.Items[s.Id].Full, o = wantPage ? goal[s.Id] : now == null ? full : now.Open[s.Id]; s.Want = wantPage; s.Off = wantPage && s.Id >= Core.Fixed; s.Mark = o == full ? 0 : wantPage ? ((o & Bits(s)) == Bits(s) ? 1 : 0) : s.Id == Gen3 ? (o == 4 ? (s.V == 2 ? 1 : -1) : (o & 4) == 0 ? (s.V == 3 ? 1 : -1) : 0) : Only(o) == s.V ? 1 : Only(o) >= 0 ? -1 : (o >> s.V & 1) == 1 ? 0 : -1; s.Known = guess != null && now != null; s.P = !s.Known ? 0 : s.V == 3 ? 1 - guess.Item[s.Id][2] : guess.Item[s.Id][s.V]; s.Pick = s.Known && hit && (s.Id == Gen3 ? s.P > 0.5 : s.P == guess.Item[s.Id].Max()); s.Invalidate(); }
        for (int r = 0; r < 2; r++) for (int v = 0; v < 3; v++) { var s = sky[r, v]; int o = now == null ? -1 : now.Sky[r]; s.Mark = o < 0 ? 0 : o == v ? 1 : -1; s.Known = guess != null && now != null; s.P = s.Known ? guess.Sky[r][v] : 0; s.Pick = s.Known && hit && s.P > 0.5; s.Invalidate(); }
        lRestart.ForeColor = pick.Vk == 0 ? orange : Pal.Tx; lRestart.Text = pick.Vk == 0 ? "Set your restart key" : now == null ? "Waiting for a restart" : restarts == 0 ? "Restart caught" : "Restart " + restarts + " caught";
        if (now == null || lHint.Text == "") lHint.Text = pick.Vk == 0 ? "Click the button above, then press the key you bound to fast_restart. Pause menu instead? Right-click the button." : now == null ? (pick.After == 0 ? "Load Origins solo, then restart it with " + pick.Shown + "." : "Load Origins solo, press Esc and restart. The " + pick.Shown.Substring(6).Split(' ')[0] + (pick.Vk == 1 ? " left click" : pick.Vk == 13 ? " Enter" : " Space") + " after Esc has to be the one that confirms it.") : "Mark what you find. Marks save by themselves.";
        tExact.Set(exact); tExact.Text = exact ? "Seed rolls: on" : "Seed rolls: off"; ShowKeys(); keys.Show(); if (keys.Say != "") lHint.Text = keys.Say;
        // the verdict
        int n = now == null ? 0 : now.Marked; Color c = Pal.Btn; string t = "Restart to begin"; if (now != null) { t = nothingFits ? "Something doesn't fit" : guess == null ? "Working it out" : Wanted ? (guess.Meets > 0.85 ? "Keep it: " : guess.Meets < 0.15 ? "Restart: " : "Not sure: ") + Pc(guess.Meets) : hit || guess.SeedP > 0.85 ? "Seed found" : n == 0 ? "Mark what you find" : "Narrowing it down"; if (nothingFits) c = Pal.Bad; else if (guess != null && Wanted) c = guess.Meets > 0.85 ? Pal.Good : guess.Meets < 0.15 ? Pal.Bad : Pal.Btn; else if (guess != null && (hit || guess.SeedP > 0.85)) c = Pal.Good; }
        lVerdict.BackColor = c; lVerdict.Text = t; lSeed.Text = now == null ? "" : nothingFits ? exact ? "No seed gives all of this. Check your marks. If they are right, try Seed rolls off." : "No seed gives all of this. Check your marks, or press Clear marks." : guess == null ? "" : (Wanted ? "Chance that this run has all you want.\n" : "") + (hit ? (wider ? "Nearest match: " : "Only match in range: ") + guess.Seed + " (" + unchecked((int)(guess.Seed - now.Press)) + " ms)." + (ruled != 0 ? "\n" + ruled + " is ruled out." : "") + (Odd ? "\nA longer delay than usual. More marks will confirm it." : Next() >= 0 ? "\nNot all 5 key marks are in, so it can still be wrong." : "\nIf something is elsewhere, mark it.") : "Best seed " + guess.Seed + ", " + Pc(guess.SeedP) + " sure.") + (hit ? "" : guess.SeedP < 0.85 && guess.Seeds > 1 ? "\n" + (guess.Seeds >= 200 ? "Hundreds of" : "" + guess.Seeds) + " seeds are still possible." : "") + (wider && !hit ? (ruled != 0 ? "\n" + ruled + " ruled out: went wider." : "\nNo match from " + Span(model) + ": went wider.") : "");
        double sn = guess == null ? 0.5 : guess.Snow4; int four = now == null ? -1 : now.Sky[0], seen5 = now == null ? -1 : now.Sky[1]; if (four >= 0 && four != 2) sn = 0; else if (seen5 >= 0 && seen5 != 2) sn = 1; double su = Math.Max(sn, 1 - sn);
        bool told = now != null && guess != null, sure5 = told && (su >= 0.6 || hit); lSnow.Text = !told ? "Round 5 weather" : seen5 >= 0 ? "Round 5: " + Core.Sky[seen5].ToLower() : !sure5 ? "Round 5: not sure yet" : sn > 0.5 ? "Round 5: left to chance" : "Round 5: snow   (" + Pc(su) + ")"; lSnow.BackColor = seen5 >= 0 ? Pal.On : told && 1 - sn > 0.85 ? Pal.Good : Pal.Btn;
        for (int v = 0; v < 3; v++) { var s = five[0, v]; s.Known = told; s.P = !told ? 0 : seen5 >= 0 ? (v == seen5 ? 1 : 0) : four >= 0 && four != 2 ? (v == 2 ? 1 : 0) : guess.Sky[1][v]; s.Pick = told && s.P > 0.85; s.Invalidate(); }
        lMore.Text = !told || seen5 >= 0 ? "" : !sure5 ? "Round 4 or round 5 always has snow. Mark more to find out which." : sn > 0.5 ? "The sure snow is on round 4 (" + Pc(su) + "). After that the game picks round 5 at random, so these are just the odds." : "This is the sure snow. Round 4 is picked at random.";
        if (now != null && guess != null && !nothingFits && !hit) lSeed.Text += "\n" + Ask();
        var m = model; lLearn.Text = m == null ? "" : m.Trust < 0.3 && m.Games >= 3 ? "Your " + m.Games + " games don't fit the roll order the tool expects, so don't trust the chances. Check that the restart key is the right one and that you play solo." : (m.Sure > 0.8 ? Usual(m) : "Restart delay: not settled yet. Mark more games.") + (m.Games == 0 ? "\n" + (give > 0 ? "Your own give or take." : "Starting delay, refined by your games.") : "\nRoll order: " + (m.Trust > 0.99 ? "fits your " : "not sure, from your ") + (m.Games == Core.Recent ? "last " : "") + m.Games + (m.Games == 1 ? " marked game." : " marked games.")) + (exact ? "\nParts and snow: worked out from the seed." : late0 == null ? "" : "\nParts: " + (late0[2].Max() > 0.6 ? "place known." : "place not sure.") + " Snow: " + (late0[3].Max() > 0.6 ? "place known." : "place not sure."));
        lLearn.ForeColor = m != null && m.Games >= 3 && m.Trust < 0.3 ? orange : Pal.Tx;
    }

    // ---- the restart timer
    volatile Aim aim; List<Core.Moment> plans = new List<Core.Moment>(); double planned, random; int planNo; bool planning; Beeper beep;
    // a match this far outside the range is more likely a wrong mark than a slow restart: real ones have stayed within about 15 ms of it
    bool Odd { get { int lo, hi; if (!wider || now == null || guess == null || model == null || !Core.Range(model, out lo, out hi)) return false; return unchecked((int)(guess.Seed - now.Press)) > hi + 30; } }
    static string Span(Core.Model m) { int lo, hi; Core.Range(m, out lo, out hi); return lo + " to " + hi + " ms"; } static string Usual(Core.Model m) { return "Restart delay: " + m.Delay.ToString("0") + " ms. It looks from " + Span(m) + " first, then 1 ms further at a time."; }
    double Bias { get { if (habit.Count < 5) return 0; var s = habit.OrderBy(x => x).ToArray(); return (s[(s.Length - 1) / 2] + s[s.Length / 2]) / 2.0; } }
    double PressSd { get { int n = habit.Count; if (n < 5) return 15; var s = habit.OrderBy(x => x).ToArray(); Func<double, double> at = q => { double p = q * (n - 1); int i = Math.Min(n - 2, (int)p); return s[i] + (p - i) * (s[i + 1] - s[i]); }; double sd = (at(0.75) - at(0.25)) / 1.349, k = 15.0 / n; return Math.Max(3, Math.Sqrt((k * 225 + n * sd * sd) / (n + k)) * Math.Sqrt(1 + 1.0 / n)); } }
    void ShowHabit() { tSound.Text = sound ? "Beeps on" : "Beeps off"; tSound.Set(sound); int n = habit.Count, b = (int)Math.Round(Bias); lHabit.Text = n < 5 ? "Your timing: " + n + " of 5 timed presses. After 5, GO moves to make up for pressing early or late. Until then your presses are assumed to vary by 15 ms." : "Your timing: " + (b == 0 ? "on the beep" : Math.Abs(b) + " ms " + (b > 0 ? "late" : "early")) + ", give or take " + PressSd.ToString("0") + " (last " + n + " presses)." + (b == 0 ? "" : " GO now comes " + Math.Abs(b) + " ms " + (b > 0 ? "earlier" : "later") + " to make up for it."); }
    bool Ready { get { return model != null && model.Sure > 0.8 && model.Trust > 0.8 && f0 != null && f0.Width < 400; } }
    void Replan() {
        int no = ++planNo; planned = Uptime.Now(); if (aim != null || !timed) return; if (!Ready || !Wanted) { plans = new List<Core.Moment>(); planning = false; ShowPlans(); return; }
        planning = true; var g = (int[])goal.Clone(); var m = model; double sd = PressSd; ShowPlans(); uint from = unchecked((uint)(long)(planned + Bias) + 4500);
        ThreadPool.QueueUserWorkItem(delegate { List<Core.Moment> l = new List<Core.Moment>(); double r = 0; try { l = Core.Plan(Core.Ahead(m, sd), g, from, new[] { 7000, 60000, 300000, 900000 }, m.Trust, out r); } catch { } try { BeginInvoke((Action)(() => { if (no != planNo || aim != null) return; plans = l; random = r; planning = false; ShowPlans(); })); } catch { } });
    }
    double Until(Core.Moment p) { return unchecked((int)(p.Press - (uint)(long)Uptime.Now())) - Bias; }
    static string Ms(double left, bool full) { int t = (int)Math.Max(0, Math.Floor(left)); return t < 60000 && !full ? t / 1000 + "." + (t % 1000).ToString("000") : t / 60000 + ":" + (t / 1000 % 60).ToString("00"); }
    void ShowPlans() {
        bool on = aim != null; tStop.Visible = on; tPractice.Enabled = !on && pick.Vk != 0; for (int i = 0; i < 4; i++) { bool v = !on && i < plans.Count; if (v) { string w = "in " + Ms(Until(plans[i]), true) + "      your chance " + Pc(plans[i].Chance); if (plansT[i].Text != w) plansT[i].Text = w; } if (plansT[i].Visible != v) plansT[i].Visible = v; }
        string t = on ? "" : pick.Vk == 0 ? "Pick your restart key at the top left first." : !Ready ? "The timer needs to know your restart delay first. Mark more games. You can practice until then." : !Wanted ? "Press What I want above and click the spots you'd like." : plans.Count == 0 ? planning ? "Looking through the next 15 minutes..." : "Nothing found. Ask for less." : "Pick a moment, then restart on the long beep.\nA random restart gives this " + Pc(random) + " of the time."; if (lNext.Text != t) lNext.Text = t;
    }
    void Arm(Core.Moment p, bool practice) {
        if (aim != null || pick.Vk == 0) return; Uptime.Sync(); var x = new Aim { Press = p.Press, Chance = p.Chance, Practice = practice }; double t = Uptime.Now(); x.Cue = t + unchecked((int)(x.Press - (uint)(long)t)) - (t - Math.Floor(t)) + 0.5 - Bias; if (x.Cue < t + 1500) { Replan(); return; }
        aim = x; beat.Interval = 15; lSay.Text = (practice ? "Practice. " : "Your chance: " + Pc(p.Chance) + ". ") + (pick.After > 0 ? "Open the pause menu now and stop on the last confirm." : "Your key still restarts the game."); Beeps(); new Thread(() => Marks(x)) { IsBackground = true, Priority = ThreadPriority.Highest }.Start(); ShowPlans(); Beat();
    }
    void Beeps() { Hush(); if (sound) beep = new Beeper(Uptime.Qpc(aim.Cue)); } void Hush() { if (beep != null) beep.Off = true; beep = null; }
    void Disarm() { aim = null; Hush(); if (beat != null) beat.Interval = 33; clock.Set("Ready", "", 0, false); }
    // wakes the window exactly at every lamp and at GO, however busy its own timer is
    void Marks(Aim x) { for (int i = 4; i >= 0; i--) { double at = x.Cue - 1000 * i, left; while ((left = at - Uptime.Now()) > 0) { if (aim != x || stop) return; if (left > 2.5) Thread.Sleep(left > 60 ? 40 : 1); else Thread.SpinWait(50); } if (left < -500) continue; try { BeginInvoke((Action)(() => { if (aim == x) { Beat(); clock.Update(); } })); } catch { return; } } }
    void Beat() {
        if (asked > 0 && Uptime.Now() - asked > 5000) { asked = -1e9; tForget.Text = "Forget all games"; tForget.Set(false); } if (!timed) return; if (aim == null) { if (plans.Count == 0) return; if (!planning && (Uptime.Now() - planned > 30000 || Until(plans[0]) < 2500)) Replan(); else ShowPlans(); return; }
        double left = aim.Cue - Uptime.Now(); if (left < -1500) { Disarm(); lSay.Text = "No press caught near GO. Pick another moment."; Replan(); return; }
        int lamps = left > 4000 ? 0 : left > 3000 ? 1 : left > 2000 ? 2 : left > 1000 ? 3 : left > 0 ? 4 : 5; clock.Set(left <= 0 ? "GO" : Ms(left, false), beep != null && beep.Error != null ? "No sound device. Follow the lamps." : sound ? "Restart on the long beep" : "Restart on GO", lamps, left <= 0);
    }
    // a caught restart while the timer page is open
    void Caught(uint t) {
        if (aim == null) return; var x = aim; int off = unchecked((int)(t - x.Press)); double raw = off + Bias; if (raw < -1000) { lSay.Text = "That press came " + (-raw / 1000).ToString("0.0", CultureInfo.InvariantCulture) + " s before GO. The countdown goes on."; return; }
        Disarm(); bool fits = Math.Abs(raw) <= 250; if (fits) { habit.Add((int)Math.Round(raw)); if (habit.Count > 20) habit.RemoveAt(0); } clock.Set((off > 0 ? "+" : off < 0 ? "-" : "") + Math.Abs(off) + " ms", off == 0 ? "exactly on time" : off > 0 ? "late" : "early", 0, false); lSay.Text = (fits ? "" : "Too far off to count towards your timing. ") + (x.Practice ? "Practice done." : "Now mark what you find. The left column says how likely it is that you got it."); Replan();
    }
}
// ==== The maps after Origins: what they share ====
// Tier 0: checked against real loads. 1: read from the game's scripts, picked while the map loads. 2: from the scripts only, picked after you spawn. Tier 2 marks never rule out a seed
// XY: where each spot is. At: one place, when the choice is what stands there
public class MapItem { public string Name, Short; public int N, Tier; public string[] Spots; public int[] XY, At, Order; public float[][][] Art; public int Full { get { return (1 << N) - 1; } } public int Spot(int place) { return Order == null ? place : Order[place]; } public int Place(int spot) { return Order == null ? spot : Array.IndexOf(Order, spot); } }   // Order: the spots in the order they are shown, if that is not the order of the game
public class MapPick { public uint Seed; public int[] V, Num, Route, Extra, Signs; public int Tram, Tram2, Rolls; }   // Signs: the symbols of D.SignSpots. Num: rounds and the like. Extra: numbers of dots for the map
public class MapRun {
    public uint Press; public int[] Open; public readonly MapDef D; public MapRun(MapDef d, uint press) { D = d; Press = press; Open = d.Items.Select(x => x.Full).ToArray(); }
    public bool Any { get { return Enumerable.Range(0, Open.Length).Any(i => Open[i] != D.Items[i].Full); } }
    public override string ToString() { return D.Tag + " " + Press + " " + string.Join(",", Open.Select(x => "" + x).ToArray()); }
    public static MapRun Parse(MapDef d, string s) {
        var p = s.Split(' '); uint u; int v = 0; if (p.Length != 3 || !uint.TryParse(p[1], out u)) return null; var r = new MapRun(d, u); var q = p[2].Split(','); if (q.Length < d.Saved || q.Length > r.Open.Length || q.Any(x => !int.TryParse(x, out v))) return null;
        var all = q.Select(x => int.Parse(x)).Concat(d.Items.Skip(q.Length).Select(x => x.Full)).ToArray(); if (p[0] != d.Tag && !d.Older(p[0], all)) return null; for (int i = 0; i < all.Length; i++) if (all[i] <= 0 || all[i] > d.Items[i].Full) return null; r.Open = all; return r;
    }
    public bool Fits(MapPick p, int tier) { for (int i = 0; i < Open.Length; i++) if (D.Items[i].Tier <= tier && (Open[i] >> p.V[i] & 1) == 0) return false; return true; }
    public int Marks(int lo, int hi) { return Enumerable.Range(0, Open.Length).Count(i => D.Items[i].Tier >= lo && D.Items[i].Tier <= hi && Open[i] != D.Items[i].Full); }
}
// the game's own random generator, one roll at a time. Last: a pick from a list with array::random. The game counts its list from the end there (seen in 6 marked games)
public class Dice { uint s; public int Count; public uint Now { get { return s; } } public Dice(uint seed) { s = seed; } public int Raw() { unchecked { s = s * 214013u + 2531011u; } Count++; return (int)(s >> 17); } public int Of(int n) { return Raw() * n >> 15; } public int Last(int n) { return n - 1 - Of(n); } public void Skip(int n) { while (n-- > 0) Raw(); } public int[] Mix(int n) { var l = Enumerable.Range(0, n).ToArray(); for (int i = 0; i < n; i++) { int j = Of(n), t = l[i]; l[i] = l[j]; l[j] = t; } return l; } }
// One map. Item 0 is always the character and item 1 the spawn spot
public abstract class MapDef {
    public const int Who = 0, Begin = 1; protected static MapItem It(int tier, string name, string brief, int[] xy, params string[] spots) { return new MapItem { Name = name, Short = brief, Tier = tier, N = spots.Length, Spots = (string[])spots.Clone(), XY = xy }; }
    public string Name, SpawnLabel, Empty; public MapItem[] Items; public int[] Steps; public string[] StepNames; public int[][] Rows; public int Enough = 5;   // Rows: the items in the middle, first the ones that find the seed, then the unchecked ones
    public List<SpawnGroup> Groups; public float[] View; public object[][] Labels; public int[] ExtraXY; public string ExtraShort;   // Groups: the spawn groups it starts with, null = every spot on its own. View: middle x and y, width and height of the map in game units
    public int Start = 25, Settled; public double StartSd = 6; public string Log; public int Clock = -1; public int Gone = -1, Instead; public int[] Trio; public int Codes = -1; public string[] CodeNames; public string[] Odds; public int[] OddsNum; public int[][] OddsRounds; public int[] Tall; public int Foot; public string ComboRound = "Spiders", ComboTitle = "Possible challenges", Tell = "mark one of your challenges"; public int[] Show = new int[0]; public string[] Heads, ComboNames; public int[] Combo; public int Mid = 650, ArtRow = -1; public bool Narrow; public string SignHead, SignName; public string[] SignSpots; public float[][][] SignArt;   // SignSpots: places that each show one of the drawings, filled in once the seed is known.  Odds: this map only shows the top list, and on the right the odds of these rounds and of every code. Heads: a title for each list in Rows. Mid: how wide the middle is. Tall: how high the rows of each list are, if the page is full. Foot: room for text under the odds. Show: items with their odds at the top right. Tell: what settles it Narrow: marks on things picked after you spawn choose between the seeds that fit, or point to a longer delay, but never rule out all of them
    // Start: the give or take before any game is marked. StartSd: how far the usual delay may be from 35 ms. Settled: after this many games the range may be as narrow as 20, 0 = right away.  Log: a file that notes every load, for the checker in the debug folder.  Clock: the number in Num that says how many seconds after the first teleport the rocket alarm starts.  Trio: three items that share the same three options, so two of them give the third.  Gone: a step from an earlier version. Instead: the one that took its place
    public abstract MapPick Eval(uint seed); public string Tag = "run"; int saved; public int Saved { get { return saved > 0 ? saved : Items.Length; } set { saved = value; } }   // Saved: the fewest marks a saved game can have, for games from before a mark was added
    public virtual string Note(MapPick p) { return ""; } public virtual bool Older(string tag, int[] v) { return false; } public abstract string Rounds(MapResult r); public abstract string More(MapResult r);
    protected static string Likely(MapResult r, int num) { var g = r.L.GroupBy(x => x.Key.Num[num]).OrderByDescending(x => x.Sum(y => y.Value)).First(); return "round " + g.Key + " (" + Helper.Pc(g.Sum(y => y.Value)) + ")"; }

    // Some scripts roll again and again and let the roll decide how long they wait. This keeps them in the order the game wakes them: earliest first, and on the same frame the one that went to sleep last (seen in 6 marked games)
    protected class Clocks {
        public readonly Dice D; readonly int[] kind, due, set; int no; public int Laid; public Clocks(Dice d, params int[] kinds) { D = d; kind = kinds; due = kinds.Select(x => int.MaxValue).ToArray(); set = new int[kinds.Length]; }
        public const int PowerUp = 0, Zone = 1, Kiosk = 2, Fizz = 3, Tick = 4, Crystal = 5, Once = 6; public void At(int k, int f) { due[k] = f; set[k] = no++; } public Action Last; int laid;   // Fizz: the Wunderfizz machines are set up half a second apart, then the game picks one. Tick: every frame. Once: one roll, at the frame set with At
        public void Roll(int k, int f) { double w; if (kind[k] == PowerUp) { w = 2.5 + 2.5 * D.Raw() / 32768; D.Skip(3); w = (w - 0.1) * D.Raw() / 32768; } else if (kind[k] == Fizz) { if (laid++ == Laid) { due[k] = int.MaxValue; Last(); return; } w = 0.5; } else if (kind[k] == Once) { D.Skip(1); due[k] = int.MaxValue; return; } else if (kind[k] == Tick) { D.Skip(1); w = 0.05; } else if (kind[k] == Crystal) { w = 5 + 2.0 * D.Raw() / 32768; D.Skip(3); } else if (kind[k] == Zone) w = 0.5 + 0.5 * D.Raw() / 32768; else w = 0.2 + 0.3 * D.Raw() / 32768; due[k] = f + Math.Max(1, (int)(w * 20 + 0.5)); set[k] = no++; }
        public void Run(int f) { while (true) { int b = -1; for (int k = 0; k < due.Length; k++) if (due[k] <= f && (b < 0 || (due[k] < due[b] || due[k] == due[b] && set[k] > set[b]))) b = k; if (b < 0) return; Roll(b, f); } }
    }
    // ---- learning the restart delay from the games you marked, as on Origins: 35 ms at first, never below 0, the last 20 games
    public class Model { public double Delay = 35, Spread = 25; public int Games, Give; double By { get { return Give > 0 ? Give : Spread; } } public int Lo { get { return Math.Max(0, (int)Math.Round(Delay - By)); } } public int Hi { get { return (int)Math.Round(Delay + By); } } }   // Give: your own give or take, 0 = auto
    // A restart can take longer than usual. The longest one seen in a marked game took 171 ms, so nothing past 175 is tried
    public const int Longest = 175, Widest = 25; const int Far = Longest + 1; static readonly double[] Sds = { 5, 8, 11, 15, 20, 25, 35 }, SdPrior = { 0.02, 0.03, 0.05, 0.1, 0.2, 0.25, 0.35 };
    readonly Dictionary<uint, MapPick> seen = new Dictionary<uint, MapPick>(); protected MapPick Get(uint s) { MapPick p; if (!seen.TryGetValue(s, out p)) { if (seen.Count > 100000) seen.Clear(); seen[s] = p = Eval(s); } return p; }
    protected void Renew() { seen.Clear(); } protected virtual void Study(IList<MapRun> all, Model m) { }   // Study: what else the marked games settle
    public Model Learn(IList<MapRun> all) { foreach (var t in Items) if (t.Tier == 1 && Gone >= 0 && t == Items[Instead]) t.Tier = 2; var m = Learn0(all); Study(all, m); return m; }
    Model Learn0(IList<MapRun> all) {
        var games = all.Where(g => g.Marks(0, 1) >= 2).ToList(); games = games.Skip(games.Count - 20).ToList(); var m = new Model { Games = games.Count, Spread = Start }; if (games.Count == 0) return m;
        var log = new double[Sds.Length, Far]; for (int k = 0; k < Sds.Length; k++) for (int i = 0; i < Far; i++) { double z = (i - 35) / StartSd; log[k, i] = Math.Log(SdPrior[k] * (0.97 * Math.Exp(-z * z / 2) / 15 + 0.03 * Math.Exp(-i / 800.0) / 800)); }
        foreach (var g in games) {
            var hits = Enumerable.Range(0, Far).Where(d => g.Fits(Get(unchecked(g.Press + (uint)d)), 1)).ToArray(); double room = Math.Max(1, hits.Length) / (double)Far;
            for (int k = 0; k < Sds.Length; k++) { var sum = new double[Far]; int r = (int)(4 * Sds[k]); foreach (int h in hits) for (int i = Math.Max(0, h - r); i <= Math.Min(Far - 1, h + r); i++) { double z = (h - i) / Sds[k]; sum[i] += Math.Exp(-z * z / 2) / (Sds[k] * 2.5066); } for (int i = 0; i < Far; i++) log[k, i] += Math.Log(0.8 * sum[i] + 0.2 * room); }
        }
        double top = double.MinValue; int best = 0; for (int k = 0; k < Sds.Length; k++) for (int i = 0; i < Far; i++) if (log[k, i] > top) { top = log[k, i]; best = i; }
        double w = 0, dl = 0, sp = 0; for (int k = 0; k < Sds.Length; k++) for (int i = Math.Max(0, best - 60); i < Math.Min(Far, best + 60); i++) { double p = Math.Exp(log[k, i] - top); w += p; dl += p * i; sp += p * Sds[k]; } m.Delay = dl / w; m.Spread = Math.Min(Widest, Math.Max(1, sp / w)); if (Settled > 0) m.Spread = Math.Max(m.Spread, Start - (Start - 20.0) * Math.Min(1, games.Count / (double)Settled)); return m;
    }
    public MapResult Search(Model m, MapRun g) {
        var o = new MapResult(); Func<int, MapPick> at = d => Get(unchecked(g.Press + (uint)d)); Action<int> range = tier => { for (int d = m.Lo; d <= m.Hi; d++) { var p = at(d); if (g.Fits(p, tier)) { double z = (d - m.Delay) / Math.Max(3, m.Spread); o.L.Add(new KeyValuePair<MapPick, double>(p, Math.Exp(-z * z / 2))); } } };
        range(1);
        if (o.L.Count == 0) { o.Way = 1; for (int k = 1; k <= Longest && o.L.Count == 0; k++) foreach (int d in new[] { m.Lo - k, m.Hi + k }) if (d >= 0 && d <= Longest) { var p = at(d); if (g.Fits(p, 1)) o.L.Add(new KeyValuePair<MapPick, double>(p, 1)); } }
        if (Narrow && g.Marks(2, 2) > 0) { var also = o.L.Where(x => g.Fits(x.Key, 2)).ToList(); for (int k = 1; k <= Longest && also.Count == 0; k++) foreach (int d in new[] { m.Lo - k, m.Hi + k }) if (d >= 0 && d <= Longest) { var p = at(d); if (g.Fits(p, 2)) { also.Add(new KeyValuePair<MapPick, double>(p, 1)); o.Way = 1; } } if (also.Count > 0) o.L = also; else o.Off = true; }
        double all = o.L.Sum(x => x.Value); o.L = o.L.Select(x => new KeyValuePair<MapPick, double>(x.Key, x.Value / all)).OrderByDescending(x => x.Value).ToList(); return o;
    }
}
// Off: no delay gives all the marks. Way: 0 in the usual range, 1 a longer or shorter delay than usual, found by stepping out 1 ms at a time
public class MapResult { public List<KeyValuePair<MapPick, double>> L = new List<KeyValuePair<MapPick, double>>(); public int Way; public bool Off; public bool Hit { get { return L.Count == 1; } } public double P(int item, int spot) { return L.Where(x => x.Key.V[item] == spot).Sum(x => x.Value); } }
// ==== Shadows of Evil ====
public class SoeDef : MapDef {
    static readonly string[] Nine = Enumerable.Range(1, 9).Select(i => "" + i).ToArray(), Perk = { "Juggernog", "Speed Cola", "Double Tap" };
    const int Drop = 2, Tram = 20, Box = 3, Perks = 4, Code = 7, Door = 10, Fuse = 13, Spray = 16, PodsAt = 14;
    public SoeDef() {
        Name = "Shadows of Evil"; SpawnLabel = "Spawn, facing the Junction door"; Tag = "run4"; Groups = new List<SpawnGroup> { new SpawnGroup { Set = 6, Name = "Left" }, new SpawnGroup { Set = 9, Name = "Right" } }; Codes = Code; CodeNames = new[] { "Canals sign", "Footlight sign", "Waterfront sign" }; Odds = new[] { "First Parasites", "First Meatballs" }; OddsNum = new[] { 1, 0 }; OddsRounds = new[] { new[] { 5, 6 }, new[] { 9, 10 } };
        Saved = 20; Gone = Drop; Instead = Tram; Trio = new[] { Perks, Perks + 1, Perks + 2 }; Steps = new[] { Who, Begin, Perks, Perks + 1, Perks + 2, Box, Tram }; StepNames = new[] { "who you are", "where you spawned", "the Waterfront perk", "the Footlight perk", "the Canals perk", "first box", "where the tram starts" };
        Rows = new[] { new[] { Perks, Perks + 1, Perks + 2, Box, Tram }, new int[0] }; View = new[] { 3750f, -5350f, 7000f, 8700f }; ExtraXY = PodXY; ExtraShort = "Pod";
        Labels = new[] { new object[] { "Spawn", 350f, -5900f }, new object[] { "Junction", 3500f, -5650f }, new object[] { "Canals", 2600f, -1500f }, new object[] { "Footlight", 5900f, -4500f }, new object[] { "Waterfront", 3700f, -8300f } };
        Empty = "Perk machines: look at the broken bottle at each district's entrance. Red is Juggernog, green Speed Cola, orange Double Tap.";
        // The spots are in the game's own order. Don't change it
        Items = new[] {
            It(0, "Character", "", null, "Floyd Campbell", "Jack Vincent", "Jessica Rose", "Nero Blackstone"),
            It(0, "Spawn", "", null, "Front right", "Front left", "Back left", "Back right"),
            It(1, "Spawn power-up", "Power-up", null, "Double Points", "Insta-Kill", "Max Ammo"),
            It(0, "First box", "Box", new[] { 2467, -7814, 4311, -3950, 926, -2958 }, "Waterfront, down the middle stairs", "Footlight, next to the perk machine", "Canals, opposite the rift door"),
            It(0, "Waterfront perk", "", null, Perk), It(0, "Footlight perk", "", null, Perk), It(0, "Canals perk", "", null, Perk),   // the three places in the order of PerkXY
            It(0, "Code, Canals sign", "", null, Nine), It(0, "Code, Footlight sign", "", null, Nine), It(0, "Code, Waterfront sign", "", null, Nine),
            It(2, "Shield, Waterfront", "Shield", new[] { 2634, -7197, 2918, -7742, 2434, -6596 }, "Perk machine room, under the window", "Room with the tall wooden box", "Top of the powered stairs"),
            It(2, "Shield, Canals", "Shield", new[] { 1971, -3684, 1337, -3559, 924, -3330 }, "Room with the lion heads, left of the pod", "Raised bridge to the perk machine", "Perk machine room, by the window"),
            It(2, "Shield, Footlight", "Shield", new[] { 4477, -4479, 4573, -4096, 4676, -3645 }, "Bench across from the perk machine", "Fence left of the perk machine", "Stairs room, right of the box spot"),
            It(2, "Fuse, Waterfront", "Fuse", new[] { 993, -8651, 2041, -8391, 1249, -8333 }, "Left of the box spot by the train", "Barrel near the beast chalice", "Railing across from the box spot"),
            It(2, "Fuse, Canals", "Fuse", new[] { 797, -3182, 684, -2648, 704, -2952 }, "Bridge, perk machine side", "Bridge, across from the KN-44", "Bridge, fruit cart in the middle"),
            It(2, "Fuse, Footlight", "Fuse", new[] { 5779, -2202, 5243, -2489, 4608, -2978 }, "Corner by the HVK-30", "Pillar on the bridge", "Barrel up the stairs, perk side"),
            It(2, "Sprayer, spawn", "Sprayer", new[] { 1213, -5288, 1044, -5586, 690, -5397 }, "Box right of the beast chalice", "Back of the truck by Quick Revive", "Window grate by Nero's stairs"),
            It(2, "Sprayer, Junction", "Sprayer", new[] { 3113, -5302, 2847, -4532, 3369, -4886 }, "Crate in the middle, by the KRM-262", "Chair left of Stamin-Up", "Box left of the Footlight door"),
            It(2, "Sprayer, Canals", "Sprayer", new[] { 2479, -4252, 1850, -4731, 721, -3213 }, "Box by the beast chalice", "Fruit stand left of the entrance", "Box right of the GobbleGums"),
            It(2, "Sprayer, Waterfront", "Sprayer", new[] { 2798, -6652, 2406, -6542, 2751, -7375 }, "Rubble left of the entrance", "Top of the powered stairs", "Box left of the GobbleGums"),
            It(2, "Tram start", "", null, "Waterfront", "Footlight", "Canals"),
        };
        Items[Perks].At = new[] { 2827, -6953 }; Items[Perks + 1].At = new[] { 4672, -4175 }; Items[Perks + 2].At = new[] { 957, -3728 };
    }
    // the first version listed the places under each perk ("game" lines), and "run2" had left and right for the spawn. In "run3" the tram mark was its destination, so it is left out
    public override bool Older(string tag, int[] v) {
        if (tag == "run3") { v[Tram] = 7; return true; } if (tag == "run2") { if (v[Begin] < 1 || v[Begin] > 3) { if (v[Begin] != 15) return false; } else v[Begin] = v[Begin] == 1 ? 6 : v[Begin] == 2 ? 9 : 15; return true; } if (tag != "game" && tag != "run") return false; if (v[Begin] < 1 || v[Begin] > 15) return false; if (tag == "run") return true; var was = (int[])v.Clone();
        for (int at = 0; at < 3; at++) { int m = 0; for (int k = 0; k < 3; k++) m |= (was[Perks + k] >> at & 1) << k; for (int k = 0; k < 3; k++) if (was[Perks + k] == 1 << at) m = 1 << k; v[Perks + at] = m == 0 ? 7 : m; } return true;
    }
    public override string Rounds(MapResult r) { return "Parasites: " + Likely(r, 1) + "\nMeatballs: " + Likely(r, 0); }
    public override string More(MapResult r) {
        var p = r.L[0].Key; return "Sword code, " + (r.Hit ? "in the order Canals, Footlight, Waterfront" : Helper.Pc(r.L[0].Value) + " sure") + ":\n      " + (p.V[7] + 1) + "  -  " + (p.V[8] + 1) + "  -  " + (p.V[9] + 1) + "\nCount the 9 symbols around the sword wall from bottom left, over the top, to bottom right.\n\nThe box goes from " + string.Join(", then ", p.Route.Take(3).Select(i => BoxNames[i]).ToArray()) + ".\n\nNot checked yet: pods at the orange dots, and everything in the lower list.";
    }
    // The tram: the game shuffles its three stations, starts it at the first one, then flips a coin for the way it goes. It leaves by itself when the Junction door opens. The other ways to read it, a different order
    // of the stations or the roll that the scripts show, stay in as a check: a marked tram only rules seeds out while your own marked games clearly agree with one of them
    static readonly int[][] Ways = { new[] { 2, 1, 0 }, new[] { 0, 1, 2 }, new[] { 0, 2, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0 }, new[] { 2, 0, 1 } }; static readonly double[] WayPrior = { 0.5, 0.002, 0.002, 0.002, 0.002, 0.002 }; int way0;   // stations: Waterfront, Footlight, Canals. The first way is the map file's order read from the end, as the game does with every list: right in 10 of 11 marked games
    static int To(int way, MapPick p) { return Ways[way % 6][way < 6 ? p.Tram : p.Tram2]; }
    public override string Note(MapPick p) { return Items[Tram].Tier == 2 ? "\nThe tram should start at " + Items[Tram].Spots[p.V[Tram]] + (tested == 0 ? ". Not checked yet" : ". Not sure yet: this fits " + fits + " of your " + tested + (tested == 1 ? " marked game" : " marked games")) + "." : ""; } int tested, fits;
    protected override void Study(IList<MapRun> all, Model m) {
        var log = Enumerable.Range(0, 13).Select(w => Math.Log(w == 12 ? 0.5 : WayPrior[w % 6] * (w < 6 ? 1 : 0.004))).ToArray(); int games = 0; var fit = new int[13];   // the last one: none of them, the tram can't be told from the seed
        foreach (var g in all.Where(x => x.Open[Tram] != 7 && x.Marks(0, 1) >= 4)) {
            var hit = new double[13]; double sum = 0; for (int d = 0; d <= Longest; d++) { var p = Get(unchecked(g.Press + (uint)d)); if (!g.Fits(p, 1)) continue; double z = (d - m.Delay) / Math.Max(3, m.Spread), by = Math.Exp(-z * z / 2) + 0.002; sum += by; for (int w = 0; w < 12; w++) if ((g.Open[Tram] >> To(w, p) & 1) == 1) hit[w] += by; }
            if (sum == 0) continue; games++; for (int w = 0; w < 12; w++) if (hit[w] > sum / 2) fit[w]++; for (int w = 0; w < 13; w++) log[w] += Math.Log(w == 12 ? Enumerable.Range(0, 3).Count(i => (g.Open[Tram] >> i & 1) == 1) / 3.0 : 0.05 + 0.9 * hit[w] / sum);
        }
        double top = log.Max(), all1 = log.Sum(x => Math.Exp(x - top)); int best = Array.IndexOf(log, top); bool sure = best < 12 && games >= 4 && 1 / all1 > 0.97; if (best == 12) best = 0; tested = games; fits = fit[best]; if (best != way0) { way0 = best; Renew(); } Items[Tram].Tier = sure ? 1 : 2;
    }
    // the pods in the map file's order, and which ones share a zone
    static readonly int[] PodXY = { 3036, -5762, 2702, -5848, 2174, -4783, 1980, -3502, 2118, -4157, 1959, -7539, 4735, -3920, 2752, -7541, 2968, -8586, 6394, -3828, 1887, -1942, 895, -3048, 990, -8996, 1950, -5452 }; static readonly int[] PodZone = { 0, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 };
    static readonly string[] BoxNames = { "Waterfront", "Footlight", "Canals, across the water", "Footlight, lower level", "Waterfront, by the train", "Underground", "Canals" };
    static readonly int[][] SprayIx = { new[] { 0, 0 }, new[] { 0, 1 }, new[] { 1, 0 }, new[] { 1, 1 }, new[] { 1, 2 }, new[] { 2, 0 }, new[] { 3, 0 }, new[] { 2, 1 }, new[] { 0, 2 }, new[] { 2, 2 }, new[] { 3, 1 }, new[] { 3, 2 } };

    // three numbers from nine. The game leaves a hole in its list when it takes one out, and "first" then means the one that has been there longest
    static int[] ThreeOf(Dice d) {
        var keys = Enumerable.Range(0, 9).ToList(); var val = Enumerable.Range(0, 9).ToDictionary(i => i); var o = new int[3];
        for (int k = 0; k < 3; k++) {
            int n = keys.Count; for (int i = 0; i < n; i++) { int j = d.Of(n), a, b; bool ha = val.TryGetValue(i, out a), hb = val.TryGetValue(j, out b); Put(keys, val, i, hb, b); Put(keys, val, j, ha, a); }
            o[k] = val[keys[0]]; val.Remove(keys[0]); keys.RemoveAt(0);
        } return o;
    }
    static void Put(List<int> keys, Dictionary<int, int> val, int k, bool has, int v) { if (has) { if (!val.ContainsKey(k)) keys.Add(k); val[k] = v; } else if (val.Remove(k)) keys.Remove(k); }

    // The frames (20 a second after the load) come from the scripts: everyone connected 6, everyone spawned 7, the round starts 66
    public override MapPick Eval(uint seed) {
        const int Joined = 2, Ready = 6, Spawned = 7, Round = 66;
        var d = new Dice(seed); var p = new MapPick { Seed = seed, V = new int[Items.Length], Num = new int[2] }; var v = p.V; d.Skip(4); var perks = d.Mix(3); v[Perks + perks[0]] = 1; v[Perks + perks[1]] = 0; v[Perks + perks[2]] = 2;   // the game shuffles the places, then gives them to Speed Cola, Juggernog and Double Tap
        d.Skip(31); p.Num[0] = 9 + d.Of(2); p.Num[1] = 5 + d.Of(2); d.Skip(1); v[Drop] = d.Last(3); var c = new Clocks(d, Clocks.PowerUp, Clocks.Zone, Clocks.Kiosk);
        c.Roll(0, Joined); var code = ThreeOf(d); for (int i = 0; i < 3; i++) v[Code + i] = code[i]; d.Skip(8);
        for (int f = Joined; f < Round; f++) {
            if (f == Spawned) { var ask = new Dice(d.Now); ask.Skip(20); p.Tram2 = ask.Mix(3)[0]; d.Skip(28); p.Tram = d.Mix(3)[0]; d.Skip(1); v[Tram] = To(way0, p); }   // the shield refills and the tram, before the clocks of that frame. The scripts show 20 rolls ahead of the tram, 11 marked games show 28
            c.Run(f); if (f == Joined) {
                d.Skip(2); int spot = d.Mix(4)[0]; v[Begin] = spot; d.Skip(1); v[Who] = d.Mix(4)[0]; d.Skip(5); c.Roll(1, f);   // the start spots in the map file: front right, front left, back left, back right
                var way = d.Mix(7).ToList(); int at = way.FindIndex(x => x == 0 || x == 1 || x == 6); v[Box] = way[at] == 0 ? 0 : way[at] == 1 ? 1 : 2; p.Route = way.Skip(at).ToArray();
            }
            if (f == Ready) { d.Skip(8); c.Roll(2, f); }
        }
        // the round starts: the pod sprayers, then the pods. The game lays out its craftables two per 0.1 s, so the fuses and the shield come 6 frames later. From here one more roll every frame
        c.Run(Round); var taken = new bool[4]; foreach (int i in d.Mix(12)) { var s = SprayIx[i]; if (!taken[s[0]]) { taken[s[0]] = true; v[Spray + s[0]] = s[1]; } }
        var pods = new List<int>(); var order = d.Mix(PodsAt); for (int i = PodsAt - 1; pods.Count < 5 && i >= 0; i--) { if (pods.Any(x => PodZone[x] == PodZone[order[i]])) break; pods.Add(order[i]); } p.Extra = pods.ToArray(); d.Skip(1);
        for (int f = Round + 1; f < Round + 6; f++) { c.Run(f); d.Skip(1); } c.Run(Round + 6); foreach (int i in new[] { Fuse, Fuse + 1, Fuse + 2, Door + 1, Door, Door + 2 }) v[i] = d.Of(3); return p;
    }
}
// ==== Zetsubou No Shima ====
// Read from the game's scripts and the map file by running the scripts. Checked against 9 marked games: character, spawn, box and pedestal symbol, and all three challenges in the 6 that had them. The order on frame 66 comes from those games
public class IslandDef : MapDef {
    static readonly string[] Perk = { "Double Tap", "Speed Cola", "Stamin-Up" }, Chests = { "the crash site", "the ruins", "the docks", "the meteor site", "the upper bunker" }; static readonly int[] Buckets = { 6, 8, 5, 12 };
    const int Box = 2, Drop = 3, Meteor = 4, Lair = 5, Second = 6, Frame = 7, Door = 8, Clamp = 9, Strap = 10, Visor = 11, Filter = 12, Trial = 13, Skull = 16;   // the game picks its list of challenge 1 first. The page calls that one 3, and the next two 1 and 2
    // the four symbols as the game draws them: 0 = nail, 1 = arrowhead, x, y, width, height
    static readonly float[][][] Signs = {
        new[] { new float[] { 0, 45, 49, 62, 207 }, new float[] { 0, 148, 49, 62, 207 }, new float[] { 1, 74, 306, 103, 190 } },
        new[] { new float[] { 0, 9, 10, 62, 168 }, new float[] { 1, 89, 10, 80, 167 }, new float[] { 0, 184, 10, 62, 166 }, new float[] { 0, 48, 190, 62, 163 }, new float[] { 1, 140, 190, 80, 163 }, new float[] { 1, 89, 362, 80, 148 } },
        new[] { new float[] { 0, 87, 29, 78, 204 }, new float[] { 0, 87, 284, 78, 204 } },
        new[] { new float[] { 0, 3, 13, 62, 207 }, new float[] { 1, 74, 15, 103, 205 }, new float[] { 0, 189, 13, 62, 207 }, new float[] { 1, 0, 258, 87, 204 }, new float[] { 0, 96, 262, 62, 207 }, new float[] { 1, 164, 258, 87, 206 } } };
    public IslandDef() {
        Name = "Zetsubou No Shima"; SpawnLabel = "Spawn spot, left to right as you load in"; Enough = 4;
        Steps = new[] { Who, Begin, Box, Skull }; StepNames = new[] { "who you are", "your spawn spot", "first box", "the symbol on the skull pedestal at spawn" };
        Rows = new[] { new[] { Box, Skull }, new[] { Trial + 1, Trial + 2, Trial } }; Heads = new[] { "MARK THESE, AFTER YOUR CHARACTER AND SPAWN SPOT", "YOUR CHALLENGES. MARK ONE IF MORE THAN ONE SET IS LEFT" }; Mid = 560; ArtRow = Skull; SignHead = "THE OTHER SKULL PEDESTALS, ONCE THE SEED IS FOUND"; SignName = "Symbols"; SignSpots = new[] { "Crash site", "Docks", "Bunker, KT-4 lab" }; SignArt = Signs; Saved = 16; Narrow = true;
        Odds = new[] { "First spiders" }; OddsNum = new[] { 0 }; OddsRounds = new[] { new[] { 5, 6, 7 } }; Combo = new[] { Trial + 1, Trial + 2, Trial }; ComboNames = new[] { "Challenge 1", "Challenge 2", "Challenge 3" }; View = new[] { 250f, 900f, 8000f, 9800f }; ExtraShort = "Bucket";
        ExtraXY = new[] { -196, -2852, -206, -1671, 54, -2152, -32, -2138, -9, -2330, -150, -1837, 2772, 521, 2709, 458, 2786, 818, 2202, 884, 2423, 580, 2371, 1107, 2256, 998, 3101, 793, -1137, 659, -1390, 187, -2050, 639, -2151, 887, -1831, 779, 2786, 2641, -2949, 1259, -3204, 990, -3100, 1128, -1622, 1473, 2568, 2419, 2376, 2221, -686, 752, 2789, 1980, 3389, 2221, 2452, 2303, -2804, 1354 };
        Labels = new[] { new object[] { "Spawn", -700f, -2900f }, new object[] { "Crash site", -2500f, -2800f }, new object[] { "Ruins", 3100f, -1900f }, new object[] { "Lab A", -1500f, 1150f }, new object[] { "Lab B", 2500f, 1250f }, new object[] { "Spider lair", -3000f, 1700f }, new object[] { "Meteor site", 3000f, 3000f }, new object[] { "Docks", -900f, 3300f }, new object[] { "Bunker", 400f, 3500f } };
        Empty = "The perks are the ones behind the webs, at the meteor site and in the spider lair. Quick Revive always comes with the first air drop.";
        // The spots are in the game's own order. Don't change it. Tier 3: taken off the page, so old marks on them count for nothing
        Items = new[] {
            It(1, "Character", "", null, "Tank Dempsey", "Nikolai Belinski", "Edward Richtofen", "Takeo Masaki"),
            It(1, "Spawn", "", null, "Far left", "Mid left", "Mid right", "Far right"),
            It(1, "First box", "Box", new[] { -2242, -2299, 3094, -1268 }, "Crash site, by the propeller trap", "Ruins, on the Lab B side"),
            It(3, "Jungle power-up", "Power-up", null, "Double Points", "Insta-Kill", "Max Ammo"),
            It(3, "Meteor site perk", "", null, Perk), It(3, "Spider lair perk", "", null, Perk), It(3, "Second air drop", "", null, Perk),
            It(2, "Shield, Lab A", "Shield", new[] { -1039, 644, -1518, 636, -1341, 456 }, "Pillar by the Kuda", "Pillar furthest from the Kuda", "Pillar by the trap"),
            It(2, "Shield, swamp", "Shield", new[] { 3059, -227, 1326, 372, 1867, 183 }, "Tree by the drop, ruins side", "Tree on the bunker side", "Tree in the middle, by the planter"),
            It(2, "Shield, bunker", "Shield", new[] { 946, 2201, 1433, 2846, 1644, 2254 }, "Rubble near the way in", "Far corner, by the planter", "Rubble by the box spot"),
            It(2, "Mask, crash site", "Mask", new[] { -2400, -1316, -2510, -1719, -2102, -2342 }, "By the propeller trap", "By the trap's switch", "By the box spot"),
            It(2, "Mask, meteor", "Mask", new[] { 3181, 1990, 3062, 1563, 2332, 2013 }, "By the green water", "By the vine door", "Near the perk machine"),
            It(2, "Mask, docks", "Mask", new[] { -1003, 2328, -914, 2658, -1182, 2709 }, "By the VMP on the wall", "By the planter", "By the zipline"),
            It(1, "Challenge 3", "", null, "One plant, 3 waterings", "Breathe from a spore", "Water 5 plants", "Shoot 5 spores", "Blow up 5 webs"),
            It(1, "Challenge 1", "", null, "Kill a calm Thrasher", "Plant power-up", "15 lured by a plant", "10 spore headshots", "20 while under water", "20 with the fan trap"),
            It(1, "Challenge 2", "", null, "8 spiders by spores", "3 while they mutate", "Eat a fruit", "30 with the plane trap", "5 Thrasher heads"),
            It(1, "Spawn pedestal", "", null, "2 nails, 1 arrow", "3 rows: 3, 2, 1", "2 nails only", "2 rows of 3"),
        };
        Items[Skull].Art = Signs; Items[Meteor].At = new[] { 2101, 2083 }; Items[Lair].At = new[] { -3169, 752 };
    }
    public override string Rounds(MapResult r) { return "Spiders: " + Likely(r, 0) + "\nThrasher: " + Likely(r, 1) + " or later"; }
    public override string More(MapResult r) {
        var p = r.L[0].Key; bool crash = p.V[Box] == 0; return "Air drops: Quick Revive at the start of round 2 on the Lab " + (crash ? "B" : "A") + " side, " + Perk[p.V[Second]] + " at round 6 on the Lab " + (crash ? "A" : "B") + " side.\n\nThe box goes from " + string.Join(", then ", p.Route.Take(4).Select(i => Chests[i]).ToArray()) + ".\n\nThe Thrasher waits until the bunker is open, and moves a round back if it meets the spiders.\n\nNothing here is checked in the game yet. Least sure: buckets at the orange dots, and everything in the lower list.";
    }

    // The frames (20 a second after the load) come from the scripts: everyone connected 6, the round starts 66
    public override MapPick Eval(uint seed) {
        const int Joined = 2, Ready = 6, Round = 66;
        var d = new Dice(seed); var p = new MapPick { Seed = seed, V = new int[Items.Length], Num = new int[2] }; var v = p.V; var c = new Clocks(d, Clocks.PowerUp, Clocks.Zone);
        d.Skip(3); var at = d.Mix(4); d.Skip(28);   // the places in the map file's order: right drop, left drop, meteor site, spider lair. Double Tap, Quick Revive, Speed Cola and Stamin-Up take them in the shuffled order
        for (int f = Joined; f < Round; f++) {
            c.Run(f);
            if (f == Joined) {
                p.Num[0] = 5 + d.Of(3); p.Num[1] = 5 + d.Of(3); v[Drop] = d.Last(3); c.Roll(0, f); d.Skip(8); v[Begin] = d.Mix(4)[0]; d.Skip(1); v[Who] = d.Mix(4)[0]; c.Roll(1, f);
                var way = d.Mix(5).ToList(); int first = way.FindIndex(x => x < 2); v[Box] = way[first]; p.Route = way.Skip(first).ToArray(); d.Skip(4);
            }
            if (f == Ready) d.Skip(4);
        }
        // alone, Quick Revive always comes with the first air drop, on the side away from the box. It changes places with the perk that was there
        int start = v[Box] == 0 ? 0 : 1, was = at[1]; var perk = new[] { 0, -1, 1, 2 }; for (int i = 0; i < 4; i++) if (i != 1) { int place = at[i] == start ? was : at[i]; v[place == 2 ? Meteor : place == 3 ? Lair : Second] = perk[i]; }
        c.Run(Round); d.Skip(24); var sign = d.Mix(4); v[Skull] = sign[0]; p.Signs = new[] { sign[1], sign[3], sign[2] }; d.Skip(1); v[Trial] = d.Last(5); v[Trial + 1] = d.Last(6); v[Trial + 2] = d.Last(5); foreach (int i in new[] { Visor, Filter, Strap, Frame, Door, Clamp }) v[i] = d.Of(3); c.Run(Round + 1);
        p.Extra = new int[4]; for (int i = 0, n = 0; i < 4; n += Buckets[i++]) p.Extra[i] = n + d.Of(Buckets[i]); return p;
    }
}
// ==== Der Eisendrache ====
// Read from the game's scripts and the map file by running the scripts. The spawn, character, box and paintings fit in 11 of 12 marked games. The dog round and the rocket aren't checked yet
public class CastleDef : MapDef {
    static readonly string[] Art = { "On the throne", "On his horse", "Monster battle", "Dead, with arrows" };
    const int Box = 2, Paint = 3, Fizz = 7, Handle = 8, Eagle = 9, Tanks = 10, Glass = 11;
    public CastleDef() {
        Name = "Der Eisendrache"; SpawnLabel = "Spawn spot, as you face when you load in"; Enough = 5;
        Steps = new[] { Begin, Who, Paint + 3, Box, Paint }; StepNames = new[] { "your spawn spot", "who you are", "the painting in the KRM-262 room", "first box", "the painting in the Great Hall" };
        Rows = new[] { new[] { Paint + 3, Box, Paint } }; Heads = new[] { "MARK THESE, AFTER YOUR SPAWN SPOT AND CHARACTER" };
        Odds = new[] { "First special round (dogs)" }; OddsNum = new[] { 0 }; OddsRounds = new[] { new[] { 5, 6 } }; Clock = 2; View = new[] { 200f, 2250f, 4300f, 4700f }; Labels = new object[0][]; Empty = "";
        // The spots are in the game's own order. Don't change it. Tier 3: not on the page
        Items = new[] {
            It(1, "Character", "", null, "Tank Dempsey", "Nikolai Belinski", "Edward Richtofen", "Takeo Masaki"),
            It(1, "Spawn", "", null, "Front left", "Front right", "Back left", "Back right"),
            It(1, "First box", "Box", new[] { -1149, 1945, 1243, 3091 }, "Courtyard", "Lower Courtyard"),
            It(1, "Great Hall painting", "", null, Art), It(3, "Sam's painting", "", null, Art), It(3, "Clock painting", "", null, Art), It(1, "KRM painting", "", null, Art),
            It(3, "First Wunderfizz", "Wunderfizz", new[] { -401, 1289, 1853, 3268 }, "Outside the Clock Tower", "Lower Courtyard, by the Vesper"),
            It(3, "Ragnarok handle", "Handle", new[] { 593, 2160, 155, 1395 }, "Roof, Lower Courtyard side", "Roof, spawn side"),
            It(3, "Shield eagle plate", "Shield", new[] { -1366, 1372, -600, 2780, -530, 1912 }, "Clock Tower, left of the desk", "Courtyard, crates by the big doors", "Stairs up to the Clock Tower"),
            It(3, "Shield fuel tanks", "Shield", new[] { 1053, 2311, 1652, 2077, 1263, 1728 }, "Crates by the window, upper side", "Small stairs, by the window", "Landing pad, by the stairs"),
            It(3, "Shield window", "Shield", new[] { -263, 3012, -1430, 2392, -282, 2570 }, "Above the teleporter door", "By the pyramid, behind the statue", "Above the Pack-a-Punch spot"),
        };
    }
    public override string Rounds(MapResult r) { return "Dogs: " + Likely(r, 0); }
    public override string More(MapResult r) { return ""; }

    // The frames (20 a second after the load) come from the scripts: everyone connected 6, everyone spawned 7, the round starts 66
    public override MapPick Eval(uint seed) {
        const int Joined = 2, Ready = 6, Spawned = 7, Round = 66;
        var d = new Dice(seed); var p = new MapPick { Seed = seed, V = new int[Items.Length], Num = new int[3] }; var v = p.V; var c = new Clocks(d, Clocks.Zone, Clocks.Fizz) { Laid = 5 };
        c.Last = () => { v[Fizz] = d.Mix(5).First(x => x == 2 || x == 3) - 2; p.Num[1] = 3 + d.Of(4); };
        // the wait before the first rocket is picked once, right at the load. It only starts when a teleporter sends you off, 2 s after you buy it, and a fixed minute comes first
        d.Skip(15); p.Num[2] = 2 + 60 + 30 + d.Of(210); d.Skip(38); var art = d.Mix(4); for (int i = 0; i < 4; i++) v[Paint + art[i]] = i;
        for (int f = Joined; f < Round; f++) {
            c.Run(f);
            if (f == Joined) {
                p.Num[0] = 5 + d.Of(2); d.Skip(1); c.Roll(1, f); d.Skip(10); v[Begin] = 3 - d.Mix(4)[0]; d.Skip(1); v[Who] = d.Mix(4)[0]; c.Roll(0, f);
                var way = d.Mix(6).ToList(); int at = way.FindIndex(x => x == 1 || x == 5); v[Box] = way[at] == 1 ? 0 : 1; p.Route = way.Skip(at).ToArray(); d.Skip(5);
            }
            if (f == Ready) d.Skip(5);
            if (f == Spawned) d.Skip(4);
        }
        // the round starts: the slide projector, the tram fuse in spawn, then the craftables
        c.Run(Round); d.Skip(7); v[Handle] = d.Of(2); v[Eagle] = d.Of(3); v[Tanks] = d.Of(3); v[Glass] = d.Of(3); return p;
    }
}
// ==== Gorod Krovi ====
// Read from the game's scripts and the map file by running the scripts. Nothing here is checked against real loads yet
public class GorodDef : MapDef {
    static readonly string[] Chests = { "the Department Store", "the Infirmary", "the Tank Factory", "the Supply Depot", "Dragon Command", "the Armory" }, Valve = { "Dragon Command", "Supply Depot", "Department Store", "Infirmary", "Tank Factory", "Armory" };
    const int Box = 2, Trial = 3, Fizz = 6, Eagle = 7, Truck = 8, Clamp = 9;
    static readonly int[][] Pipe = { new[] { 1, 2, 3 }, new[] { 0, 5, 4 }, new[] { 5, 3, 0 }, new[] { 2, 4, 0 }, new[] { 3, 1, 5 }, new[] { 1, 4, 2 } };   // where each valve sends the air in its three settings
    public GorodDef() {
        Name = "Gorod Krovi"; SpawnLabel = "Spawn spot, left to right as you load in"; Enough = 5;
        Steps = new[] { Who, Begin, Box }; StepNames = new[] { "who you are", "your spawn spot", "first box" };
        Rows = new[] { new[] { Trial, Trial + 1, Trial + 2, Box }, new[] { Fizz, Eagle, Truck, Clamp } }; View = new[] { -200f, 2850f, 5400f, 6600f };
        Labels = new[] { new object[] { "Spawn", 0f, -200f }, new object[] { "Department Store", 100f, 850f }, new object[] { "Infirmary", -1000f, 2900f }, new object[] { "Armory", 650f, 3000f }, new object[] { "Supply Depot", 1950f, 2900f }, new object[] { "Tank Factory", -2250f, 2600f }, new object[] { "Dragon Command", 0f, 5000f } };
        Empty = "Read your three challenges on your gravestone in spawn first. They tell the tool the most. Click them: they have more choices than there are keys.";
        // The spots are in the game's own order. Don't change it
        Items = new[] {
            It(1, "Character", "", null, "Tank Dempsey", "Nikolai Belinski", "Edward Richtofen", "Takeo Masaki"),
            It(1, "Spawn", "", null, "Far left", "Middle left", "Middle right", "Far right"),
            It(1, "First box", "Box", new[] { -383, 3097, 914, 2792 }, "Infirmary, top floor", "Armory"),
            It(1, "Challenge 1", "", null, "10 fire headshots", "3 dragon ride places", "Shoot off 5 arms", "Keep 3 pods green", "Break 5 masks", "Survive dragon fire"),
            It(1, "Challenge 2", "", null, "10 slide kills, claw trap", "30 shield kills", "40 eye beam kills", "Block dragon fire", "10 electric headshots", "8 with one bridge launch"),
            It(1, "Challenge 3", "", null, "Stay 4 rounds by Pack-a-Punch", "3 kills on 3 floor launchers", "100 with the Dragon Strike", "All arms off 6 drones", "Break 6 drone cameras"),
            It(2, "First Wunderfizz", "Wunderfizz", new[] { 576, 5540, -376, 2057, 1121, 2979 }, "Dragon Command", "Department Store, top floor", "Armory, bottom floor"),
            It(2, "Shield, Infirmary", "Shield", new[] { -453, 3398, -511, 2764, -1169, 3070 }, "Middle floor, Dragon Command side", "Bottom floor, by the wall", "Top floor, by the Tank Factory bridge"),
            It(2, "Shield, store side", "Shield", new[] { -189, 2202, -359, 3070, 188, 1658 }, "Alley, by the truck", "Operations Bunker, shelf", "Store, 2nd floor by Juggernog"),
            It(2, "Shield, Armory", "Shield", new[] { 1145, 3315, 1114, 3081, 166, 3509 }, "By the Supply Depot bridge", "Bottom floor, by the Wunderfizz", "Top floor, by the bridge switch"),
        };
    }
    public override string Rounds(MapResult r) { string a = Likely(r, 0), b = Likely(r, 1); return "Drones: " + a + "\nor " + b; }
    public override string More(MapResult r) {
        var p = r.L[0].Key; var e = p.Extra; var pulls = Enumerable.Range(0, 6).Where(k => e[2 + k] > 0).Select(k => Valve[k] + " " + (e[2 + k] == 1 ? "once" : "twice")).ToArray();
        return "Air valves: green light at " + Valve[e[0]] + ", canister at " + Valve[e[1]] + ". From the start setting, turn " + string.Join(", ", pulls) + ". Leave the others.\n\nThe box goes from " + string.Join(", then ", p.Route.Take(3).Select(i => Chests[i]).ToArray()) +
            ".\n\nThe first Wunderfizz moves after " + p.Num[2] + " drinks.\n\nNot checked in the game yet, least of all the lower list.";
    }
    // the air has to go through all six valves, from the green light to the stuck canister. Of the ways that work, take the one with the fewest turns
    static int[] Turns(int[] order, int[] set) {
        int[] best = null; int least = 99; var now = new int[6]; Action<int, int, int> go = null;
        go = (at, seen, sum) => { seen |= 1 << at; if (sum >= least) return; if (at == order[5]) { if (seen == 63) { least = sum; best = (int[])now.Clone(); } return; } for (int k = 0; k < 3; k++) { int to = Pipe[at][k]; if ((seen >> to & 1) != 0) continue; now[at] = (k - set[at] + 3) % 3; go(to, seen, sum + now[at]); now[at] = 0; } };
        go(order[0], 0, 0); return best;
    }
    static bool Solved(int[] order, int[] set) { int at = order[0], seen = 0, last = 0; for (int i = 0; i < 6; i++) { seen |= 1 << at; last = at; at = Pipe[at][set[at]]; } return seen == 63 && last == order[5]; }

    // The frames (20 a second after the load) come from the scripts: the valves are set 5, everyone connected 6, everyone spawned 7, the round starts 66
    public override MapPick Eval(uint seed) {
        const int Joined = 2, Valves = 5, Ready = 6, Spawned = 7, Round = 66;
        var d = new Dice(seed); var p = new MapPick { Seed = seed, V = new int[Items.Length], Num = new int[3], Extra = new int[8] }; var v = p.V; var c = new Clocks(d, Clocks.Zone, Clocks.Fizz) { Laid = 3 };
        c.Last = () => { v[Fizz] = d.Mix(3)[0]; p.Num[2] = 3 + d.Of(4); };
        d.Skip(25); var order = d.Mix(6); var set = new int[6];
        for (int f = Joined; f < Round; f++) {
            c.Run(f);
            if (f == Joined) {
                int raw = d.Raw(); p.Num[0] = 9 + (raw * 3 >> 15); p.Num[1] = 12 + (raw * 4 >> 15); c.Roll(1, f); d.Skip(10); v[Begin] = new[] { 3, 1, 0, 2 }[d.Mix(4)[0]]; d.Skip(1); v[Who] = d.Mix(4)[0]; c.Roll(0, f);
                var way = d.Mix(6).ToList(); int at = way.FindIndex(x => x == 1 || x == 5); v[Box] = way[at] == 1 ? 0 : 1; p.Route = way.Skip(at).ToArray(); d.Skip(5);
            }
            if (f == Valves) { do foreach (int k in order) set[k] = d.Of(3); while (Solved(order, set)); p.Extra[0] = order[0]; p.Extra[1] = order[5]; Turns(order, set).CopyTo(p.Extra, 2); }
            if (f == Ready) { d.Skip(5); v[Trial] = d.Last(6); v[Trial + 1] = d.Last(6); int t; do t = d.Last(6); while (t == 3); v[Trial + 2] = t > 3 ? t - 1 : t; d.Skip(5); }   // the fourth one of the third row needs two players
            if (f == Spawned) d.Skip(1);
        }
        c.Run(Round); d.Skip(1); v[Eagle] = d.Of(3); v[Truck] = d.Of(3); v[Clamp] = d.Of(3); return p;
    }
}
// ==== Revelations ====
// Read from the game's scripts and the map file by running the scripts, then corrected with a count of every roll in one real load.
// With that timing all 13 rows and both rounds are right in 3 marked restarts
public class GenesisDef : MapDef {
    // the 12 power-ups in the order the game adds them, null for the ones that never drop by chance
    static readonly string[] Drops = { null, null, "Carpenter", "Double Points", "Fire Sale", null, "Max Ammo", null, "Insta-Kill", "Nuke", "Death Machine", null };
    static readonly string[] Always = { "Nuke", "Insta-Kill", "Double Points", "Max Ammo" };
    const int Box = 2, Trial = 3, Rune = 6, Machine = 10, Drop = 11, Dolly = 13, Door = 14, Clamp = 15, Totem = 16, Gem = 18;
    public GenesisDef() {
        Name = "Revelations"; Log = "revelations_log.txt"; Start = 60; StartSd = 20; Settled = 8; SpawnLabel = "Spawn spot"; Enough = 5; Saved = 6;
        // the order you walk
        Steps = new[] { Begin, Who, Box, Clamp, Gem, Totem + 1 }; StepNames = new[] { "your spawn spot", "who you are", "first box", "where the dragon's jaw is", "where the Keeper gem is", "where the Keeper head is" };
        Rows = new[] { new[] { Box, Clamp, Gem, Totem + 1 }, new[] { Totem, Rune + 3 }, new[] { Rune, Rune + 1, Rune + 2 } };
        Heads = new[] { "MARK THESE, AFTER YOUR SPAWN SPOT AND CHARACTER", "WHAT YOU ARE LOOKING FOR", "MORE THE SEED DECIDES" }; Mid = 590;
        Show = new[] { Totem, Rune + 3 }; Odds = new[] { "First chaos round" }; OddsNum = new[] { 0 }; OddsRounds = new[] { new[] { 5, 6 } }; Combo = new[] { Totem, Rune + 3 }; ComboNames = new[] { "Keeper flag", "Shadow rune" }; ComboTitle = "Together"; ComboRound = "Chaos"; Tell = "mark the next thing you find"; View = new[] { 0f, 0f, 14000f, 18000f };
        Labels = new object[0][]; Empty = "";
        // The spots are in the game's own order. Don't change it. Tier 3: taken off the page, so old marks on them count for nothing
        Items = new[] {
            It(1, "Character", "", null, "Tank Dempsey", "Nikolai Belinski", "Edward Richtofen", "Takeo Masaki"),
            It(1, "Spawn", "", null, "Box", "Back left", "Back right", "Flowers"),
            It(1, "First box", "", null, "Origins, the lower spot", "Shangri-La, inside"),
            It(3, "Challenge 1", "", null, "5 flogger, 5 electric trap", "15 with a skull turret", "10 Fury headshots", "Pick up the shield", "Call the Protector", "Start an Engine"),
            It(3, "Challenge 2", "", null, "10 by a bent beam", "Stay 8 rounds at Nacht", "Kill 15 spiders", "10 spiders by shield", "10 flying off jump pads", "5 on each of 5 islands"),
            It(3, "Challenge 3", "", null, "5 off your island", "Panzer without a hit", "Margwa in 3 hits", "Fire, Shadow Margwa", "3 Margwas, Apothicon", "15 min, Apothicon"),
            It(1, "Electric rune", "", null, "By the trap switch", "Kitchen, KN-44", "Downstairs, HVK"),
            It(1, "Fire rune", "", null, "By Quick Revive", "By the gum machine", "Right jump pad"),
            It(1, "Light rune", "", null, "Mob, gum machine", "Origins-Mob door", "Ruins tunnel"),
            It(1, "Shadow rune", "", null, "Shangri-La", "By the MPD", "DE Deep"),
            It(3, "Wunderfizz", "", null, "Kino", "Trenches", "Origins ruins", "Verruckt"),
            It(3, "1st power-up", "", null, "Nuke", "Insta-Kill", "2x Points", "Max Ammo"), It(3, "2nd power-up", "", null, "Nuke", "Insta-Kill", "2x Points", "Max Ammo"),
            It(3, "Dolly, trenches", "", null, "By the gum machine", "End by Wunderfizz", "By the Pharo"),
            It(3, "Door, Verruckt", "", null, "Downstairs, HVK", "Upstairs, box spot", "By the kitchen"),
            It(1, "Shield jaw", "", null, "Spawn 1", "Spawn 3", "Spawn 2"),
            It(1, "Keeper flag", "", null, "Trenches, VMP", "Mob, Mule Kick", "Origins ruins"),
            It(1, "Keeper head", "", null, "By Wunderfizz", "By the trap", "By Speed Cola"),
            It(1, "Keeper gem", "", null, "Statues", "Kino", "MPD"),
        };
        Items[Gem].Order = Items[Clamp].Order = new[] { 0, 2, 1 };   // shown as Statues, MPD, Kino and as jaw spawn 1 (nearest the VMP), 2 (M1927), 3 (Kuda)
    }
    public override string Rounds(MapResult r) { return "Chaos: " + Likely(r, 0) + "\nMargwa: " + Likely(r, 1); }
    public override string More(MapResult r) { return ""; }

    // Frames are 20 a second. A counted load showed them: you spawn on frame 1, everyone is connected on 5 and four more rolls come then, the round starts 3 s later, the screen fades in 102 frames after that
    // Only the checker in the debug folder changes these two: a load that takes longer or shorter would change the later picks
    public int Ready = 5, Intro = 102;
    public override MapPick Eval(uint seed) {
        int Round = Ready + 60, Song = Round + 40, Fade = Round + Intro;
        var d = new Dice(seed); var p = new MapPick { Seed = seed, V = new int[Items.Length], Num = new int[3] }; var v = p.V;
        var c = new Clocks(d, Clocks.Zone, Clocks.Zone, Clocks.Fizz, Clocks.Tick, Clocks.Crystal, Clocks.Crystal, Clocks.Crystal, Clocks.Crystal, Clocks.Crystal, Clocks.Crystal, Clocks.Crystal, Clocks.Crystal, Clocks.Once, Clocks.Zone) { Laid = 4 };
        c.Last = () => { v[Machine] = d.Mix(4)[0]; p.Num[2] = 3 + d.Of(4); };
        d.Skip(650); p.Num[1] = 11 + d.Of(2); p.Num[0] = 5 + d.Of(2); d.Skip(1);   // 650 rolls shuffle the voice lines
        var once = d.Mix(12); p.Extra = d.Mix(12).Select(i => once[i]).Where(i => Drops[i] != null).ToArray(); var sure = p.Extra.Select(i => Array.IndexOf(Always, Drops[i])).Where(i => i >= 0).ToArray(); v[Drop] = sure[0]; v[Drop + 1] = sure[1];
        for (int i = 0; i < 4; i++) v[Rune + i] = d.Last(3);
        d.Skip(4); for (int k = 4; k < 12; k++) c.Roll(k, 1); d.Skip(11);   // the four skull turrets and the eight crystals come in on the first frame
        // eight spawn points in the map file's order, two for each spot. The game keeps the four of one set and gives you the first of those
        int[] set = { 2, 2, 1, 1, 1, 1, 2, 2 }, spot = { 2, 3, 0, 1, 2, 3, 0, 1 }; var way = d.Mix(8); int side = d.Of(100) > 50 ? 1 : 2; v[Begin] = spot[way.First(x => set[x] == side)];
        v[Who] = d.Mix(4)[0]; for (int i = 0; i < 3; i++) v[Trial + i] = d.Last(6); c.Roll(0, 1); c.Roll(1, 1);
        var box = d.Mix(10); int at = Array.FindIndex(box, x => x < 2); v[Box] = box[at]; p.Route = box.Skip(at).ToArray(); d.Skip(9); c.Roll(2, 1);   // only the first two of the ten can be the start
        for (int f = 2; f <= Fade; f++) {
            c.Run(f); if (f == 3) c.Roll(13, f);   // the third zone clock starts once the game sees you stand on an island
            if (f == Ready) d.Skip(12); else if (f == Song || f == Fade - 3) d.Skip(1);
            else if (f == Round) { d.Skip(1); for (int i = 0; i < 3; i++) v[Dolly + i] = d.Of(3); d.Skip(2); c.At(12, Round + 2); c.At(3, f + 1); }
        }
        p.Rolls = d.Count; for (int i = 0; i < 3; i++) v[Totem + i] = d.Last(3); return p;
    }
}
public class MapView : Panel, IDrawn { new int Width { get { return (int)Math.Round(base.Width / Look.K); } } new int Height { get { return (int)Math.Round(base.Height / Look.K); } }
    readonly MapDef D; public MapResult R; public MapRun S; public MapView(MapDef d) { D = d; DoubleBuffered = true; BackColor = Pal.Bg; }
    float K { get { return Math.Min(Width / D.View[2], Height / D.View[3]); } } PointF W(float x, float y) { return new PointF(Width / 2f + (x - D.View[0]) * K, Height / 2f - (y - D.View[1]) * K); }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.ScaleTransform(Look.K, Look.K); g.SmoothingMode = SmoothingMode.AntiAlias; var taken = new List<RectangleF>();
        using (var small = new Font("Segoe UI", 7.5f)) using (var ring = new Pen(Pal.Line, 1.5f)) {
            foreach (var a in D.Labels) { var z = Look.MeasureText(g, (string)a[0], small, Size.Empty, TextFormatFlags.NoPadding); var p = W((float)a[1], (float)a[2]); var q = new Rectangle((int)Math.Max(2, p.X - z.Width / 2f), (int)(p.Y - z.Height / 2f), z.Width, z.Height); Look.DrawText(g, (string)a[0], small, q.Location, Pal.Dim, TextFormatFlags.NoPadding); taken.Add(q); }
            var dots = new List<Tuple<PointF, string, Color>>();
            for (int i = 0; i < D.Items.Length; i++) { var t = D.Items[i]; if (t.XY == null && t.At == null) continue; int sure = S == null ? -1 : MapForm.Only(S.Open[i]), best = -1; if (sure < 0 && R != null && R.L.Count > 0) { best = Enumerable.Range(0, t.N).OrderByDescending(v => R.P(i, v)).First(); if (R.P(i, best) < 0.6) best = -1; }
                if (t.At != null) { var q = W(t.At[0], t.At[1]); if (sure < 0 && best < 0) g.DrawEllipse(ring, q.X - 2.5f, q.Y - 2.5f, 5, 5); else dots.Add(Tuple.Create(q, t.Spots[sure >= 0 ? sure : best], sure >= 0 ? Pal.On : t.Tier == 2 ? orange : Color.FromArgb(94, 200, 150))); continue; }
                for (int v = 0; v < t.N; v++) { var p = W(t.XY[2 * v], t.XY[2 * v + 1]); if (v == sure || v == best) dots.Add(Tuple.Create(p, t.Short, v == sure ? Pal.On : t.Tier == 2 ? orange : Color.FromArgb(94, 200, 150))); else g.DrawEllipse(ring, p.X - 2.5f, p.Y - 2.5f, 5, 5); } }
            if (R != null && R.Hit && D.ExtraXY != null && R.L[0].Key.Extra != null) foreach (int k in R.L[0].Key.Extra) dots.Add(Tuple.Create(W(D.ExtraXY[2 * k], D.ExtraXY[2 * k + 1]), D.ExtraShort, orange));
            foreach (var d in dots) { using (var b = new SolidBrush(d.Item3)) g.FillEllipse(b, d.Item1.X - 4, d.Item1.Y - 4, 8, 8); taken.Add(new RectangleF(d.Item1.X - 4, d.Item1.Y - 4, 8, 8)); }
            foreach (var d in dots) { var z = Look.MeasureText(g, d.Item2, small, Size.Empty, TextFormatFlags.NoPadding); float x = d.Item1.X, y = d.Item1.Y, h = z.Height, w = z.Width;
                foreach (var o in new[] { new PointF(6, -h / 2), new PointF(-6 - w, -h / 2), new PointF(-w / 2, 5), new PointF(-w / 2, -5 - h), new PointF(5, 3), new PointF(5, -3 - h), new PointF(-5 - w, 3), new PointF(-5 - w, -3 - h), new PointF(8, 13), new PointF(-8 - w, 13), new PointF(8, -13 - h), new PointF(-8 - w, -13 - h) }) { var at = new RectangleF(x + o.X, y + o.Y, w, h); if (at.X < 0 || at.Right > Width || at.Y < 0 || at.Bottom > Height || taken.Any(q => q.IntersectsWith(at))) continue; taken.Add(at); Look.DrawText(g, d.Item2, small, new Point((int)at.X, (int)at.Y), Pal.Tx, TextFormatFlags.NoPadding); break; } }
        }
    }
    static readonly Color orange = Color.FromArgb(240, 160, 70);
}
// the odds of the first special rounds, and every code or set of challenges that is still possible
public class OddsView : Panel, IDrawn { new int Width { get { return (int)Math.Round(base.Width / Look.K); } } new int Height { get { return (int)Math.Round(base.Height / Look.K); } }
    readonly MapDef D; public MapResult R; public OddsView(MapDef d) { D = d; DoubleBuffered = true; BackColor = Pal.Card; }
    static string Min(int s) { return s / 60 + ":" + (s % 60).ToString("00"); }
    // the fire comes 20 s after the alarm
    int Rocket(Graphics g, int y, bool some, Font small, Font name, Font big) {
        var mid = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding; Look.DrawText(g, "First rocket, after you buy your first teleport", name, new Point(0, y), Pal.Tx, TextFormatFlags.NoPadding); y += 20;
        if (!some) { Look.DrawText(g, "The time shows up here once you mark something.", small, new Rectangle(0, y + 8, Width, 40), Pal.Dim, TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter); return y + 48; }
        int last = 60, col = (Width - last) / 2; string[] heads = { "Alarm", "Fire", "Odds" }; for (int i = 0; i < 3; i++) Look.DrawText(g, heads[i], small, new Rectangle(col * i, y, i < 2 ? col : last, 18), Pal.Dim, mid); y += 20;
        var all = R.L.GroupBy(x => x.Key.Num[D.Clock]).Select(x => new KeyValuePair<int, double>(x.Key, x.Sum(z => z.Value))).OrderByDescending(x => x.Value).ToArray(); int show = all.Length <= 9 ? all.Length : 8;
        for (int i = 0; i < show; i++) { using (var b = new SolidBrush(all.Length == 1 ? R.Hit ? Pal.Good : Pal.Warn : i % 2 == 0 ? Pal.Btn : Pal.Bg)) g.FillRectangle(b, 0, y, Width, 35); string[] t = { Min(all[i].Key), Min(all[i].Key + 20), Helper.Pc(all[i].Value) }; for (int k = 0; k < 3; k++) Look.DrawText(g, t[k], k < 2 ? big : name, new Rectangle(col * k, y, k < 2 ? col : last, 35), Pal.Tx, mid); y += 36; }
        if (show < all.Length) { Look.DrawText(g, "and " + (all.Length - show) + " more, " + Helper.Pc(all.Skip(show).Sum(x => x.Value)) + " together", small, new Rectangle(0, y, Width, 27), Pal.Dim, mid); y += 28; }
        Look.DrawText(g, "Minutes and seconds from the moment you pay for it. The alarm starts early if a power-up drops after the first 1:02. Later rockets can't be predicted.", small, new Rectangle(0, y + 6, Width, 70), Pal.Dim, TextFormatFlags.WordBreak); return y + 76;
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics; g.ScaleTransform(Look.K, Look.K); bool some = R != null && R.L.Count > 0, words = D.Combo != null; var mid = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding; int y = 0;
        using (var small = new Font("Segoe UI", 8.5f)) using (var name = new Font("Segoe UI", 9.5f, FontStyle.Bold)) using (var big = new Font("Segoe UI", 11.5f, FontStyle.Bold)) using (var tiny = new Font("Segoe UI", 7.5f)) {
            foreach (int id in D.Show) {
                var t = D.Items[id]; Look.DrawText(g, t.Name, name, new Point(0, y), Pal.Tx, TextFormatFlags.NoPadding); int step = (Width + 4) / t.N;
                for (int v = 0; v < t.N; v++) { double p = some ? R.P(id, v) : 0; var box = new Rectangle(step * v, y + 20, step - 4, 50); using (var b = new SolidBrush(Pal.Btn)) g.FillRectangle(b, box); if (some && p > 0) using (var b = new SolidBrush(p > 0.5 ? Pal.Good : Pal.Warn)) g.FillRectangle(b, box.X, box.Y, (int)Math.Round(box.Width * p), box.Height); var ink = some && p <= 0 ? Pal.Dim : Pal.Tx; Look.DrawText(g, t.Spots[v], small, new Rectangle(box.X, box.Y + 4, box.Width, 18), ink, mid); if (some) Look.DrawText(g, p <= 0 ? "0%" : Helper.Pc(p), big, new Rectangle(box.X, box.Y + 22, box.Width, 24), ink, mid); }
                y += 82;
            }
            for (int k = 0; k < D.Odds.Length; k++) {
                Look.DrawText(g, D.Odds[k], name, new Point(0, y), Pal.Tx, TextFormatFlags.NoPadding); int parts = D.OddsRounds[k].Length, step = (Width + 4) / parts;
                for (int q = 0; q < parts; q++) { int round = D.OddsRounds[k][q], num = D.OddsNum[k]; double p = some ? R.L.Where(x => x.Key.Num[num] == round).Sum(x => x.Value) : 0; var box = new Rectangle(step * q, y + 20, step - 4, 36); using (var b = new SolidBrush(Pal.Btn)) g.FillRectangle(b, box); if (some && p > 0) using (var b = new SolidBrush(p > 0.5 ? Pal.Good : Pal.Warn)) g.FillRectangle(b, box.X, box.Y, (int)Math.Round(box.Width * p), box.Height); Look.DrawText(g, "Round " + round + (some ? ":  " + (p <= 0 ? "0%" : Helper.Pc(p)) : ""), big, box, some && p <= 0 ? Pal.Dim : Pal.Tx, mid); }
                y += 68;
            }
            if (D.Clock >= 0) y = Rocket(g, y, some, small, name, big);
            if (!words && D.Codes < 0) return;
            y += 6; Look.DrawText(g, words ? D.ComboTitle : "Possible sword codes", name, new Point(0, y), Pal.Tx, TextFormatFlags.NoPadding); y += 22; string[] heads = words ? D.ComboNames : new[] { "Canals", "Footlight", "Waterfront" };
            var item0 = D.Combo; int last = words ? 50 : 77, side = words ? 66 : 0, cols = words ? item0.Length : 3, col = (Width - last - side) / cols, high = words ? 36 : 28, foot = words ? 6 : 50; var item = words ? D.Combo : new[] { D.Codes, D.Codes + 1, D.Codes + 2 };
            for (int i = 0; i <= cols; i++) Look.DrawText(g, i < cols ? heads[i] : "Odds", small, new Rectangle(i < cols ? col * i : col * cols + side, y, i < cols ? col - 1 : last, 18), Pal.Dim, mid); if (words) Look.DrawText(g, D.ComboRound, small, new Rectangle(col * cols, y, side, 18), Pal.Dim, mid); y += 20; if (!some) { Look.DrawText(g, "They show up here once you mark something.", small, new Rectangle(0, y + 8, Width, 40), Pal.Dim, TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter); return; }
            Func<MapPick, int> code = x => item.Take(cols).Aggregate(0, (a, q) => a * 9 + x.V[q]); var all = R.L.GroupBy(x => code(x.Key)).Select(x => new KeyValuePair<int, double>(x.Key, x.Sum(z => z.Value))).OrderByDescending(x => x.Value).ToArray(); int fits = (Height - y - foot) / high, show = all.Length <= fits ? all.Length : fits - 1;
            for (int i = 0; i < show; i++) {
                int c = all[i].Key; using (var b = new SolidBrush(R.Hit ? Pal.Good : i % 2 == 0 ? Pal.Btn : Pal.Bg)) g.FillRectangle(b, 0, y, Width, high - 1); var v = cols == 2 ? new[] { c / 9, c % 9 } : new[] { c / 81, c / 9 % 9, c % 9 };
                for (int k = 0; k < cols; k++) if (!words) Look.DrawText(g, "" + (v[k] + 1), big, new Rectangle(col * k, y, col - 1, high - 1), Pal.Tx, mid); else { string t = D.Items[item[k]].Spots[v[k]]; int h = Look.MeasureText(g, t, small, new Size(col - 8, 100), TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height; Look.DrawText(g, t, small, new Rectangle(col * k + 4, y + Math.Max(0, (high - 1 - h) / 2), col - 8, high), Pal.Tx, TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding); }
                Look.DrawText(g, Helper.Pc(all[i].Value), name, new Rectangle(col * cols + side, y, last, high - 1), Pal.Tx, mid);
                if (words) {   // the first special round of the seeds that give this set
                    var by = R.L.Where(x => code(x.Key) == c).GroupBy(x => x.Key.Num[D.OddsNum[0]]).OrderByDescending(x => x.Sum(z => z.Value)).ToArray(); if (by.Length == 1) Look.DrawText(g, "Round " + by[0].Key, name, new Rectangle(col * cols, y, side, high - 1), Pal.Tx, mid);
                    else for (int k = 0; k < by.Length; k++) Look.DrawText(g, "R" + by[k].Key + ": " + Helper.Pc(by[k].Sum(z => z.Value) / all[i].Value), tiny, new Rectangle(col * cols, y + (high - 1) * k / by.Length, side, (high - 1) / by.Length), Pal.Tx, mid);
                }
                y += high;
            }
            if (show < all.Length) Look.DrawText(g, "and " + (all.Length - show) + " more, " + Helper.Pc(all.Skip(show).Sum(x => x.Value)) + " together", small, new Rectangle(0, y, Width, 27), Pal.Dim, mid);
            if (!words) Look.DrawText(g, "Count the 9 symbols around the sword wall from bottom left, over the top, to bottom right.", small, new Rectangle(0, Height - 36, Width, 36), Pal.Dim, TextFormatFlags.WordBreak);
        }
    }
}
public class MapForm : ToolForm {
    [DllImport("winmm.dll")] static extern uint timeGetTime(); [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint p); 
    static readonly Color orange = Color.FromArgb(240, 160, 70); public static int Only(int open) { for (int i = 0; i < 9; i++) if (open == 1 << i) return i; return -1; }
    readonly MapDef D;
    readonly string file, other; KeyPick[] mark { get { return keys.Mark; } } KeyPick pick { get { return keys.Restart; } } 
    volatile bool stop; bool loading, started; int restarts, workNo; List<MapRun> games = new List<MapRun>(); MapRun now; MapDef.Model model = new MapDef.Model(); MapResult res; readonly object gate = new object();
    Label lRestart, lHint, lVerdict, lSeed, lLearn, lRounds, lMore; Tog tBack, tClear, tForget, top; MapView map; OddsView odds; readonly List<Spot> spots = new List<Spot>(); Spot[] signs; double asked = -1e9;
    Label L(Control p, string t, int x, int y, int w, int h, float sz, Color c, bool bold = false) { var l = new Label { Text = t, ForeColor = c, Font = new Font("Segoe UI", sz, bold ? FontStyle.Bold : FontStyle.Regular), AutoSize = false, UseMnemonic = false }; l.SetBounds(x, y, w, h); p.Controls.Add(l); return l; }
    Tog T(Control p, string t, int x, int y, int w, int h, Action a) { var b = new Tog(t, x, y, w, h); b.Click += delegate { a(); }; p.Controls.Add(b); return b; }
    Panel Card(int x, int w, string t, int head) { var p = new Panel { BackColor = Pal.Card }; p.SetBounds(x, 12, w, 676); Controls.Add(p); L(p, t, 14, 10, head, 24, 11.5f, Pal.Tx, true); return p; }
    void Mark(Control p, int id, int v, int x, int y, int w, int h) { var s = new Spot { Id = id, V = v, Text = D.Items[id].Spots[v] }; s.SetBounds(x, y, w, h); if (w < 40) s.Bare = true; s.Soft = D.Items[id].Tier == 2; s.Slim = D.Items[id].N > 4; if (s.Slim && w >= 40) s.Wrap = true; if (D.Items[id].Art != null) s.Art = D.Items[id].Art[v]; p.Controls.Add(s); spots.Add(s); s.MouseDown += (o, e) => Click2(s, e.Button == MouseButtons.Right); }
    public MapForm(MapDef def, string data, string originsData) {
        D = def; steps = D.Steps; file = data; other = originsData; BackColor = Pal.Bg; ForeColor = Pal.Tx; Font = new Font("Segoe UI", 9f); AutoScaleMode = AutoScaleMode.None; Text = "BO3 RNG Tool - " + D.Name; ClientSize = new Size(1296, 746); Helper.KeepClock(); timeBeginPeriod(1);
        var a = Card(12, 266, "1.  Restart", 120); L(a, "Restart key", 14, 46, 76, 20, 9, Pal.Dim); keys = new KeySet(this, a, Save, ShowAll);
        lRestart = L(a, "", 14, 76, 240, 24, 11, Pal.Tx, true); lHint = L(a, "", 14, 100, 240, 50, 8.5f, Pal.Dim); tBack = T(a, "Not a restart", 14, 152, 117, 24, Back); tClear = T(a, "Clear marks", 135, 152, 117, 24, delegate { if (now == null) return; now = Start(now.Press); Fresh(); Changed(); });
        int up = D.Steps[0] == MapDef.Begin ? 80 : 0;   // the spawn spots go on top if they are marked first
        var one = L(a, "Who are you?", 14, 182 + up, 110, 18, 9, Pal.Dim); same = Helper.SameBox(a, D.Items[MapDef.Who].Spots); same.Top += up; same.DropDownClosed += delegate { try { BeginInvoke((Action)(() => ActiveControl = null)); } catch { } }; same.SelectedIndexChanged += delegate { always = same.SelectedIndex - 1; if (loading) return; if (now != null && always >= 0 && now.Open[MapDef.Who] == 15) now.Open[MapDef.Who] = 1 << always; Changed(); }; var two = L(a, D.SpawnLabel, 14, 262 - up, 240, 18, 8.5f, Pal.Dim); for (int i = 0; i < 4; i++) { Mark(a, MapDef.Who, i, 14 + 121 * (i % 2), 200 + up + 30 * (i / 2), 117, 27); if (i < D.Items[MapDef.Begin].N) Mark(a, MapDef.Begin, i, 14 + 121 * (i % 2), 280 - up + 30 * (i / 2), 117, 27); }
        Take(0, MapDef.Who, 182 + up, 80, new Control[] { one, same }.Concat(spots.Where(s => s.Id == MapDef.Who)).ToArray()); Take(0, MapDef.Begin, 262 - up, 80, new Control[] { two }.Concat(spots.Where(s => s.Id == MapDef.Begin)).ToArray());
        lVerdict = L(a, "", 14, 350, 238, 42, 13, Pal.Tx, true); lVerdict.TextAlign = ContentAlignment.MiddleCenter; lSeed = L(a, "", 14, 397, 238, 96, 8.5f, Pal.Dim); L(a, "Restart delay", 14, 498, 96, 20, 9.5f, Pal.Tx, true); L(a, "Give or take", 111, 499, 74, 18, 8.75f, Pal.Dim); giveBox = Helper.GiveBox(a, 494); giveBox.DropDownClosed += delegate { try { BeginInvoke((Action)(() => ActiveControl = null)); } catch { } }; giveBox.SelectedIndexChanged += delegate { give = Helper.Gives[giveBox.SelectedIndex]; if (loading) return; Save(); Work(); }; lLearn = L(a, "", 14, 518, 238, 62, 8.75f, Pal.Tx);
        T(a, "Change order", 142, 580, 110, 21, delegate { using (var f = new OrderBox(D.Name, D.Steps, steps, StepName, x => { steps = x; Follow(); Save(); ShowAll(); }, FirstRows)) { f.TopMost = TopMost; f.ShowDialog(this); } }).Font = new Font("Segoe UI", 8.25f);
        tForget = T(a, "Forget all games", 14, 640, 128, 24, Forget); top = T(a, "Stay on top", 148, 640, 104, 24, delegate { top.Set(!top.Sel); TopMost = top.Sel; });
        var b = Card(290, D.Mid, "2.  Where is everything?", 210); var w = L(b, "Click: it's here.   Right-click: it's not here.", D.Mid - 422, 14, 410, 20, 8.75f, Pal.Dim); w.TextAlign = ContentAlignment.TopRight;
        bool brief = D.Odds != null; int tall = brief ? 54 : 31; if (D.Heads == null) L(b, "MARK THESE. THEY FIND THE SEED", 14, 40, 400, 16, 8, orange, true); int y = brief ? 64 : 58;
        if (D.Heads != null) { y = 44; for (int k = 0; k < D.Heads.Length; k++) { L(b, D.Heads[k], 14, y, D.Mid - 28, 16, 8, orange, true); y += 20; foreach (int id in D.Rows[k]) { int h = id == D.ArtRow ? 118 : D.Tall != null ? D.Tall[k] : 44; Row(b, id, y, h, D.Tall != null ? 3 : 5, k + 1); y += h + (D.Tall != null ? 3 : 5); } y += D.Tall != null ? 7 : 14; }
            if (D.SignSpots != null) { L(b, D.SignHead, 14, y, D.Mid - 28, 16, 8, orange, true); y += 20; L(b, D.SignName, 14, y + 51, 98, 18, 8.75f, Pal.Tx); int n = D.SignSpots.Length, step = (D.Mid - 122) / n; signs = new Spot[n]; for (int i = 0; i < n; i++) { signs[i] = new Spot { Cursor = Cursors.Default }; signs[i].SetBounds(113 + step * i, y, step - 3, 118); b.Controls.Add(signs[i]); } } }
        else { foreach (int id in D.Rows[0]) { Row(b, id, y, tall, brief ? 6 : 3, 1); y += tall + (brief ? 6 : 3); }
        if (D.Codes >= 0) { if (brief) y += 12; L(b, "Sword code", 14, y + (brief ? 28 : 17), 95, 18, 8.75f, Pal.Tx); for (int i = 0; i < 3; i++) { L(b, D.CodeNames[i], 110 + 177 * i, y, 170, 14, 7.5f, Pal.Dim); for (int v = 0; v < 9; v++) Mark(b, D.Codes + i, v, 110 + 177 * i + 19 * v, y + (brief ? 18 : 15), 18, brief ? 38 : 22); } y += 46; } else y += 8;
        if (D.Rows[1].Length > 0) L(b, "NOT CHECKED IN THE GAME YET. FROM THE SCRIPTS ONLY, SO MARK WHAT YOU REALLY FIND", 14, y, 620, 16, 8, orange, true); y += 18; foreach (int id in D.Rows[1]) { Row(b, id, y, 31, 3, 2); y += 34; } }
        int side = 982 - D.Mid; var c = Card(302 + D.Mid, side, "3.  Best guesses", 180); Helper.MapButton(c, this, Array.IndexOf(Maps.Names, D.Name)); map = new MapView(D); map.SetBounds(12, 98, 308, 376); c.Controls.Add(map); lRounds = L(c, "", 12, 40, 308, 50, 10.5f, Pal.Tx, true); lRounds.TextAlign = ContentAlignment.MiddleCenter; lRounds.BackColor = Pal.Btn; lMore = L(c, "", 14, 482, 304, 190, 9, Pal.Tx); odds = new OddsView(D); odds.SetBounds(12, 44, side - 24, 620 - D.Foot); if (D.Foot > 0) lMore.SetBounds(14, 668 - D.Foot, side - 26, D.Foot); c.Controls.Add(odds); odds.Visible = brief; map.Visible = lRounds.Visible = !brief; lMore.Visible = !brief || D.Foot > 0;
        spawnSpots = D.Items[MapDef.Begin].Spots; groups = firstGroups = D.Groups ?? Single(); named.Add(new NameSet(D.Groups == null ? MapDef.Begin : 101, "Spawn spot", spawnSpots));
        foreach (int id in D.Rows.SelectMany(x => x)) if (D.Items[id].Art == null) named.Add(new NameSet(id, D.Items[id].Name, D.Items[id].Spots)); if (D.SignSpots != null) named.Add(new NameSet(100, "Other skull pedestals", D.SignSpots));
        gone = D.Gone; instead = D.Instead; Finish(data); Load2(); ShowAll(); FormClosing += delegate { stop = true; Save(); }; Shown += delegate { ActiveControl = null; }; HandleCreated += delegate { if (started) return; started = true; new Thread(Watch) { IsBackground = true, Priority = ThreadPriority.AboveNormal }.Start(); Work(); };
    }
    void Row(Control b, int id, int y, int h, int gap, int group) { var t = D.Items[id]; int n0 = b.Controls.Count; L(b, t.Name, 14, y + (h - 15) / 2, 98, 18, t.Name.Length > 17 ? 7.5f : 8.75f, Pal.Tx); int w = (D.Mid - 122) / Math.Max(D.Heads == null ? 3 : 2, t.N); for (int v = 0; v < t.N; v++) Mark(b, id, v, 113 + w * t.Place(v), y, w - 3, h); Take(group, id, y, h + gap, Since(b, n0)); }
    // the character you restart for, as on Origins
    int give; ComboBox giveBox; int always = -1; ComboBox same; MapRun Start(uint press) { var r = new MapRun(D, press); if (always >= 0) r.Open[MapDef.Who] = 1 << always; return r; }
    bool Worth(MapRun s) { if (always < 0 || s.Open[MapDef.Who] != 1 << always) return s.Any; return Enumerable.Range(1, s.Open.Length - 1).Any(i => s.Open[i] != D.Items[i].Full); }
    void Click2(Spot s, bool no) { if (now == null) return; int full = D.Items[s.Id].Full, bit = 1 << s.V, was = now.Open[s.Id], v = s.Id == MapDef.Begin ? Hit(was, s.V, no) : no ? was ^ bit : was == bit ? full : bit; if (v == 0) v = full; now.Open[s.Id] = v; Changed(); }
    void Changed() { Save(); Work(); ShowAll(); } void Fresh() { Restep(); before.Clear(); }
    protected override bool Live { get { return now != null; } } protected override bool Preset(int id) { return id == MapDef.Who && always >= 0 && now.Open[id] == 1 << always; } protected override int CountOf(int id) { return id == MapDef.Begin ? groups.Count : D.Items[id].N; } protected override Control[] GroupButtons { get { return spots.Where(s => s.Id == MapDef.Begin).Cast<Control>().ToArray(); } } protected override int SpawnId { get { return MapDef.Begin; } }
    protected override int PlaceOf(int id) { if (id == MapDef.Begin) return GroupOf(now.Open[id]); int v = Only(now.Open[id]); return v < 0 ? -1 : D.Items[id].Place(v); }
    protected override int Implied(int id) {
        if (now == null || D.Trio == null || !D.Trio.Contains(id) || now.Open[id] != D.Items[id].Full) return -1; int left = D.Items[id].Full; foreach (int i in D.Trio) if (i != id) { if (Only(now.Open[i]) < 0 || (left & now.Open[i]) == 0) return -1; left &= ~now.Open[i]; } return Only(left);
    }
    protected override void Reordered() { Save(); ShowAll(); } protected override void Skip(int id) { skipped.Add(id); done.Remove(id); done.Add(id); before[id] = now.Open[id]; Changed(); }
    protected override string StepName(int id) { return D.StepNames[Array.IndexOf(D.Steps, id)]; }
    public override void Choose(int o) { int s = Next(); if (s < 0) return; int id = steps[s], old = now.Open[id]; if (o < CountOf(id)) now.Open[id] = id == MapDef.Begin ? SetOf(o) : 1 << D.Items[id].Spot(o); else if (o == 3) skipped.Add(id); else return; done.Remove(id); done.Add(id); before[id] = old; Changed(); } readonly Dictionary<int, int> before = new Dictionary<int, int>();
    public override void Undo() { if (now == null || done.Count == 0) return; int id = done[done.Count - 1]; done.RemoveAt(done.Count - 1); skipped.Remove(id); int old; now.Open[id] = before.TryGetValue(id, out old) ? old : D.Items[id].Full; before.Remove(id); Changed(); }
    void Back() { if (now == null) return; Fresh(); restarts = Math.Max(0, restarts - 1); now = games.Count > 0 ? games[games.Count - 1] : null; if (now != null) games.RemoveAt(games.Count - 1); Changed(); }
    void Forget() { if (Uptime.Now() - asked > 5000) { asked = Uptime.Now(); tForget.Text = "Sure? Click again"; tForget.BackColor = Pal.Bad; return; } asked = -1e9; games.Clear(); if (now != null) now = Start(now.Press); Fresh(); tForget.Text = "Forget all games"; tForget.Set(false); Changed(); }

    // its own small file. The first time it takes the restart key and the marking keys you use for Origins
    void Load2() {
        bool grown = false; loading = true; try { string f = File.Exists(file) ? file : other; if (File.Exists(f)) foreach (var l in File.ReadAllLines(f)) { if (keys.Read(l) || f == file && OwnLine(l)) { } else if (f == file && l.StartsWith("always ")) { int i; if (int.TryParse(l.Substring(7), out i) && i >= 0 && i < 4) same.SelectedIndex = i + 1; } else if (f == file && l.StartsWith("give ")) giveBox.SelectedIndex = Helper.GiveAt(l); else if (f == file && l.StartsWith("order ")) { steps = OrderBox.Read(l, D.Steps, D.Gone, D.Instead) ?? steps; grown = l.Split(',').Length < D.Steps.Length; } else if (f == file) { var g = MapRun.Parse(D, l); if (g != null && g.Any) games.Add(g); } } } catch { } if (grown) Merge(); Settle(); keys.Settle(); loading = false;
    }
    // one line per load and change: restart time, average delay, spread, your give or take, the first range, the marks, and the likeliest seed
    string noted = ""; void Log(bool some) {
        var n = CultureInfo.InvariantCulture; string l = now.ToString().Substring(D.Tag.Length + 1) + " " + model.Delay.ToString("0.00", n) + " " + model.Spread.ToString("0.00", n) + " " + give + " " + model.Lo + " " + model.Hi + " " + (some ? res.L.Count + " " + res.L[0].Key.Seed + " " + res.L[0].Value.ToString("0.000", n) : "0 0 0"); if (l == noted) return; noted = l;
        try { string f = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(file)), D.Log); if (File.Exists(f) && new FileInfo(f).Length > 400000) { var all = File.ReadAllLines(f); File.WriteAllLines(f, all.Skip(all.Length / 2).ToArray()); } File.AppendAllText(f, l + "\r\n"); } catch { }
    }
    void Save() {
        if (loading) return; try { var l = new List<string>(keys.Lines) { "always " + always, OrderBox.Write(steps), "give " + give }; l.AddRange(OwnLines); l.AddRange(games.Concat(now != null && Worth(now) ? new[] { now } : new MapRun[0]).Select(x => x.ToString())); File.WriteAllLines(file + ".new", l.ToArray()); if (File.Exists(file)) File.Delete(file); File.Move(file + ".new", file); } catch { lHint.Text = "Couldn't save. Put the tool in a folder it can write to, such as Documents."; }
    }

    // catching the restart and the marking keys. It only asks Windows whether a key is down
    void Send(Action a) { try { BeginInvoke(a); } catch { } }
    void Watch() {
        bool was = true, esc = true, undone = false; int count = -1; uint since = 0; KeyPick last = null; var held = new uint[4]; var down = new[] { true, true, true, true };   // count: presses since Esc, -1 = not in the pause menu
        var own = new KeyPick[4];
        while (!stop) {
            // a key that was just set doesn't count until it is pressed again
            if (keys.Poll(Send)) { was = esc = undone = true; count = -1; for (int i = 0; i < 4; i++) down[i] = true; Thread.Sleep(1); continue; }
            var k = pick; if (k != last) { last = k; was = true; count = -1; } bool d = KeySet.Down(k.Vk), e = k.After > 0 && KeySet.Down(27); uint t = timeGetTime(); if (e && !esc) { count = count >= 0 && unchecked(t - since) < 20000 ? -1 : 0; since = t; }
            if (d && !was) { bool hit = k.After == 0; if (!hit && count >= 0) { if (unchecked(t - since) > 20000) count = -1; else if (++count == k.After) { hit = true; count = -1; } } if (hit) Send(() => Pressed(t)); }
            for (int i = 0; i < 4; i++) { var y = mark[i]; if (y != own[i]) { own[i] = y; down[i] = true; if (i == 3) undone = true; } bool h = KeySet.Down(y.Vk); int q = i; if (keys.Three) { if (h && !down[i] && i < 3) Send(() => Walk(q)); down[i] = h; undone = true; continue; } if (h && !down[i]) { held[i] = t; undone = false; if (i < 3) Send(() => Choose(q)); } else if (i == 3 && h && !undone && unchecked(t - held[3]) >= 500) { undone = true; Send(Undo); } else if (i == 3 && !h && down[3] && !undone) Send(() => Choose(3)); down[i] = h; }
            was = d; esc = e; Thread.Sleep(1);
        }
    }
    public void Pressed(uint t) { Fresh(); if (now != null && Worth(now)) { games.Add(now); if (games.Count > 40) games.RemoveAt(0); } now = Start(t); restarts++; Changed(); }
    void Work() {
        int no = ++workNo, gv = give; if (!started) return; var past = games.Select(x => MapRun.Parse(D, x.ToString())).ToList(); var s = now == null ? null : MapRun.Parse(D, now.ToString()); res = null;
        ThreadPool.QueueUserWorkItem(delegate { MapDef.Model m; MapResult r = null; try { lock (gate) { if (no != workNo) return; m = D.Learn(past); m.Give = gv; if (s != null && s.Marks(0, 1) > 0) r = D.Search(m, s); } } catch { return; } Send(() => { if (no != workNo) return; model = m; res = r; ShowAll(); }); });
    }
    public override void ShowAll() {
        int next = keys.Ready ? Next() : -1; bool some = res != null && res.L.Count > 0, hit = some && res.Hit; tBack.Enabled = tClear.Enabled = now != null;
        foreach (var s in spots) { if (s.Id == MapDef.Begin) { if (s.V >= groups.Count) continue; int set = now == null ? AllSpots : now.Open[s.Id], mine = SetOf(s.V); s.Mark = set == AllSpots ? 0 : (set & ~mine) == 0 ? 1 : (set & mine) == 0 ? -1 : 0; s.Known = some; s.P = some ? GroupP(s.V, i => res.P(s.Id, i)) : 0; s.Pick = hit && s.P > 0.5; s.Here = Here(s.Id, s.V); s.Text = (next >= 0 && !keys.Three && steps[next] == s.Id ? KeyNames.Hint(mark[s.V]) : "") + GroupName(s.V); s.Invalidate(); continue; } s.Soft = D.Items[s.Id].Tier == 2; int o = now == null ? D.Items[s.Id].Full : now.Open[s.Id]; bool full = o == D.Items[s.Id].Full; s.Mark = full ? 0 : Only(o) == s.V ? 1 : Only(o) >= 0 || (o >> s.V & 1) == 0 ? -1 : 0; int own = full ? Implied(s.Id) : -1; s.Auto = own == s.V; if (own >= 0) s.Mark = s.Auto ? 1 : -1; s.Known = some; s.P = some ? res.P(s.Id, s.V) : 0; s.Pick = hit && s.P > 0.5; if (!s.Bare) { string hint = next < 0 || keys.Three || steps[next] != s.Id ? "" : KeyNames.Hint(mark[D.Items[s.Id].Place(s.V)]); s.Text = s.Art != null ? hint.TrimEnd(':', ' ') : hint + D.Items[s.Id].Spots[s.V] + (s.Auto ? ", the one left" : ""); s.Here = Here(s.Id, D.Items[s.Id].Place(s.V)); } s.Invalidate(); }
        lRestart.ForeColor = pick.Vk == 0 ? orange : Pal.Tx; lRestart.Text = pick.Vk == 0 ? "Set your restart key" : now == null ? "Waiting for a restart" : restarts == 0 ? "Restart caught" : "Restart " + restarts + " caught";
        string say = Steer(); lHint.Text = pick.Vk == 0 ? "Click the button above, then press the key you bound to fast_restart. Pause menu instead? Right-click the button." : now == null ? "Load " + D.Name + " solo, then restart it" + (pick.After == 0 ? " with " + pick.Shown : " from the pause menu") + ". The first load doesn't count." : say; keys.Show(); if (keys.Say != "") lHint.Text = keys.Say;
        string t = "Restart to begin", u = ""; Color c = Pal.Btn; if (now != null) {
            if (now.Marks(0, 1) == 0) t = "Mark what you find"; else if (res == null) t = "Working it out"; else if (!some) { t = "Something doesn't fit"; c = Pal.Bad; u = "No delay from 0 to " + MapDef.Longest + " ms gives all of this. Check your marks."; }
            else {
                var p = res.L[0].Key; int ms = unchecked((int)(p.Seed - now.Press)); t = res.Off ? "Not all marks fit" : hit ? "Seed found" : "Narrowing it down"; if (res.Off) c = Pal.Warn; else if (hit) c = Pal.Good;
                u = hit ? (res.Way == 1 ? "Nearest match: " : "Only match in range: ") + p.Seed + " (" + ms + " ms)." : res.L.Count + " seeds fit. Best: " + p.Seed + ", " + Helper.Pc(res.L[0].Value) + "."; if (res.Way == 1) u += "\nA " + (ms > model.Hi ? "longer" : "shorter") + " delay than usual (" + model.Lo + " to " + model.Hi + " ms)." + (hit ? " More marks will confirm it." : "");
                int m2 = now.Marks(2, 2); if (hit && m2 > 0 && (D.Odds == null || D.Show != null)) { int good = Enumerable.Range(0, D.Items.Length).Count(i => D.Items[i].Tier == 2 && now.Open[i] != D.Items[i].Full && (now.Open[i] >> p.V[i] & 1) == 1); u += "\nUnchecked marks: the tool was right on " + good + " of " + m2 + "."; }
                if (!hit) { var f = (D.Odds == null || D.Narrow ? steps.Concat(D.Rows[0]) : steps).Where(i => PlaceOf(i) < 0 && Implied(i) < 0 && CountOf(i) > 1 && (D.Narrow || D.Items[i].Tier < 2)).ToArray(); u += f.Length > 0 ? "\nHelps next: " + D.Items[f[0]].Name.ToLower() + "." : (D.Codes >= 0 ? "\nTo tell them apart, mark one sign of the sword code." : D.Combo != null ? "\nTo tell them apart, " + D.Tell + "." : "\nTo tell them apart, wait for the next thing you find."); } else if (res.Way == 0 && now.Marks(0, D.Narrow ? 2 : 1) < D.Enough) u += "\nFewer than " + D.Enough + " marks are in, so it can still be wrong.";
            } }
        if (hit && now != null) u += D.Note(res.L[0].Key); lVerdict.Text = t; lVerdict.BackColor = c; lSeed.Text = u;
        lLearn.Text = "Restart delay: " + model.Delay.ToString("0") + " ms. It looks from " + model.Lo + " to " + model.Hi + " ms first, then 1 ms further at a time, up to " + MapDef.Longest + ".\n" + (model.Games == 0 ? give > 0 ? "Your own give or take." : "Starting delay, refined by your games." : "From your last " + model.Games + (model.Games == 1 ? " marked game." : " marked games."));
        lRounds.BackColor = hit ? Pal.Good : Pal.Btn; lRounds.Text = some ? D.Rounds(res) : "First special rounds";
        for (int i = 0; signs != null && i < signs.Length; i++) { int v = some ? res.L[0].Key.Signs[i] : -1; if (!hit && some && res.L.Any(x => x.Key.Signs[i] != v)) v = -1; signs[i].Art = v < 0 ? null : D.SignArt[v]; signs[i].Pick = signs[i].Known = signs[i].Slim = v >= 0; signs[i].Text = D.SignSpots[i]; signs[i].Invalidate(); }
        if (D.Log != null && now != null && (res != null || now.Marks(0, 1) == 0)) Log(some);
        map.R = res; map.S = now; map.Invalidate(); odds.R = res; odds.Invalidate();
        if (!some && D.Foot > 0) lMore.Text = D.Empty; else if (!some) lMore.Text = "Green dots: likeliest spots. Orange: from the scripts only. Blue: what you marked.\n\n" + D.Empty; else lMore.Text = (hit ? "" : "Most likely, not sure yet.\n") + D.More(res);
    }
}
// which map's window is open. The choice is kept in a small file
public static class Maps {
    public static readonly string[] Names = { "Origins", "Shadows of Evil", "Zetsubou No Shima", "Der Eisendrache", "Gorod Krovi", "Revelations" }; public static int Next;
    public static Form Open(int map, string folder) { string o = Path.Combine(folder, "origins_rng_games.txt"); return map == 1 ? new MapForm(new SoeDef(), Path.Combine(folder, "shadows_rng_games.txt"), o) : map == 2 ? new MapForm(new IslandDef(), Path.Combine(folder, "zetsubou_rng_games.txt"), o) : map == 3 ? new MapForm(new CastleDef(), Path.Combine(folder, "eisendrache_rng_games.txt"), o) : map == 4 ? new MapForm(new GorodDef(), Path.Combine(folder, "gorod_rng_games.txt"), o) : map == 5 ? new MapForm(new GenesisDef(), Path.Combine(folder, "revelations_rng_games.txt"), o) : (Form)new Helper(o); }
    public static void Run(string folder) {
        string f = Path.Combine(folder, "rng_tool_map.txt"); int map = 0; try { if (File.Exists(f)) map = Math.Max(0, Array.IndexOf(Names, File.ReadAllText(f).Trim())); } catch { }
        while (map >= 0) { Next = -1; Application.Run(Open(map, folder)); map = Next; if (map >= 0) try { File.WriteAllText(f, Names[map]); } catch { } }
    }
}
