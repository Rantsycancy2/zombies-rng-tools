// Dead of the Night dig spot finder (Black Ops 4 zombies).
// Uses the PC's clock, the moment you press your restart key, and what you mark. It never reads the
// game's memory and never sends it anything. C# 5, so Windows' built-in PowerShell can compile it.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DotnDig
{
    // The clues, in the order the marking keys go through them. -1 means not marked.
    public enum Clue { Spawn, Main, MainTask, Coal, Candle, Handle, Rings, Box, Library, LibraryTask, Gun, Window, Cellar, CellarTask, AltarPlace, AltarPerk, PowerUp, CoalBedroom }

    // BO4's generator: state = state * 214013 + 2531011. A roll of n uses the top 15 bits.
    // The seed is the low 32 bits of Windows' performance counter (10 million ticks a second).
    public static class Rng
    {
        public const int Most = 6000;
        public static readonly uint[] A = new uint[Most + 1], C = new uint[Most + 1];
        static Rng()
        {
            A[0] = 1;
            for (int i = 1; i <= Most; i++) unchecked { A[i] = A[i - 1] * 214013u; C[i] = C[i - 1] * 214013u + 2531011u; }
        }
        // The value of roll number `roll` after the seed (the first one is 1).
        public static int Roll(uint seed, int roll, int n) { return unchecked((int)((((seed * A[roll] + C[roll]) >> 17) * (uint)n) >> 15)); }

        // The game's shuffle: for every place, swap with a random place.
        public static void Shuffle(uint seed, int roll, int[] a)
        {
            for (int i = 0; i < a.Length; i++) { int j = Roll(seed, roll + i, a.Length), t = a[i]; a[i] = a[j]; a[j] = t; }
        }
        // Which starting place ends up first after a shuffle of three.
        public static int First3(uint seed, int roll)
        {
            int a = 0, b = 1, c = 2;
            int j = Roll(seed, roll, 3);
            if (j == 1) { a = 1; b = 0; } else if (j == 2) { a = 2; c = 0; }
            j = Roll(seed, roll + 1, 3);
            if (j == 0) { int t = a; a = b; b = t; } else if (j == 2) { int t = c; c = b; b = t; }
            return Roll(seed, roll + 2, 3) == 0 ? c : a;
        }
    }

    // Which roll decides what. Read from rolls.txt.
    public class Rolls
    {
        public int Main, Cellar, Library, Tasks, RingA, Coal, Candle, Handle, Gun, Window, Dig, Sulfur, Guano, AltarPlace, Altar, PowerUps, Box, Spawn, SpawnSwap;
        public int[] MainMap, CellarMap, LibraryMap, CoalMap, CandleMap, HandleMap, GunMap, WindowMap, DigMap, SulfurMap, GuanoMap, AltarPlaceMap, BoxMap, SpawnMap;
        public int[] RingB;                     // the middle ring's roll, for each inner ring turn (5, 6, 7)
        public int[][] AltarMaps;               // for the Terrace, for the Cellar
        public bool RingReverse;
        HashSet<string> seen = new HashSet<string>();
        public string[] PowerUpNames;
        public List<KeyValuePair<int, double>> Late = new List<KeyValuePair<int, double>>();   // extra rolls before the box and the spawn swap, and how often
        public double StartMs = double.NaN, StartHalf = 25;     // where to look until the player's own games say otherwise, ms after the key
        public string Note = "";

        static int[] Ints(string s) { return s.Split(',').Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray(); }

        public static Rolls Read(string[] lines)
        {
            Rolls r = new Rolls();
            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] p = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                r.seen.Add(p[0]);
                switch (p[0])
                {
                    case "main": r.Main = int.Parse(p[1]); r.MainMap = Ints(p[2]); break;
                    case "cellar": r.Cellar = int.Parse(p[1]); r.CellarMap = Ints(p[2]); break;
                    case "library": r.Library = int.Parse(p[1]); r.LibraryMap = Ints(p[2]); break;
                    case "tasks": r.Tasks = int.Parse(p[1]); break;
                    case "rings": r.RingA = int.Parse(p[1]); r.RingB = Ints(p[2]); r.RingReverse = p[3] == "reverse"; break;
                    case "coal": r.Coal = int.Parse(p[1]); r.CoalMap = Ints(p[2]); break;
                    case "candle": r.Candle = int.Parse(p[1]); r.CandleMap = Ints(p[2]); break;
                    case "handle": r.Handle = int.Parse(p[1]); r.HandleMap = Ints(p[2]); break;
                    case "gun": r.Gun = int.Parse(p[1]); r.GunMap = Ints(p[2]); break;
                    case "window": r.Window = int.Parse(p[1]); r.WindowMap = Ints(p[2]); break;
                    case "sulfur": r.Sulfur = int.Parse(p[1]); r.SulfurMap = Ints(p[2]); break;
                    case "guano": r.Guano = int.Parse(p[1]); r.GuanoMap = Ints(p[2]); break;
                    case "dig": r.Dig = int.Parse(p[1]); r.DigMap = Ints(p[2]); break;
                    case "altarplace": r.AltarPlace = int.Parse(p[1]); r.AltarPlaceMap = Ints(p[2]); break;
                    case "altar": r.Altar = int.Parse(p[1]); r.AltarMaps = new[] { Ints(p[2]), Ints(p[3]) }; break;      // 0 the extra altar, 1 and 2 the others, 3 Danu
                    case "powerups": r.PowerUps = int.Parse(p[1]); r.PowerUpNames = p[2].Split(','); break;
                    case "box": r.Box = int.Parse(p[1]); r.BoxMap = Ints(p[2]); break;            // 0 Dining Room, 1 Library, 2 never first
                    case "spawn": r.Spawn = int.Parse(p[1]); r.SpawnMap = Ints(p[2]); r.SpawnSwap = int.Parse(p[3]); break;   // four spawn points, 0 left and 1 right
                    case "late": foreach (string s in p.Skip(1)) { string[] q = s.Split(':'); r.Late.Add(new KeyValuePair<int, double>(int.Parse(q[0]), double.Parse(q[1], CultureInfo.InvariantCulture))); } break;
                    case "start": r.StartMs = double.Parse(p[1], CultureInfo.InvariantCulture); r.StartHalf = double.Parse(p[2], CultureInfo.InvariantCulture); break;
                    case "note": r.Note = line.Substring(5); break;
                    default: throw new FormatException("rolls.txt has a line I don't know: " + line);
                }
            }
            if (!r.seen.Contains("dig")) throw new FormatException("rolls.txt has no line for the dig spot.");
            if (r.Late.Count == 0) r.Late.Add(new KeyValuePair<int, double>(0, 1));
            return r;
        }

        public bool Has(Clue c)
        {
            switch (c)
            {
                case Clue.MainTask: case Clue.LibraryTask: case Clue.CellarTask: return seen.Contains("tasks");
                case Clue.CoalBedroom: return seen.Contains("coal");
                case Clue.AltarPerk: return seen.Contains("altar") && seen.Contains("altarplace");
                default: return seen.Contains(c.ToString().ToLowerInvariant() + (c == Clue.PowerUp ? "s" : ""));
            }
        }
        static int Place(uint s, int roll, int[] map) { return map[Rng.First3(s, roll)]; }

        public int DigSpot(uint s) { return Place(s, Dig, DigMap); }
        // Things the tool only predicts: 0 sulfur, 1 guano, 2 shield gun. -1 if rolls.txt doesn't cover it.
        public int Extra(uint s, int what)
        {
            if (what == 2) return GunMap == null ? -1 : Place(s, Gun, GunMap);
            return what == 0 ? (SulfurMap == null ? -1 : Place(s, Sulfur, SulfurMap)) : (GuanoMap == null ? -1 : Place(s, Guano, GuanoMap));
        }

        // 0 vampires, 1 clock, 2 painting or trophy, for stone 0 main hall, 1 library, 2 cellar.
        int Task(uint s, int stone)
        {
            int[] a = { 0, 1, 2 };
            Rng.Shuffle(s, Tasks, a);
            return Array.IndexOf(a, stone);
        }

        // The six ring layouts, #1 to #6 here, by the turn that solves each dial. Roll RingA picks the turn of dial 1 (-5, +6, +5),
        // so #1 and #5 share it, #3 and #4, and #2 and #6. RingPlace is the layout's place in the order the rolls use:
        // the pair times two, plus which of the pair. If the pair's own roll isn't known (0), only the pair counts.
        static readonly int[] RingPlace = { 1, 4, 2, 3, 0, 5 };
        bool RingsFit(uint s, int want)
        {
            want = RingPlace[want];
            int a = Rng.Roll(s, RingA, 3), b;
            if (RingReverse) a = 2 - a;
            if (a != want / 2) return false;
            if (RingB[a] == 0) return true;
            b = Rng.Roll(s, RingB[a], 2);
            if (RingReverse) b = 1 - b;
            return b == want % 2;
        }

        // Altars without a fixed slot take slots 1, 2 and 3 in shuffled order. Slot 0 is Danu's.
        int AltarSlot(uint s)
        {
            int[] a = (int[])AltarMaps[AltarPlaceMap[Rng.Roll(s, AltarPlace, 2)]].Clone();
            Rng.Shuffle(s, Altar, a);
            int slot = 0;
            foreach (int x in a) { if (x != 3) slot++; if (x == 0) return slot - 1; }
            return -1;
        }

        int BoxStart(uint s, int late)
        {
            int[] a = (int[])BoxMap.Clone();
            Rng.Shuffle(s, Box + late, a);
            foreach (int x in a) if (x != 2) return x;
            return -1;
        }
        
        // One of four spawn points while loading, then a swap to the other side about half the time.
        int SpawnSide(uint s, int late)
        {
            int[] a = (int[])SpawnMap.Clone();
            Rng.Shuffle(s, Spawn, a);
            return Rng.Roll(s, SpawnSwap + late, 100) > 50 ? 1 - a[0] : a[0];
        }

        static readonly string[] Drops = { "insta_kill", "double_points", "nuke", "bonus_points_team" };
        // 0 Insta-Kill, 1 Double Points, 2 Nuke, 3 Bonus Points. Carpenter is skipped, because it needs five open windows.
        // 4 is Carpenter in games saved before that choice was taken out.
        bool PowerUpFits(uint s, int want)
        {
            int n = PowerUpNames.Length;
            int[] a = Enumerable.Range(0, n).ToArray();
            Rng.Shuffle(s, PowerUps, a);
            Rng.Shuffle(s, PowerUps + n, a);
            foreach (int i in a)
            {
                if (PowerUpNames[i] == "carpenter") { if (want == 4) return true; continue; }
                int d = Array.IndexOf(Drops, PowerUpNames[i]);
                if (d >= 0) return d == want;
            }
            return false;
        }

        // The marks without the clues rolls.txt doesn't cover.
        public int[] Usable(int[] m) { return m.Select((v, i) => Has((Clue)i) ? v : -1).ToArray(); }

        // How well a seed fits the marks: 0 for not at all, 1 for fully.
        public double Fit(uint s, int[] m)      // m must have been through Usable
        {
            int v;
            if ((v = m[(int)Clue.Main]) >= 0 && MainMap[Rng.Roll(s, Main, 3)] != v) return 0;
            if ((v = m[(int)Clue.Library]) >= 0 && LibraryMap[Rng.Roll(s, Library, 3)] != v) return 0;
            if ((v = m[(int)Clue.Cellar]) >= 0 && CellarMap[Rng.Roll(s, Cellar, 2)] != v) return 0;
            if ((v = m[(int)Clue.Rings]) >= 0 && !RingsFit(s, v)) return 0;
            if ((v = m[(int)Clue.AltarPlace]) >= 0 && AltarPlaceMap[Rng.Roll(s, AltarPlace, 2)] != v) return 0;
            if ((v = m[(int)Clue.Handle]) >= 0 && Place(s, Handle, HandleMap) != v) return 0;
            if ((v = m[(int)Clue.Gun]) >= 0 && Place(s, Gun, GunMap) != v) return 0;
            if ((v = m[(int)Clue.Window]) >= 0 && Place(s, Window, WindowMap) != v) return 0;
            // The coal's places: 0 Main Hall, 1 Master Bedroom, 2 Study.
            if ((v = m[(int)Clue.Coal]) >= 0 && (Place(s, Coal, CoalMap) == 0) != (v == 0)) return 0;
            if ((v = m[(int)Clue.CoalBedroom]) >= 0 && (Place(s, Coal, CoalMap) == 1) != (v == 0)) return 0;
            if ((v = m[(int)Clue.Candle]) >= 0 && (Place(s, Candle, CandleMap) == 0) != (v == 0)) return 0;
            if ((v = m[(int)Clue.MainTask]) >= 0 && Task(s, 0) != v) return 0;
            if ((v = m[(int)Clue.LibraryTask]) >= 0 && Task(s, 1) != v) return 0;
            if ((v = m[(int)Clue.CellarTask]) >= 0 && Task(s, 2) != v) return 0;
            if ((v = m[(int)Clue.AltarPerk]) >= 0 && AltarSlot(s) != v) return 0;
            if ((v = m[(int)Clue.PowerUp]) >= 0 && !PowerUpFits(s, v)) return 0;
            int box = m[(int)Clue.Box], side = m[(int)Clue.Spawn];
            if (box < 0 && side < 0) return 1;
            // The box can be a roll later than the swap would suggest, so weigh the two on their own.
            double w = box < 0 ? 1 : 0, v2 = side < 0 ? 1 : 0;
            foreach (KeyValuePair<int, double> late in Late)
            {
                if (box >= 0 && BoxStart(s, late.Key) == box) w += late.Value;
                if (side >= 0 && SpawnSide(s, late.Key) == side) v2 += late.Value;
            }
            return w * v2;
        }

        // Everything a seed gives, as marks. For tests.
        public int[] Marks(uint s, int late)
        {
            int[] m = Game.Blank();
            for (int c = 0; c < Game.Clues; c++)
            {
                if (!Has((Clue)c)) continue;
                for (int v = 0; v < 6 && m[c] < 0; v++)
                {
                    int[] one = Game.Blank();
                    one[c] = v;
                    if (c == (int)Clue.Box ? BoxStart(s, late) == v : c == (int)Clue.Spawn ? SpawnSide(s, late) == v : Fit(s, one) > 0) m[c] = v;
                }
            }
            return m;
        }
    }

    public class Game
    {
        public long Press;                       // timer at the restart key
        public int[] Marks;
        public int Dig = -1;                     // where the part really was
        public List<float> Delays;               // ms after the key press of every seed that fits
        public const int Clues = 18;
        public static int[] Blank() { return Enumerable.Repeat(-1, Clues).ToArray(); }
        public string Line() { return Press + ";" + string.Join(",", Marks) + ";" + Dig + ";2"; }       // 2: the ring layouts are #1 to #6 of the current pictures
        static readonly int[] OldRings = { 4, 0, 2, 3, 1, 5 };     // the first six pictures, as layouts now
        public static Game Parse(string line)
        {
            string[] p = line.Split(';');
            Game g = new Game { Press = long.Parse(p[0]), Marks = p[1].Split(',').Select(int.Parse).ToArray(), Dig = int.Parse(p[2]) };
            if (g.Marks.Length == Clues - 1)
            {
                // Saved when coal was one clue: 0 Main Hall, 1 not the Main Hall, 2 Master Bedroom, 3 Study.
                int coal = g.Marks[(int)Clue.Coal];
                g.Marks = g.Marks.Concat(new[] { coal == 2 ? 0 : coal == 3 ? 1 : -1 }).ToArray();
                if (coal > 1) g.Marks[(int)Clue.Coal] = 1;
            }
            int rings = g.Marks[(int)Clue.Rings];
            if (p.Length < 4 && rings >= 0 && rings < 6) g.Marks[(int)Clue.Rings] = OldRings[rings];
            return g.Marks.Length == Clues ? g : null;
        }
    }

    // How long after the key press the game takes its seed.
    public class Timing
    {
        public const double From = 0, To = 1000;         // ms after the key that learning always compares, so a chance fit can't teach it a wrong delay
        public const double First = 400, Wider = 200;    // before that: look at the first 400 ms (4 million seeds), then 200 ms more at a time if nothing fits
        public bool Known; public double Center = (From + To) / 2, Half = (To - From) / 2; public int Games, Unclear;   // Unclear: saved games that can't say which delay was theirs

        public const int Enough = 5;             // from this many saved games on, the starting delay is ignored
        public const double Least = 12;          // a few close games never make the learned give or take smaller than this
        public static Timing Learn(List<Game> games, Rolls r)
        {
            List<Game> own = games.Where(g => g.Delays != null && g.Delays.Count > 0).Reverse().Take(12).ToList();
            bool start = r != null && !double.IsNaN(r.StartMs);
            if (!start) return Work(own);
            // A game counts if exactly one seed near the starting delay fits it. With more, it can't say which was real.
            List<double> at = new List<double>();
            foreach (Game g in own)
            {
                List<float> near = g.Delays.Where(d => Math.Abs(d - r.StartMs) <= 2 * r.StartHalf).ToList();
                if (near.Count == 1) at.Add(near[0]);
            }
            if (at.Count >= 3)
            {
                double middle = at.OrderBy(d => d).ElementAt(at.Count / 2);
                at = at.Where(d => Math.Abs(d - middle) <= 20).ToList();      // one slow restart doesn't move the rest
            }
            // The delay may be somewhere else altogether, if the key isn't what restarts the game. That takes enough games that agree.
            if (own.Count >= Enough && at.Count < Enough)
            {
                Timing far = Work(own);
                if (far.Known && far.Games >= Enough && Math.Abs(far.Center - r.StartMs) > 2 * r.StartHalf) { far.Unclear = games.Count(g => g.Dig >= 0) - far.Games; return far; }
            }
            Timing t = new Timing { Known = true, Center = r.StartMs, Half = r.StartHalf, Games = at.Count, Unclear = games.Count(g => g.Dig >= 0) - at.Count };
            if (at.Count == 0) return t;
            // One game counts for a fifth, two for two fifths, and so on.
            double part = Math.Min(1, at.Count / (double)Enough);
            t.Center += part * ((at.Min() + at.Max()) / 2 - t.Center);
            t.Half += part * (Math.Max(Least, (at.Max() - at.Min()) / 2 + 5) - t.Half);
            return t;
        }

        static Timing Work(List<Game> use)
        {
            Timing t = new Timing();
            if (use.Count < 2) return t;
            // Slide a 50 ms window over the range and score how many games have a fitting seed there,
            // against how many would by luck.
            double best = 0, at = 0;
            List<double[]> all = new List<double[]>();
            for (double c = From; c <= To; c += 2)
            {
                double score = 0;
                foreach (Game g in use)
                {
                    int near = 0;
                    foreach (float d in g.Delays) if (Math.Abs(d - c) <= 25) near++;
                    double luck = g.Delays.Count * 50.0 / (To - From);
                    score += Math.Log(0.1 + 0.9 * near / Math.Max(luck, 0.02));
                }
                all.Add(new[] { c, score });
                if (score > best) { best = score; at = c; }
            }
            // Only trust it if it also clearly beats every other delay.
            if (best < 3.5 || best - all.Where(x => Math.Abs(x[0] - at) > 60).Max(x => x[1]) < 1.5) return t;
            List<double> hits = new List<double>();
            foreach (Game g in use)
            {
                List<double> near = g.Delays.Select(d => (double)d).Where(d => Math.Abs(d - at) <= 25).ToList();
                if (near.Count > 0) hits.Add(near.Average());
            }
            t.Known = true; t.Games = hits.Count;
            t.Center = (hits.Min() + hits.Max()) / 2;
            t.Half = Math.Max(10, (hits.Max() - hits.Min()) / 2 + 5);
            return t;
        }
    }

    public class Answer { public double[] Odds = new double[3]; public double Seeds, FromMs, ToMs; public bool Widened; public long Searched;
        public long Count, Best; public double BestWeight; public double[][] Extras = { new double[3], new double[3], new double[3] }; }     // Best: the likeliest seed, as a time on the clock

    public static class Solver
    {
        static long PerMs { get { return Stopwatch.Frequency / 1000; } }

        public static Answer Find(Rolls r, long press, int[] marks, double fromMs, double toMs)
        {
            marks = r.Usable(marks);
            long a = press + (long)(fromMs * PerMs), b = press + (long)(toMs * PerMs);
            Answer total = new Answer { Searched = b - a };
            long middle = a + (b - a) / 2;
            const long Block = 1 << 16;
            Parallel.For(0L, (b - a + Block - 1) / Block, () => new double[16], (k, st, sum) =>
            {
                long end = Math.Min(b, a + (k + 1) * Block);
                for (long t = a + k * Block; t < end; t++)
                {
                    uint s = unchecked((uint)t);
                    double w = r.Fit(s, marks);
                    if (w <= 0) continue;
                    sum[r.DigSpot(s)] += w; sum[3] += w; sum[4]++;
                    for (int i = 0; i < 3; i++) { int at = r.Extra(s, i); if (at >= 0) sum[7 + i * 3 + at] += w; }
                    // Ties go to the seed nearest the usual delay. sum[6] is ticks from the middle.
                    if (w > sum[5] || (w == sum[5] && Math.Abs(t - middle) < Math.Abs(sum[6]))) { sum[5] = w; sum[6] = t - middle; }
                }
                return sum;
            }, sum => { lock (total) { for (int i = 0; i < 3; i++) total.Odds[i] += sum[i]; for (int i = 0; i < 9; i++) total.Extras[i / 3][i % 3] += sum[7 + i]; total.Seeds += sum[3]; total.Count += (long)sum[4];
                long best = middle + (long)sum[6];
                if (sum[5] > total.BestWeight || (sum[5] > 0 && sum[5] == total.BestWeight && Math.Abs(best - middle) < Math.Abs(total.Best - middle))) { total.BestWeight = sum[5]; total.Best = best; } } });
            if (total.Seeds > 0) for (int i = 0; i < 3; i++) { total.Odds[i] /= total.Seeds; for (int k = 0; k < 3; k++) total.Extras[k][i] /= total.Seeds; }
            return total;
        }

        // Searches where the seed should be, and wider each time nothing fits, up to the full second.
        public static Answer FindWidening(Rolls r, long press, int[] marks, Timing t, double half)
        {
            double from = t.Known ? Math.Max(Timing.From, t.Center - half) : Timing.From, to = t.Known ? t.Center + half : Timing.First;
            for (bool widened = false; ; widened = true)
            {
                Answer a = Find(r, press, marks, from, to);
                a.FromMs = from; a.ToMs = to; a.Widened = widened;
                if (a.Seeds > 0 || (from <= Timing.From && to >= Timing.To)) return a;
                half *= 2;
                from = t.Known ? Math.Max(Timing.From, t.Center - half) : Timing.From;
                to = Math.Min(Timing.To, t.Known ? t.Center + half : to + Timing.Wider);
            }
        }

        // Delays of every seed that fits a finished game. Null if it was marked too little to say anything.
        public static List<float> Delays(Rolls r, Game g)
        {
            long a = g.Press + (long)(Timing.From * PerMs), b = g.Press + (long)(Timing.To * PerMs);
            int[] marks = r.Usable(g.Marks);
            List<float> all = new List<float>();
            Parallel.For(0L, 64L, k =>
            {
                List<float> mine = new List<float>();
                for (long t = a + (b - a) * k / 64; t < a + (b - a) * (k + 1) / 64 && mine.Count < 200; t++)
                {
                    uint s = unchecked((uint)t);
                    if (r.Fit(s, marks) > 0 && (g.Dig < 0 || r.DigSpot(s) == g.Dig)) mine.Add((float)((t - g.Press) / (double)PerMs));
                }
                lock (all) all.AddRange(mine);
            });
            return all.Count > 0 && all.Count <= 1500 ? all : null;
        }
    }

    public class Step
    {
        public Clue Clue; public string Title; public string[] Options;
        public Step(Clue c, string title, params string[] options) { Clue = c; Title = title; Options = options; }
    }

    public class KeyPick { public string Name; public int Vk; }

    // Every key that can be set. Settings from before keys were saved by code hold a place in this list, so new ones only go at the end.
    public static class KeyList
    {
        static KeyPick Kp(string n, int vk) { return new KeyPick { Name = n, Vk = vk }; }
        public static readonly List<KeyPick> All = Build();
        public static readonly List<KeyPick> Mark = new[] { Kp("Off", 0) }.Concat(All).ToList();
        static List<KeyPick> Build()
        {
            List<KeyPick> l = new List<KeyPick>();
            for (int i = 1; i <= 12; i++) l.Add(Kp("F" + i, 0x6F + i));
            l.Add(Kp("Enter", 13));
            l.Add(Kp("Insert", 0x2D)); l.Add(Kp("Home", 0x24)); l.Add(Kp("End", 0x23)); l.Add(Kp("Page Up", 0x21)); l.Add(Kp("Page Down", 0x22)); l.Add(Kp("Delete", 0x2E));
            l.Add(Kp("Mouse 3", 4)); l.Add(Kp("Mouse 4", 5)); l.Add(Kp("Mouse 5", 6));
            for (int i = 0; i < 10; i++) l.Add(Kp("Numpad " + i, 0x60 + i));
            for (int i = 0; i < 10; i++) l.Add(Kp("" + i, 0x30 + i));
            for (int i = 0; i < 26; i++) l.Add(Kp("" + (char)(65 + i), 0x41 + i));
            string[] more = { "Space:32", "Tab:9", "Backspace:8", "Caps Lock:20", "Left Shift:160", "Right Shift:161", "Left Ctrl:162", "Right Ctrl:163", "Left Alt:164", "Right Alt:165",
                "Up:38", "Down:40", "Left:37", "Right:39", "Numpad *:106", "Numpad +:107", "Numpad -:109", "Numpad .:110", "Numpad /:111", "Num Lock:144", "Scroll Lock:145", "Pause:19", "Print Screen:44", "Menu key:93",
                "`:192", "-:189", "=:187", "[:219", "]:221", "\\:220", "Semicolon:186", "':222", "Comma:188", ".:190", "/:191", "\\ (left):226" };
            foreach (string m in more) { int at = m.LastIndexOf(':'); l.Add(Kp(m.Substring(0, at), int.Parse(m.Substring(at + 1)))); }
            for (int i = 13; i <= 24; i++) l.Add(Kp("F" + i, 0x6F + i));
            return l;
        }
        public static KeyPick Single(int vk) { return All.Find(k => k.Vk == vk); }
        public static string Short(KeyPick k) { return k.Vk == 0 ? "" : k.Name.Replace("Numpad ", "N").Replace("Page Up", "PgUp").Replace("Page Down", "PgDn").Replace("Insert", "Ins").Replace("Delete", "Del").Replace("Mouse ", "M").Replace("Left ", "L ").Replace("Right ", "R ").Replace("Backspace", "Bksp").Replace("Semicolon", ";").Replace("Comma", ","); }
    }

    // A flat button that draws its own words, because Windows' own leaves words out when it is small.
    public class Key : Button
    {
        public Action<Graphics> Art;
        string corner = "";
        public string Corner { get { return corner; } set { if (value == corner) return; corner = value; Invalidate(); } }
        bool over;
        protected override void OnMouseEnter(EventArgs e) { over = true; base.OnMouseEnter(e); Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { over = false; base.OnMouseLeave(e); Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(over && Enabled ? ControlPaint.Light(BackColor, 0.2f) : BackColor);
            if (FlatAppearance.BorderSize > 0) using (Pen p = new Pen(FlatAppearance.BorderColor)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
            if (Art != null) { System.Drawing.Drawing2D.GraphicsState was = g.Save(); g.ScaleTransform(Window.K, Window.K); Art(g); g.Restore(was); }
            TextFormatFlags f = TextFormatFlags.WordBreak | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            int w = Math.Max(1, Width - 4), h = TextRenderer.MeasureText(g, Text, Font, new Size(w, 1000), f).Height;
            if (Text.Length > 0) TextRenderer.DrawText(g, Text, Font, new Rectangle(2, Math.Max(0, (Height - h) / 2), w, Height), Enabled ? ForeColor : Color.FromArgb(120, 127, 140), f);
            if (corner.Length > 0)
                using (Font small = new Font("Segoe UI", Math.Max(7, 9 * Window.K), FontStyle.Bold, GraphicsUnit.Pixel))
                    TextRenderer.DrawText(g, corner, small, new Rectangle(0, 1, Width - 2, Height), Color.FromArgb(112, 214, 146), TextFormatFlags.Right | TextFormatFlags.Top | TextFormatFlags.NoPadding);
        }
    }

    // How see-through the window is.
    public class Slider : Control
    {
        public int Value; public readonly int Max; public event Action Moved;
        public Slider(int max) { Max = max; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true); SetStyle(ControlStyles.Selectable, false); Cursor = Cursors.Hand; TabStop = false; }
        void To(int x)
        {
            float side = 8 * Window.K; int v = Math.Max(0, Math.Min(Max, (int)Math.Round((x - side) / (Width - 2 * side) * Max)));
            if (v == Value) return;
            Value = v; Invalidate();
            if (Moved != null) Moved();
        }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) To(e.X); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (e.Button == MouseButtons.Left) To(e.X); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.Clear(BackColor); g.SmoothingMode = SmoothingMode.AntiAlias;
            float k = Window.K, y = Height / 2f, x = 8 * k + (Width - 16 * k) * Value / Max;
            using (Pen a = new Pen(Color.FromArgb(58, 65, 76), 4 * k)) g.DrawLine(a, 8 * k, y, Width - 8 * k, y);
            using (Pen a = new Pen(Color.FromArgb(62, 104, 178), 4 * k)) if (Value > 0) g.DrawLine(a, 8 * k, y, x, y);
            using (Brush b = new SolidBrush(Color.FromArgb(236, 239, 243))) g.FillEllipse(b, x - 7 * k, y - 7 * k, 14 * k, 14 * k);
        }
    }

    // The window without a Windows border, as in the BO3 tool: drag an empty spot to move it, an edge or corner to
    // resize it. Everything is laid out for W x H and shown K times that size.
    public class ToolForm : Form
    {
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        protected class Part { public Control C; public Rectangle R; public float Size; public FontStyle Style; public int Drop; }
        public static float K = 1;
        public const int W = 1120, H = 830, Bar = 22;
        const float Least = 0.6f;
        protected Dictionary<Control, Part> parts;
        string lookFile; Slider clear; Label clearText; bool dragging, full; int applied, grab;      // grab: 9 = moving, 1 to 8 = an edge or corner
        Point from; Rectangle start, normal;                                                         // normal: where it was before it filled the screen
        readonly Dictionary<string, Font> fonts = new Dictionary<string, Font>();

        // Call it when everything is on the window.
        protected void Finish(string file, Func<string, int, int, int, int, Key> button, Func<string, int, int, int, int, Label> word)
        {
            lookFile = file; FormBorderStyle = FormBorderStyle.None; ResizeRedraw = true; K = 1;
            foreach (Control c in Controls) c.Top += Bar;
            word(Text, 14, 7, 400, 18);
            Key min = button("\u2013", 1012, 5, 32, 20), max = button("\u25A1", 1046, 5, 32, 20), close = button("\u00D7", 1080, 5, 32, 20);
            foreach (Key b in new[] { min, max, close }) b.FlatAppearance.BorderSize = 0;
            min.Click += delegate { WindowState = FormWindowState.Minimized; };
            max.Click += delegate { Fill(!full); };
            close.Click += delegate { Close(); };
            word("Transparency", 14, H - 24, 80, 18);
            clear = new Slider(80) { BackColor = BackColor }; clear.SetBounds(96, H - 26, 200, 22); Controls.Add(clear);
            clearText = word("0%", 302, H - 24, 40, 18);
            clear.Moved += See;
            button("Normal size", 350, H - 27, 100, 23).Click += delegate { Fill(false); ClientSize = Fits(1); };
            parts = new Dictionary<Control, Part>();
            Note(this);
            float zoom = 1, z; int v; bool fill = false; Point? place = null;
            try
            {
                if (File.Exists(lookFile))
                    foreach (string l in File.ReadAllLines(lookFile))
                    {
                        if (l.StartsWith("zoom ") && float.TryParse(l.Substring(5), NumberStyles.Float, CultureInfo.InvariantCulture, out z) && z >= Least && z < 10) zoom = z;
                        else if (l.StartsWith("transparency ") && int.TryParse(l.Substring(13), out v)) clear.Value = Math.Max(0, Math.Min(clear.Max, v));
                        else if (l == "maximized") fill = true;
                        else if (l.StartsWith("place ")) { string[] q = l.Substring(6).Split(' '); place = new Point(int.Parse(q[0]), int.Parse(q[1])); }
                    }
            }
            catch (Exception) { }
            StartPosition = FormStartPosition.CenterScreen;
            if (place != null && Screen.AllScreens.Any(s => s.WorkingArea.Contains(new Point(place.Value.X + 60, place.Value.Y + 10)))) { StartPosition = FormStartPosition.Manual; Location = place.Value; }
            ClientSize = Fits(zoom); See(); Apply();
            if (fill) Shown += delegate { Fill(true); };
            Hold(this);
            foreach (Control c in Controls) if (c is Label || (c is Panel && (string)c.Tag == "move")) Hold(c);
            FormClosing += delegate
            {
                Rectangle b = full ? normal : WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
                List<string> l = new List<string> { "zoom " + Math.Max(Least, b.Width / (float)W).ToString("0.0000", CultureInfo.InvariantCulture), "transparency " + clear.Value, "place " + b.X + " " + b.Y };
                if (full) l.Add("maximized");
                try { File.WriteAllLines(lookFile, l.ToArray()); } catch (Exception) { }
            };
        }
        // Windows minimizes it from the taskbar only with these two.
        protected override CreateParams CreateParams { get { CreateParams c = base.CreateParams; c.Style |= 0x20000 | 0x80000; return c; } }
        protected override void OnPaint(PaintEventArgs e) { base.OnPaint(e); using (Pen p = new Pen(Color.FromArgb(58, 65, 76))) e.Graphics.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1); }
        void Fill(bool on)
        {
            if (on == full) return;
            if (on) { normal = Bounds; full = true; Bounds = Screen.FromControl(this).WorkingArea; } else { full = false; Bounds = normal; }
        }
        // It can't get so clear that you lose it.
        void See() { Opacity = 1 - clear.Value / 100.0; clearText.Text = clear.Value + "%"; }

        int Side(Point p)
        {
            if (full) return 0;
            float m = Math.Max(6, 8 * K), c = 20 * K; int w = ClientSize.Width, h = ClientSize.Height;
            bool l = p.X < m, r = p.X >= w - m, t = p.Y < Math.Min(m, 5 * K), b = p.Y >= h - m;
            if (!l && !r && !t && !b) return 0;
            bool l2 = p.X < c, r2 = p.X >= w - c, t2 = p.Y < c, b2 = p.Y >= h - c;
            return t2 && l2 ? 4 : t2 && r2 ? 5 : b2 && l2 ? 7 : b2 && r2 ? 8 : l ? 1 : r ? 2 : t ? 3 : 6;
        }
        void Hold(Control c)
        {
            c.MouseDown += (o, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                int side = c == this ? Side(e.Location) : 0;
                if (side == 0 && e.Clicks == 2) { Fill(!full); return; }
                if (full) return;
                grab = side == 0 ? 9 : side; from = Cursor.Position; start = Bounds; dragging = grab < 9;
            };
            c.MouseMove += (o, e) =>
            {
                if (c == this && grab == 0) { int s = Side(e.Location); Cursor = s == 1 || s == 2 ? Cursors.SizeWE : s == 3 || s == 6 ? Cursors.SizeNS : s == 4 || s == 8 ? Cursors.SizeNWSE : s == 5 || s == 7 ? Cursors.SizeNESW : Cursors.Default; }
                if (grab == 0) return;
                if (e.Button != MouseButtons.Left) { Drop(); return; }
                Point at = Cursor.Position; int dx = at.X - from.X, dy = at.Y - from.Y;
                if (grab == 9) { Location = new Point(start.X + dx, start.Y + dy); return; }
                Rectangle b = Sized(start, grab, dx, dy);
                if (b != Bounds) Bounds = b;
            };
            c.MouseUp += (o, e) => Drop();
            if (c == this) c.MouseLeave += delegate { if (grab == 0) Cursor = Cursors.Default; };
        }
        void Drop() { bool sized = dragging; grab = 0; dragging = false; if (sized) Apply(); }

        // Dragging an edge keeps the shape, so there are no empty borders.
        public static Rectangle Sized(Rectangle s, int side, int dx, int dy)
        {
            int l = s.Left, t = s.Top, r = s.Right, b = s.Bottom;
            if (side == 1 || side == 4 || side == 7) l = Math.Min(l + dx, r - (int)(W * Least));
            if (side == 2 || side == 5 || side == 8) r = Math.Max(r + dx, l + (int)(W * Least));
            if (side == 3) t = Math.Min(t + dy, b - (int)(H * Least));
            if (side == 6) b = Math.Max(b + dy, t + (int)(H * Least));
            if (side == 3 || side == 6) r = l + (int)Math.Round((b - t) * (double)W / H);
            else { int h = (int)Math.Round((r - l) * (double)H / W); if (side == 4 || side == 5) t = b - h; else b = t + h; }
            return Rectangle.FromLTRB(l, t, r, b);
        }
        // No bigger than the screen.
        Size Fits(float k)
        {
            Rectangle s = Screen.FromPoint(StartPosition == FormStartPosition.Manual || Visible ? Location : Cursor.Position).WorkingArea;
            k = Math.Max(Least, Math.Min(k, Math.Min(s.Width / (float)W, s.Height / (float)H)));
            return new Size((int)Math.Round(W * k), (int)Math.Round(H * k));
        }
        void Note(Control c)
        {
            foreach (Control x in c.Controls)
            {
                ComboBox m = x as ComboBox;
                parts[x] = new Part { C = x, R = x.Bounds, Size = x.Font.Size, Style = x.Font.Style, Drop = m == null ? 0 : m.DropDownWidth };
                if (m == null) Note(x);
            }
        }
        Font Scaled(float size, FontStyle style)
        {
            string key = K + "|" + size + "|" + style; Font f;
            if (!fonts.TryGetValue(key, out f)) fonts[key] = f = new Font("Segoe UI", size * K, style, GraphicsUnit.Pixel);
            return f;
        }
        protected override void OnClientSizeChanged(EventArgs e)
        {
            base.OnClientSizeChanged(e);
            if (parts != null && !(dragging && Math.Abs(unchecked(Environment.TickCount - applied)) < 60)) Apply();
        }
        static int Up(float x) { return (int)Math.Round(x * K); }
        protected void Apply()
        {
            Size s = ClientSize;
            if (parts == null || WindowState == FormWindowState.Minimized || s.Width < 50 || s.Height < 50) return;
            float k = Math.Min(s.Width / (float)W, s.Height / (float)H);
            K = k = Math.Abs(k - 1) < 0.005f ? 1 : (float)Math.Floor(k * 100 + 0.01f) / 100;
            int dx = Math.Max(0, (s.Width - (int)(W * k)) / 2), dy = Math.Max(0, (s.Height - (int)(H * k)) / 2);
            bool still = false;
            try { if (Visible) { SendMessage(Handle, 11, IntPtr.Zero, IntPtr.Zero); still = true; } } catch (Exception) { }
            SuspendLayout();
            foreach (Part p in parts.Values)
            {
                Font f = Scaled(p.Size, p.Style);
                if (p.C.Font != f) p.C.Font = f;
                Rectangle r = Rectangle.FromLTRB(Up(p.R.Left), Up(p.R.Top), Up(p.R.Right), Up(p.R.Bottom));
                if (p.C.Parent == this) r.Offset(dx, dy);
                p.C.Bounds = r;
                if (p.Drop > 0) ((ComboBox)p.C).DropDownWidth = Math.Max(1, Up(p.Drop));
            }
            ResumeLayout();
            if (still) try { SendMessage(Handle, 11, new IntPtr(1), IntPtr.Zero); } catch (Exception) { }
            Invalidate(true);
            applied = Environment.TickCount;
        }
    }

    public class Window : ToolForm
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);

        static readonly Color Bg = Color.FromArgb(20, 22, 27), Card = Color.FromArgb(32, 36, 43), Line = Color.FromArgb(58, 65, 76),
            Ink = Color.FromArgb(236, 239, 243), Dim = Color.FromArgb(158, 167, 178), Good = Color.FromArgb(112, 214, 146), Warn = Color.FromArgb(244, 194, 98), Pick = Color.FromArgb(62, 104, 178);

        public static readonly string[] DigNames = { "A", "B", "C" };
        static readonly string[] DigPlaces = { "Near the forest entrance", "Left side, deeper in", "Right side, far end" };
        static readonly string[][] ExtraPlaces =      // sulfur is in the Greenhouse Laboratory, poo in the Cemetery
        {
            new[] { "Desk right of the entrance", "Desk left of the entrance", "Desk at the back, left side" },
            new[] { "Near the way in from the mansion", "Left side, coming from the mansion", "By the Mausoleum steps" },
            new[] { "East Hallway", "Dining Room, by the stairs", "Dining Room, Greenhouse door" },
        };
        static readonly string[] Tasks = { "Vampires", "Clock", "Painting or trophy" };

        public static readonly Step[] Steps =
        {
            new Step(Clue.Spawn, "Spawn side, as you load in", "Strife", "Essex"),
            new Step(Clue.Main, "Upstairs stone (purple)", "Trophy Room", "Master Bedroom", "Bedroom Hallway"),
            new Step(Clue.MainTask, "Purple stone's task", Tasks),
            new Step(Clue.Coal, "Coal in the Main Hall fireplace?", "Yes", "No"),
            new Step(Clue.CoalBedroom, "Coal in the Master Bedroom fireplace?", "Yes", "No"),
            new Step(Clue.Candle, "Candle holder in the Main Hall?", "Yes", "No"),
            new Step(Clue.Handle, "Shield handle", "East Balcony", "Grand Staircase", "West Balcony"),
            new Step(Clue.Rings, "Atlas rings and dial turns", "#1", "#2", "#3", "#4", "#5", "#6"),
            new Step(Clue.Box, "Starting box", "Dining Room", "Library"),
            new Step(Clue.Library, "Library stone (green)", "Study", "Library, by the bullet table", "Library, box side"),
            new Step(Clue.LibraryTask, "Green stone's task", Tasks),
            new Step(Clue.Window, "Shield window", "Study", "Library, hallway side", "Library, far side"),
            new Step(Clue.Cellar, "Cellar stone (blue)", "Small table", "Crate by the altar"),
            new Step(Clue.CellarTask, "Blue stone's task", Tasks),
            new Step(Clue.AltarPlace, "Extra altar", "Forest Terrace (outside)", "Wine Cellar"),
            new Step(Clue.AltarPerk, "Extra altar's perk, by place in your loadout", "2nd perk", "3rd perk", "4th perk"),
            new Step(Clue.PowerUp, "First power-up", "Insta-Kill", "Double Points", "Nuke", "Bonus Points"),
            new Step(Clue.Gun, "Shield gun", "East Hallway", "Dining Room, by the stairs", "Dining Room, Greenhouse door"),
        };

        // The six layouts as they look from the dials, and how far to turn each dial, left to right.
        static readonly string[][] Turns = { new[] { "-5", "+6", "+5" }, new[] { "+5", "+6", "-5" }, new[] { "+6", "+5", "-5" }, new[] { "+6", "-5", "+5" }, new[] { "-5", "+5", "+6" }, new[] { "+5", "-5", "+6" } };
        static readonly int[][] RingDots =   // the three red dots, right and down from the crystal
        {
            new[] { -52, -55, -2, 147, 77, 113 }, new[] { -122, 25, -52, 33, 0, 46 }, new[] { -50, -54, 5, -22, -43, 121 },
            new[] { -50, 40, -42, 131, 0, 150 }, new[] { -53, -79, -2, 52, 77, 109 }, new[] { -117, 34, -50, 76, 1, 142 },
        };
        static readonly bool[] RingFlat = { false, true, true, true, true, false };     // whether the smallest ring lies flat

        readonly string folder;
        Rolls rolls; string rollsProblem;
        readonly List<Game> games = new List<Game>();
        Timing timing = new Timing();
        Game now;
        int[] marks = Game.Blank();
        int[] order = Enumerable.Range(0, Steps.Length).ToArray();     // the clue cards in the player's order
        int step; volatile int run;                                    // step is a place in that order
        int dragging = -1, dropOn = -1;
        Answer answer;
        volatile KeyPick restartKey = KeyList.All[8];
        readonly KeyPick[] markKeys = new[] { "F2", "F3", "F4", "F5" }.Select(n => KeyList.Mark.Find(k => k.Name == n)).ToArray();
        readonly Key[] setKey = new Key[5];                            // the buttons that set a key: 0 the restart key, 1 to 4 the marking keys
        volatile int binding = -1, bindRun;                            // which of them waits for a key now, and how many times one has
        string note = "";                                              // what setting a key did, until the next mark
        class Before { public int[] Marks; public int Step, Filled; public bool Assumed; }
        readonly Stack<Before> done = new Stack<Before>();             // how it was before each thing the keys did, for going back
        ComboBox assumeBox;                                            // 0 ask, 1 always Strife, 2 always Essex
        bool assumed;                                                  // the spawn mark is that setting, not the player's own
        int filled = -1;                                               // the task the tool filled in from the other two
        readonly Dictionary<int, Label> titles = new Dictionary<int, Label>();
        bool loading;
        volatile bool closing;
        int ringRow = -1;

        readonly Dictionary<int, Key[]> optionButtons = new Dictionary<int, Key[]>();
        readonly Dictionary<int, Panel> stepPanels = new Dictionary<int, Panel>();
        Label keyHint, status, timingLabel, hint, seedLabel, gunTitle;
        Panel odds;
        ComboBox spreadBox;
        Button[] wasHere = new Button[3];

        string PathOf(string name) { return Path.Combine(folder, name); }

        Label Text0(Control on, string t, int x, int y, int w, int h, float size, Color c, bool bold)
        {
            Label l = new Label { Text = t, Left = x, Top = y, Width = w, Height = h, ForeColor = c, BackColor = Color.Transparent, UseMnemonic = false,
                Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel) };
            on.Controls.Add(l);
            return l;
        }
        Key Flat(Control on, string t, int x, int y, int w, int h)
        {
            Key b = new Key { Text = t, Left = x, Top = y, Width = w, Height = h, FlatStyle = FlatStyle.Flat, BackColor = Bg, ForeColor = Ink, UseMnemonic = false, TabStop = false,
                Font = new Font("Segoe UI", 12, FontStyle.Regular, GraphicsUnit.Pixel) };
            b.FlatAppearance.BorderColor = Line;
            on.Controls.Add(b);
            return b;
        }

        public Window(string dataFolder)
        {
            folder = dataFolder;
            Text = "Dead of the Night dig spot finder (BO4)";
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Bg; ForeColor = Ink; DoubleBuffered = true;

            for (int i = 0; i < Steps.Length; i++) AddStep(i);

            int rx = 752, rw = 356;
            Text0(this, "Dig spot", rx, 10, 200, 24, 18, Ink, true);
            odds = new Panel { Left = rx, Top = 38, Width = rw, Height = 332, BackColor = Card, Tag = "move" };
            odds.Paint += PaintOdds;
            Controls.Add(odds);
            status = Text0(this, "", rx, 376, rw, 36, 13, Warn, true);
            hint = Text0(this, "", rx, 412, rw, 34, 12, Dim, false);
            seedLabel = Text0(this, "", rx, 450, rw, 22, 15, Good, true);

            Text0(this, "After digging: where was the part?", rx, 478, rw, 18, 12, Dim, false);
            for (int i = 0; i < 3; i++)
            {
                int spot = i;
                wasHere[i] = Flat(this, "It was " + DigNames[i], rx + i * 120, 498, 114, 30);
                wasHere[i].Click += delegate { SaveGame(spot); };
            }

            Text0(this, "Restart key", rx, 544, 90, 18, 12, Dim, false);
            setKey[0] = SetKey(0, rx, 562, 110, 24);
            Text0(this, "Give or take", rx + 120, 544, 110, 18, 12, Dim, false);
            spreadBox = Drop(new[] { "Auto", "10 ms", "25 ms", "50 ms", "100 ms", "250 ms", "1000 ms" }, rx + 120, 562, 110, 110);
            spreadBox.SelectedIndex = 0;
            Key clear = Flat(this, "Clear marks", rx + 240, 562, 116, 24);
            timingLabel = Text0(this, "", rx, 592, rw, 47, 12, Dim, false);
            Text0(this, "Marking keys", rx, 640, 200, 18, 12, Dim, false);
            for (int i = 0; i < 4; i++) setKey[i + 1] = SetKey(i + 1, rx + i * 90, 659, 86, 24);
            keyHint = Text0(this, "", rx, 686, rw, 34, 11, Dim, false);
            CheckBox top = new CheckBox { Text = "Stay on top", Left = rx, Top = 722, Width = 120, Checked = true, ForeColor = Dim, TabStop = false, Font = new Font("Segoe UI", 12, GraphicsUnit.Pixel) };
            Controls.Add(top);
            Key reset = Flat(this, "Reset clue order", rx, 750, 130, 24);
            Text0(this, "Assume spawn", rx + 136, 754, 94, 18, 11, Dim, false);
            assumeBox = Drop(new[] { "Ask me", "Always Strife", "Always Essex" }, rx + 230, 750, 126, 126);
            assumeBox.SelectedIndex = 0;
            assumeBox.SelectedIndexChanged += delegate
            {
                if (loading) return;
                int c = (int)Clue.Spawn;
                if (assumed || marks[c] < 0) { marks[c] = assumeBox.SelectedIndex - 1; assumed = marks[c] >= 0; if (At(step) >= 0 && Settled((int)Steps[At(step)].Clue)) step = NextOpen(step); }
                SaveSettings(); Changed();
            };
            reset.Click += delegate { order = Enumerable.Range(0, Steps.Length).ToArray(); step = NextOpen(0); ringRow = -1; done.Clear(); Arrange(); SaveSettings(); Changed(); };
            TopMost = true;
            top.CheckedChanged += delegate { TopMost = top.Checked; };

            clear.Click += delegate { Blank(); Changed(); };
            spreadBox.SelectedIndexChanged += delegate { SaveSettings(); Changed(); };

            loading = true; LoadFiles(); loading = false;
            Blank();
            Finish(PathOf("dotn_window.txt"), (t, x, y, w, h) => Flat(this, t, x, y, w, h), (t, x, y, w, h) => Text0(this, t, x, y, w, h, 12, Dim, false));
            Arrange();
            Changed();
        }

        ComboBox Drop(IEnumerable<string> names, int x, int y, int w, int wide)
        {
            ComboBox m = new ComboBox { Left = x, Top = y, Width = w, DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = Line, ForeColor = Ink, TabStop = false,
                Font = new Font("Segoe UI", 12, GraphicsUnit.Pixel), DropDownHeight = 420, DropDownWidth = wide };
            m.Items.AddRange(names.ToArray());
            m.DropDownClosed += delegate { try { BeginInvoke((Action)(() => ActiveControl = null)); } catch (InvalidOperationException) { } };     // else the keys keep changing the list
            Controls.Add(m);
            return m;
        }

        // A left click waits for a key, a right click turns a marking key off.
        Key SetKey(int which, int x, int y, int w, int h)
        {
            Key b = Flat(this, "", x, y, w, h);
            b.Click += delegate { if (binding == which) StopBinding(); else StartBinding(which); };
            b.MouseUp += (o, e) => { if (e.Button == MouseButtons.Right && which > 0) { note = ""; StopBinding(); SetMark(which - 1, KeyList.Mark[0]); } };
            return b;
        }
        void StartBinding(int which)
        {
            note = ""; ActiveControl = null;      // else Space or Enter would press the button again
            bindRun++; binding = which;
            Changed();
        }
        void StopBinding() { if (binding < 0) return; binding = -1; Changed(); }

        // A key came in while a button was waiting. run: which wait it was for.
        void Bound(int run, int vk)
        {
            if (binding < 0 || run != bindRun) return;
            if (vk == 1 || vk == 2)          // a click on one of the buttons is its own business, any other one stops the wait
            {
                if (!setKey.Any(b => b.ClientRectangle.Contains(b.PointToClient(Cursor.Position)))) StopBinding();
                return;
            }
            int which = binding; KeyPick k = KeyList.Single(vk);
            if (k == null) { StopBinding(); return; }
            if (which == 0)
            {
                int taken = Array.FindIndex(markKeys, m => m.Vk == vk);
                if (taken >= 0) note = k.Name + " was marking key " + (taken + 1) + ", so that one is off now. ";
                SetRestart(k);
            }
            else if (vk == restartKey.Vk) note = k.Name + " is already used to restart, so marking key " + which + " stays the same. ";
            else
            {
                int taken = Array.FindIndex(markKeys, m => m.Vk == vk);
                if (taken >= 0 && taken != which - 1) note = k.Name + " was marking key " + (taken + 1) + ", so that one is off now. ";
                SetMark(which - 1, k);
            }
            StopBinding();                   // last, so the new key can't act on this same press
        }
        protected override bool ProcessCmdKey(ref Message m, Keys key) { return binding >= 0 || base.ProcessCmdKey(ref m, key); }
        protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); StopBinding(); }

        // One key does one thing: a key taken from another place turns that one off.
        void SetRestart(KeyPick k)
        {
            restartKey = k;
            for (int i = 0; i < 4; i++) if (markKeys[i].Vk == k.Vk) markKeys[i] = KeyList.Mark[0];
            SaveSettings(); Changed();
        }
        void SetMark(int i, KeyPick k)
        {
            if (markKeys[i] == k) return;
            if (k.Vk != 0 && k.Vk == restartKey.Vk) k = KeyList.Mark[0];
            markKeys[i] = k;
            if (k.Vk != 0) for (int j = 0; j < 4; j++) if (j != i && markKeys[j].Vk == k.Vk) markKeys[j] = KeyList.Mark[0];
            SaveSettings(); Changed();
        }

        void AddStep(int i)
        {
            Step s = Steps[i];
            bool rings = s.Clue == Clue.Rings;
            int h = rings ? 224 : 72;
            Panel p = new Panel { Width = 360, Height = h, BackColor = Card };
            p.Paint += (o, e) => { if (dropOn == i || At(step) == i) using (Pen pen = new Pen(dropOn == i ? Warn : Good, 2)) e.Graphics.DrawRectangle(pen, 1, 1, p.Width - 2, p.Height - 2); };
            Controls.Add(p);
            stepPanels[i] = p;
            Label title = Text0(p, s.Title, 10, 7, 340, 18, 13, Ink, true);
            titles[i] = title;
            if (s.Clue == Clue.Gun) gunTitle = title;
            foreach (Control c in new Control[] { p, title })
            {
                Control on = c;
                on.Cursor = Cursors.SizeAll;
                on.MouseDown += (o, e) => { if (e.Button == MouseButtons.Left) dragging = i; };
                on.MouseMove += (o, e) => { if (dragging == i) DropTarget(CardAt(PointToClient(on.PointToScreen(e.Location)))); };
                on.MouseUp += (o, e) => { int to = dropOn; if (dragging == i) { dragging = -1; DropTarget(-1); if (to >= 0) MoveClue(i, to); } };
            }
            Key[] b = new Key[s.Options.Length];
            for (int k = 0; k < b.Length; k++)
            {
                int option = k, n = b.Length;
                if (rings) { b[k] = Flat(p, "", 8 + (k % 3) * 116, 28 + (k / 3) * 96, 112, 92); b[k].Art = g => PaintRing(g, option); }
                else { int w = 346 / n; b[k] = Flat(p, s.Options[k], 8 + k * w, 28, w - 4, 38); if (n > 3 || s.Options[k].Length > 15) b[k].Font = new Font("Segoe UI", 11, FontStyle.Regular, GraphicsUnit.Pixel); }
                b[k].Cursor = Cursors.Default;
                b[k].Click += delegate { Mark(i, option); };
            }
            optionButtons[i] = b;
        }

        int At(int place) { return place < order.Length ? order[place] : -1; }

        // Two columns of ten rows, left one first. The rings take three rows.
        void Arrange()
        {
            int[] rows = { 0, 0 };
            foreach (int i in order)
            {
                int n = Steps[i].Clue == Clue.Rings ? 3 : 1, column = rows[0] + n <= 10 ? 0 : 1;
                Part p = parts[stepPanels[i]];
                p.R = new Rectangle(12 + column * 370, Bar + 12 + rows[column] * 76, p.R.Width, p.R.Height);
                rows[column] += n;
            }
            Apply();
        }

        int CardAt(Point p) { foreach (KeyValuePair<int, Panel> c in stepPanels) if (c.Value.Bounds.Contains(p)) return c.Key; return -1; }

        void DropTarget(int i)
        {
            if (i == dragging) i = -1;
            if (i == dropOn) return;
            int was = dropOn;
            dropOn = i;
            if (was >= 0) stepPanels[was].Invalidate();
            if (i >= 0) stepPanels[i].Invalidate();
        }

        // The clue takes the other one's place, and those in between shift up or down.
        public void MoveClue(int clue, int to)
        {
            int at = At(step), place = Array.IndexOf(order, to);
            List<int> all = order.ToList();
            all.Remove(clue);
            all.Insert(place, clue);
            order = all.ToArray();
            step = at < 0 ? order.Length : Array.IndexOf(order, at);
            done.Clear();
            Arrange(); SaveSettings(); Changed();
        }

        void PaintRing(Graphics g, int k)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            const float cx = 56, cy = 27, scale = 0.25f;
            Color iron = Color.FromArgb(112, 122, 136);
            using (Pen thick = new Pen(iron, 2.5f)) using (Pen thin = new Pen(iron, 1.5f))
            {
                g.DrawEllipse(thin, cx - 40, cy - 25, 80, 66);
                g.DrawEllipse(thick, cx - 48, cy - 23, 96, 48);
                if (RingFlat[k]) g.DrawEllipse(thin, cx - 34, cy - 12, 68, 25); else g.DrawEllipse(thin, cx - 33, cy - 24, 66, 54);
            }
            using (Brush b = new SolidBrush(Color.FromArgb(150, 215, 250))) g.FillEllipse(b, cx - 3.5f, cy - 7, 7, 14);
            using (Brush b = new SolidBrush(Color.FromArgb(255, 60, 55)))
                for (int i = 0; i < 6; i += 2) g.FillEllipse(b, cx + RingDots[k][i] * scale - 5, cy + RingDots[k][i + 1] * scale - 4, 10, 8);
            using (StringFormat mid = new StringFormat { Alignment = StringAlignment.Center })
            using (Font f = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel)) using (Brush name = new SolidBrush(Color.FromArgb(240, 140, 50))) using (Brush white = new SolidBrush(Ink))
            {
                g.DrawString("#" + (k + 1), f, name, 1, 1);
                for (int i = 0; i < 3; i++) g.DrawString(Turns[k][i], f, white, 22 + i * 34, 73, mid);
            }
        }

        // The three odds, and where the predicted seed puts the other parts.
        void PaintOdds(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.ScaleTransform(K, K);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            bool have = answer != null && answer.Seeds > 0;
            int best = have ? Array.IndexOf(answer.Odds, answer.Odds.Max()) : -1;
            using (Font big = new Font("Segoe UI", 26, FontStyle.Bold, GraphicsUnit.Pixel)) using (Font f = new Font("Segoe UI", 12, GraphicsUnit.Pixel))
            using (Brush ink = new SolidBrush(Ink)) using (Brush dim = new SolidBrush(Dim))
            {
                for (int i = 0; i < 3; i++)
                {
                    int y = 8 + i * 50;
                    double p = have ? answer.Odds[i] : 0;
                    Color c = i != best ? Dim : p >= 0.8 && !answer.Widened ? Good : Warn;
                    using (Brush bar = new SolidBrush(Color.FromArgb(i == best ? 70 : 35, c))) g.FillRectangle(bar, 6, y, (float)(344 * p), 46);
                    using (Brush b = new SolidBrush(c)) { g.DrawString(DigNames[i], big, b, 10, y + 5); g.DrawString(have ? Percent(p) : "--", big, b, 262, y + 5); }
                    g.DrawString(DigPlaces[i], f, i == best ? ink : dim, 46, y + 15);
                }
                using (Pen pen = new Pen(Line, 1)) g.DrawLine(pen, 10, 166, 346, 166);
                g.DrawString("Also from the predicted seed", f, dim, 8, 174);
                using (Font head = new Font("Segoe UI", 13, FontStyle.Bold, GraphicsUnit.Pixel))
                    for (int i = 0; i < 3; i++)
                    {
                        int y = 198 + i * 43, at = have ? rolls.Extra(unchecked((uint)answer.Best), i) : -1;
                        double p = at >= 0 ? answer.Extras[i][at] : 0;
                        bool seen = i == 2 && marks[(int)Clue.Gun] >= 0;       // marked, so not a prediction any more
                        Color c = at < 0 || answer.Count > 50 ? Dim : p >= 0.8 && !answer.Widened ? Good : Warn;
                        string where = i == 0 ? "Sulfur (Greenhouse Laboratory)" : i == 1 ? "Poo (Cemetery)" : "Shield gun";
                        g.DrawString(where, f, dim, 8, y);
                        using (Brush b = new SolidBrush(c))
                        {
                            g.DrawString(at < 0 ? "--" : ExtraPlaces[i][at], head, b, 8, y + 16);
                            if (at >= 0) g.DrawString(seen ? "marked" : Percent(p), head, b, 290, y + 16);
                        }
                    }
            }
        }

        static string Percent(double p) { return p > 0.99 && p < 1 ? "99%" : p > 0 && p < 0.01 ? "<1%" : Math.Round(p * 100) + "%"; }

        // rolls.txt next to the tool, or the copy inside the .exe.
        string[] RollLines()
        {
            if (!File.Exists(PathOf("rolls.txt")))
                using (Stream inside = typeof(Window).Assembly.GetManifestResourceStream("rolls.txt"))
                    if (inside != null) using (StreamReader r = new StreamReader(inside)) return r.ReadToEnd().Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
            return File.ReadAllLines(PathOf("rolls.txt"));
        }

        void LoadFiles()
        {
            try { rolls = Rolls.Read(RollLines()); }
            catch (FileNotFoundException) { rollsProblem = "rolls.txt is missing. It belongs in the same folder as this tool."; }
            catch (Exception e) { rollsProblem = e.Message; }
            if (File.Exists(PathOf("dotn_settings.txt")))
            {
                string[] p = File.ReadAllText(PathOf("dotn_settings.txt")).Split(';'); int a, b;
                if (!p[0].StartsWith("vk")) p = OldSettings(p);
                KeyPick was = int.TryParse(p[0].Substring(2), out a) ? KeyList.Single(a) : null;
                if (was != null) SetRestart(was);
                if (p.Length >= 2 && int.TryParse(p[1], out b) && b >= 0 && b < spreadBox.Items.Count) spreadBox.SelectedIndex = b;
                if (p.Length >= 5)
                {
                    string[] n = p[4].Trim().Split(',');
                    for (int i = 0; i < 4 && i < n.Length; i++) { KeyPick k = KeyList.Mark.Find(x => x.Name == n[i]); if (k != null) SetMark(i, k); }
                }
                if (p.Length >= 6 && int.TryParse(p[5], out a) && a >= 0 && a < 3) assumeBox.SelectedIndex = a;
                if (p.Length >= 3)
                {
                    if (!p[2].Contains("CoalBedroom")) p[2] = p[2].Replace("Coal", "Coal,CoalBedroom");     // saved when coal was one clue
                    int[] o = p[2].Trim().Split(',').Select(x => Array.FindIndex(Steps, q => q.Clue.ToString() == x)).ToArray();
                    if (p.Length < 4) o = o.Where(x => x < 0 || Steps[x].Clue != Clue.Gun).Concat(o.Where(x => x >= 0 && Steps[x].Clue == Clue.Gun)).ToArray();     // saved before the gun went last
                    if (o.Length == Steps.Length && o.Distinct().Count() == o.Length && !o.Contains(-1)) order = o;
                }
            }
            if (File.Exists(PathOf("dotn_games.txt")))
                foreach (string line in File.ReadAllLines(PathOf("dotn_games.txt")))
                    try { Game g = Game.Parse(line); if (g != null) games.Add(g); } catch (Exception) { }
            for (int i = 0; i < 4; i++) if (markKeys[i].Vk == restartKey.Vk) SetMark(i, KeyList.Mark[0]);
            Learn(games.Skip(Math.Max(0, games.Count - 12)).ToList());
        }

        // Older files start with the key's place in the list, which had 9 more entries after Enter, and have one more field.
        static string[] OldSettings(string[] p)
        {
            int at;
            if (!int.TryParse(p[0], out at)) at = 8;
            if (at > 12 && at < 22 && (p.Length < 8 || !int.TryParse(p[7], out at) || (at > 12 && at < 22))) at = 8;
            if (at >= 22) at -= 9;
            if (at < 0 || at >= KeyList.All.Count) at = 8;
            return new[] { "vk" + KeyList.All[at].Vk }.Concat(p.Where((x, i) => i > 0 && i != 2)).ToArray();
        }

        void SaveSettings() { if (loading) return; try { File.WriteAllText(PathOf("dotn_settings.txt"), "vk" + restartKey.Vk + ";" + spreadBox.SelectedIndex + ";" + string.Join(",", order.Select(i => Steps[i].Clue.ToString())) + ";gunlast;" + string.Join(",", markKeys.Select(k => k.Name)) + ";" + assumeBox.SelectedIndex); } catch (IOException) { } }

        void Learn(List<Game> fresh)
        {
            if (rolls == null) return;
            foreach (Game g in fresh) if (g.Delays == null) g.Delays = Solver.Delays(rolls, g);
            timing = Timing.Learn(games, rolls);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (Environment.OSVersion.Platform != PlatformID.Win32NT) return;
            timeBeginPeriod(1);
            Thread t = new Thread(WatchKeys) { IsBackground = true, Priority = ThreadPriority.Highest };
            t.Start();
        }
        protected override void OnFormClosing(FormClosingEventArgs e) { closing = true; base.OnFormClosing(e); }

        static Func<int, bool> state = vk => (GetAsyncKeyState(vk) & 0x8000) != 0;
        static bool Down(int vk) { return vk != 0 && state(vk); }

        // Checks only the restart key and the four marking keys, about every millisecond.
        // While a button waits for a key it looks at every key instead, and none of them restarts or marks anything.
        void WatchKeys()
        {
            bool was = true, undone = false;
            long second = Stopwatch.Frequency; KeyPick last = null;
            long[] held = new long[4]; bool[] down = { true, true, true, true };
            int[] any = new[] { 1, 2, 27 }.Concat(KeyList.All.Select(x => x.Vk)).ToArray();
            bool[] before = new bool[any.Length]; int run = 0; bool bound = false, waiting = false;
            while (!closing)
            {
                if (binding >= 0)
                {
                    int now1 = bindRun;
                    if (now1 != run || !waiting) { run = now1; bound = false; waiting = true; for (int i = 0; i < any.Length; i++) before[i] = true; }     // a key that's still down from before doesn't count
                    for (int i = 0; i < any.Length; i++)
                    {
                        bool h = Down(any[i]); int vk = any[i], r = run;
                        if (h && !before[i] && !bound) { bound = vk > 2; Post(() => Bound(r, vk)); }
                        before[i] = h;
                    }
                    Thread.Sleep(1);
                    continue;
                }
                if (waiting) { waiting = false; was = true; for (int i = 0; i < 4; i++) { down[i] = true; held[i] = 0; } }      // the key that was just set does nothing until it's pressed again
                KeyPick k = restartKey;
                if (k != last) { last = k; was = true; }
                bool d = Down(k.Vk);
                long t = Stopwatch.GetTimestamp();
                if (d && !was) { long at = t; Post(() => Restarted(at)); }
                was = d;
                for (int i = 0; i < 4; i++)
                {
                    bool h = Down(markKeys[i].Vk); int n = i;
                    t = Stopwatch.GetTimestamp();
                    if (h && !down[i]) { held[i] = t; undone = i == 3 ? false : undone; if (i < 3) Post(() => MarkKey(n)); }
                    else if (i == 3 && h && !undone && held[3] > 0 && t - held[3] >= second / 2) { undone = true; Post(Undo); }
                    else if (i == 3 && !h && down[3] && !undone && held[3] > 0) Post(() => MarkKey(3));
                    down[i] = h;
                }
                Thread.Sleep(1);
            }
        }
        void Post(Action a) { try { BeginInvoke(a); } catch (InvalidOperationException) { } }

        // No marks, except the spawn side if it's always taken as one.
        void Blank()
        {
            note = "";
            marks = Game.Blank(); filled = -1; ringRow = -1; done.Clear();
            marks[(int)Clue.Spawn] = assumeBox.SelectedIndex - 1;
            assumed = assumeBox.SelectedIndex > 0;
            step = NextOpen(0);
        }
        // The first place from here on with a clue that still needs a mark.
        int NextOpen(int from) { while (from < Steps.Length && Settled((int)Steps[order[from]].Clue)) from++; return from; }

        public void Restarted(long t)
        {
            now = new Game { Press = t, Marks = marks };
            answer = null;
            // One line for every restart: the clock at the key press, and the time.
            try { File.AppendAllText(PathOf("dotn_presses.txt"), t + ";" + DateTime.Now.ToString("s") + Environment.NewLine); } catch (IOException) { }
            Blank();
            Changed();
        }

        // Key 1 to 4 (0 to 3 here) for the outlined clue. Key 4 skips it, unless the clue has a fourth option.
        void MarkKey(int k)
        {
            note = "";
            int i = At(step);
            if (i < 0) return;
            int c = (int)Steps[i].Clue, value = k;
            if (Steps[i].Clue == Clue.Rings && k < 3)
            {
                if (ringRow < 0) { ringRow = k; Changed(); return; }
                if (k > 1) return;
                value = ringRow + 3 * k;
            }
            else if (k >= Steps[i].Options.Length && k < 3) return;
            bool skip = k == 3 && (Steps[i].Clue == Clue.Rings || Steps[i].Options.Length < 4);
            done.Push(new Before { Marks = (int[])marks.Clone(), Step = step, Filled = filled, Assumed = assumed });
            if (skip) { step = NextOpen(step + 1); ringRow = -1; Changed(); return; }
            if (marks[c] == value && !Guessed(c)) marks[c] = -1;            // the key sets a mark, it never takes one away
            Mark(i, value);
        }

        // Holding key 4 takes back the last thing a key did.
        void Undo()
        {
            note = "";
            if (ringRow >= 0) { ringRow = -1; Changed(); return; }
            if (done.Count == 0)
            {
                if (!assumed) return;
                step = Array.FindIndex(order, i => Steps[i].Clue == Clue.Spawn);      // so the keys can put a wrong spawn side right
            }
            else { Before d = done.Pop(); marks = d.Marks; step = d.Step; filled = d.Filled; assumed = d.Assumed; }
            Changed();
        }

        static readonly int[] TaskClues = { (int)Clue.MainTask, (int)Clue.LibraryTask, (int)Clue.CellarTask };
        // Marked by the tool itself: the spawn side it assumes, or the last task.
        bool Guessed(int c) { return c == filled || (assumed && c == (int)Clue.Spawn); }

        // Every stone has a different task, so two of them give the third. just: the one that was marked now.
        void FillTask(int just)
        {
            if (filled >= 0) { if (filled != just) marks[filled] = -1; filled = -1; }
            foreach (int c in TaskClues) if (c != just && marks[just] >= 0 && marks[c] == marks[just]) marks[c] = -1;      // two can't be the same: the newest counts
            int[] open = TaskClues.Where(c => marks[c] < 0).ToArray();
            if (open.Length != 1) return;
            filled = open[0];
            marks[filled] = 3 - TaskClues.Where(c => c != filled).Sum(c => marks[c]);
        }

        static int OtherCoal(int c) { return c == (int)Clue.Coal ? (int)Clue.CoalBedroom : c == (int)Clue.CoalBedroom ? (int)Clue.Coal : -1; }
        // Marked, or already answered by a yes for the other fireplace.
        bool Settled(int c) { int other = OtherCoal(c); return marks[c] >= 0 || (other >= 0 && marks[other] == 0); }

        public void Mark(int i, int value)
        {
            note = "";
            int c = (int)Steps[i].Clue;
            // A second click takes the mark away. If the tool filled it in, a click on it makes it the player's own.
            marks[c] = marks[c] == value && !Guessed(c) ? -1 : value;
            if (c == (int)Clue.Spawn) assumed = false;
            // The coal is in one place only, so a yes for one fireplace takes back a yes for the other.
            int other = OtherCoal(c);
            if (other >= 0 && marks[c] == 0 && marks[other] == 0) marks[other] = -1;
            if (TaskClues.Contains(c)) FillTask(c);
            if (marks[c] >= 0) step = NextOpen(Array.IndexOf(order, i) + 1);
            ringRow = -1;
            Changed();
        }

        void SaveGame(int spot)
        {
            if (now == null || rolls == null || now.Dig >= 0) return;
            now.Marks = marks; now.Dig = spot;
            try { File.AppendAllText(PathOf("dotn_games.txt"), now.Line() + Environment.NewLine); }
            catch (IOException e) { status.Text = "Could not save: " + e.Message; return; }
            games.Add(now);
            Learn(new List<Game> { now });
            Changed();
        }

        string TimingFrom()
        {
            int n = timing.Games;
            string s = n == 0 ? "This is the default. Each marked game you save adjusts it." : n < Timing.Enough ? "Based on " + n + " of " + Timing.Enough + " games, the rest is the default." : "Based on your last " + n + " games.";
            return timing.Unclear > 0 && n < Timing.Enough ? s + " Not used: " + timing.Unclear + "." : s;
        }

        double Half()
        {
            if (spreadBox.SelectedIndex <= 0 || !timing.Known) return timing.Half;
            return double.Parse(spreadBox.Text.Split(' ')[0], CultureInfo.InvariantCulture);
        }

        void Changed()
        {
            for (int i = 0; i < Steps.Length; i++)
            {
                int m = marks[(int)Steps[i].Clue];
                bool known = rolls == null || rolls.Has(Steps[i].Clue);
                for (int k = 0; k < optionButtons[i].Length; k++)
                {
                    bool on = m == k, half = i == At(step) && ringRow >= 0 && k % 3 == ringRow;
                    bool guess = on && Guessed((int)Steps[i].Clue);
                    optionButtons[i][k].BackColor = guess ? Color.FromArgb(40, 62, 100) : on ? Pick : half ? Line : Bg;
                    optionButtons[i][k].FlatAppearance.BorderColor = guess ? Color.FromArgb(120, 165, 240) : Line;
                    optionButtons[i][k].Enabled = known;
                }
                if (Steps[i].Clue != Clue.Gun) titles[i].Text = Steps[i].Title + (!Guessed((int)Steps[i].Clue) ? "" : Steps[i].Clue == Clue.Spawn ? " (assumed)" : " (filled in from the other two)");
                bool rings = Steps[i].Clue == Clue.Rings;
                for (int k = 0; k < optionButtons[i].Length; k++)
                {
                    int key = rings ? (ringRow < 0 ? (k < 3 ? k : -1) : k % 3 == ringRow ? k / 3 : -1) : k;
                    optionButtons[i][k].Corner = i == At(step) && key >= 0 && key < 4 ? KeyList.Short(markKeys[key]) : "";
                }
                stepPanels[i].Invalidate();
            }
            keyHint.Text = binding == 0 ? "Press a key or mouse button 3, 4 or 5 for your restart key. Esc cancels."
                : binding > 0 ? "Press a key or mouse button 3, 4 or 5 for marking key " + binding + ". Esc cancels. Right-click the button to turn that key off." : note != "" ? note : KeyHint();
            for (int i = 0; i < 5; i++)
            {
                setKey[i].Text = binding == i ? "Press a key" : i > 0 ? markKeys[i - 1].Name : restartKey.Name;
                setKey[i].BackColor = binding == i ? Pick : Bg;
            }
            timingLabel.Text = !timing.Known
                ? "Timing not learned yet: searching the first 0.4 seconds, then wider if nothing fits. Give or take unlocks after about 5 fully marked games where you click \"It was\"."
                : string.Format("The game takes its seed {0:0} ms after your key, give or take {1:0}.", timing.Center, Half()) + " " + TimingFrom();
            spreadBox.Enabled = timing.Known;
            foreach (Button b in wasHere) b.Enabled = now != null && now.Dig < 0 && rolls != null;
            ShowGun();
            if (rolls == null || now == null || now.Dig >= 0) seedLabel.Text = "";
            if (rolls == null) { answer = null; Show0(rollsProblem, Warn, "You can look around, but it can't work out the dig spot yet."); return; }
            if (now == null) { answer = null; Show0("Press your restart key as you restart the map.", Ink, "Then mark what you see. Any order works, and you can skip clues."); return; }
            if (now.Dig >= 0) { Show0("Saved. Restart for the next game.", Good, ""); return; }

            int me = ++run; int[] m2 = (int[])marks.Clone(); long press = now.Press; Timing time = timing; double h = Half(); Rolls r = rolls;
            TaskScheduler ui = TaskScheduler.FromCurrentSynchronizationContext();
            Task.Factory.StartNew(() => me != run ? null : Solver.FindWidening(r, press, m2, time, h)).ContinueWith(done =>
            {
                if (me != run) return;
                if (done.IsFaulted) { Show0("The search failed: " + done.Exception.InnerException.Message, Warn, ""); return; }
                answer = done.Result;
                Report();
            }, ui);
        }

        string KeyHint()
        {
            int i = At(step); string four = markKeys[3].Vk == 0 ? "" : KeyList.Short(markKeys[3]);
            string back = four == "" ? "" : " Hold " + four + " to go back.";
            if (i < 0) return "Every clue is done." + back + " Drag a clue by its title to move it.";
            bool rings = Steps[i].Clue == Clue.Rings;
            string t = rings ? (ringRow < 0 ? "Rings: first the column." : "Rings: now top or bottom.") : "The outlined clue shows its keys.";
            if (four != "") t += rings || Steps[i].Options.Length < 4 ? " " + four + " skips it." : " " + four + " is its fourth option.";
            return t + back + " Drag a clue by its title to move it.";
        }

        // Lights up the gun's likely spot. It isn't a mark, so it never counts as a clue or gets saved.
        void ShowGun()
        {
            int gun = Array.FindIndex(Steps, x => x.Clue == Clue.Gun), mark = marks[(int)Clue.Gun], at = -1;
            if (mark < 0 && rolls != null && now != null && now.Dig < 0 && answer != null && answer.Count > 0)
            {
                at = rolls.Extra(unchecked((uint)answer.Best), 2);
                if (at >= 0 && answer.Extras[2][at] < 0.8) at = -1;
            }
            gunTitle.Text = at >= 0 ? "Shield gun (predicted, mark it if it's wrong)" : "Shield gun";
            for (int k = 0; k < 3; k++)
            {
                optionButtons[gun][k].BackColor = mark == k ? Pick : at == k ? Color.FromArgb(38, 84, 58) : Bg;
                optionButtons[gun][k].FlatAppearance.BorderColor = at == k ? Good : Line;
            }
        }

        void Report()
        {
            ShowGun();
            seedLabel.Text = "";
            if (answer.Seeds <= 0) { Show0("Nothing fits. One mark is wrong, or the game took its seed more than a second after your key.", Warn, "Check your marks. If they're right, save the game with \"It was\" and tell Claude."); return; }
            int best = Array.IndexOf(answer.Odds, answer.Odds.Max());
            double p = answer.Odds[best];
            string seeds = answer.Count > 1 ? answer.Count.ToString("N0") + " seeds fit" : "One seed fits";
            seedLabel.Text = "Predicted seed " + SeedText(unchecked((uint)answer.Best)) + string.Format(CultureInfo.InvariantCulture, " at {0:0.0} ms", (answer.Best - now.Press) * 1000.0 / Stopwatch.Frequency);
            seedLabel.ForeColor = answer.Widened ? Warn : answer.Count == 1 ? Good : answer.Count <= 5 ? Ink : Dim;
            if (answer.Widened)
            {
                Show0(p >= 0.5 ? "Maybe " + DigNames[best] + ". Check your marks." : "Check your marks.", Warn,
                    string.Format("Nothing fit at the usual delay, so it searched {0:0} to {1:0} ms after your key. {2}.", answer.FromMs, answer.ToMs, seeds));
                return;
            }
            if (p >= 0.8) Show0("Dig at " + DigNames[best] + ": " + DigPlaces[best].ToLowerInvariant() + ".", Good, seeds + ".");
            else if (p >= 0.5) Show0("Probably " + DigNames[best] + ". More clues would settle it.", Warn, seeds + ".");
            else Show0("Too early to say. Keep marking.", Ink, seeds + ".");
        }

        // Two groups of four, so it is easier to read.
        public static string SeedText(uint s) { return (s >> 16).ToString("X4") + " " + (s & 0xFFFF).ToString("X4"); }

        void Show0(string text, Color c, string small) { status.Text = text; status.ForeColor = c; hint.Text = small; odds.Invalidate(); }

        public static void Start(string folder)
        {
            Application.EnableVisualStyles();
            Application.Run(new Window(folder));
        }
    }
}
