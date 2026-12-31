// Buried: its names and every roll the tool uses, in the order in which the game makes them.
// Where the roll positions come from: the order of the random calls in the map's scripts, compared with
// logged loads of the real game. Confirmed in the game, except where the box goes after a teddy.

using System;
using System.Linq;

public static class Core {
    public static int M;   // which map: 0 = Buried, 1 = Die Rise, 2 and up = the ones in the Maps folder
    public static bool DR { get { return M == 1; } set { M = value ? 1 : 0; } }
    public static readonly string[] BoxSpots =
        { "Gunshop", "Courthouse", "Tunnels", "Jail", "Maze (back)", "Maze (front)", "START" };
    public static readonly string[] Pow = { "Nuke", "Insta-Kill", "Max Ammo", "Double Points", "Carpenter", "Fire Sale",
        "free perk", "random weapon", "insta upgrade", "teller bag" };
    public static readonly string[] Droppable = { "Nuke", "Insta-Kill", "Max Ammo", "Double Points" };

    // what the first drop can be. The game walks the deck and skips what can't drop then: Carpenter unless 5 windows are open,
    // Fire Sale until the box has moved, and always the four that zombies never drop. A skipped one is used up until the next
    // shuffle, so the order of the usual four stays the same. The page only offers those four; the last two are for older runs
    public static readonly string[] FirstDrops = { "Max Ammo", "Insta-Kill", "Nuke", "Double Points", "Carpenter", "Fire Sale" };
    public static readonly string[] SignNames = { "Lunger", "Consumption", "Bone", "Ground", "Dry" };
    public static readonly string[] MazeNames =
        { "A (1-2-3-4)", "B (5-6-7-8-9)", "C (1-10-6-4-11)", "D (1-3-4-12)", "E (5-6-12-13)", "F (4-6-14)" };
    public static readonly int[][] Spawns =
        { new[]{-2413,-758,135}, new[]{-3120,22,309}, new[]{-2384,1,240}, new[]{-2585,-769,125}, new[]{-3062,-582,37},
        new[]{-2854,-774,105}, new[]{-3034,-781,61}, new[]{-3080,-166,300}, new[]{-2385,-579,167}, new[]{-2376,-324,154} };
    // the start the Buried page takes for granted: spawns 2, 5, 6, 7 and 8, one bit each. Keys: in the order of the marking keys
    public const int Take = 1 << 1 | 1 << 4 | 1 << 5 | 1 << 6 | 1 << 7;
    public static readonly int[] KeySpawns = { 1, 7, 4, 6, 5 };
    static readonly int[] SpawnSide = { 2, 1, 1, 2, 2, 2, 2, 1, 1, 1 };
    public static readonly string[] Chars = { "Russman", "Stuhlinger", "Misty", "Marlton" };

    // every roll made while the map loads; the seed is the PC uptime in milliseconds
    public static SeedInfo Load(uint T) {
        var g = new Rng(T);
        var s = new SeedInfo { T = T };
        g.Raw();
        s.Box = g.Shuffle(BoxSpots);
        g.Skip(6);
        s.Deck = g.Shuffle(g.Shuffle(Pow));
        s.Maze = g.Shuffle(new[] { 0, 1, 2, 3, 4, 5 });
        int[] k = g.Shuffle(new[] { 4, 3, 2, 1, 0 });
        // Signs: Richtofen's side. Both sides share the first one of the shuffle
        s.Signs = new[] { SignNames[k[3]], SignNames[k[4]], SignNames[k[0]] };
        s.Maxis = new[] { SignNames[k[0]], SignNames[k[1]], SignNames[k[2]] };
        s.Vox = g.R(2, 6);
        g.Skip(3);
        s.AfterLoad = new Rng(g);
        return s;
    }

    // your spawn and character; ticks = background rolls between loading and joining (0 on a quick restart)
    public static Rng Begin(SeedInfo s, int ticks) {
        var g = new Rng(s.AfterLoad);
        g.Skip(ticks + 2);
        int[] o = g.Shuffle(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 });
        int side = g.I(100) > 50 ? 1 : 2;
        s.Spawn = o.First(x => SpawnSide[x] == side);
        s.Char = g.Shuffle(new[] { 0, 1, 2, 3 })[0];
        s.Ticks = ticks;
        return g;
    }
}
