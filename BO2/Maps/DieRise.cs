// Die Rise: its names and every roll the tool uses, in the order in which the game makes them.
// Where the roll positions come from: the order of the random calls in the map's scripts, compared with
// logged loads of the real game.

using System;
using System.Collections.Generic;
using System.Linq;

// ---- the same for Die Rise ----
public static class Rise {
    static readonly string[] Pow = { "Nuke", "Insta-Kill", "Max Ammo", "Double Points", "Carpenter", "free perk",
        "insta upgrade" };
    public static readonly string[] Legs = { "North", "South", "East", "West" };
    public static readonly int[][] Spawns =
        { new[]{1423,1291,270}, new[]{1709,1159,263}, new[]{1381,1373,270}, new[]{1667,1373,245}, new[]{1783,1237,228},
        new[]{1783,1153,230}, new[]{1337,1417,285}, new[]{1333,1329,260}, new[]{1523,1275,287}, new[]{1519,1545,270},
        new[]{1596,1320,270}, new[]{1391,1529,290}, new[]{1327,1491,296}, new[]{1587,1259,260}, new[]{1455,1549,270},
        new[]{1547,1473,270}, new[]{1599,1425,270}, new[]{1331,1551,280}, new[]{1659,1265,240} };
    public static readonly int[] Side = { 2, 2, 2, 2, 2, 2, 2, 2, 1, 2, 2, 2, 1, 1, 2, 2, 2, 1, 2 };
    public static readonly string[] PartNames = { "Door", "Bellows", "Compressor", "Whistle", "CO2", "Cooker", "Handle" };
    public static readonly string[][] Spots =
        { new[]{ "spawn room by the door", "back room left wall" }, new[]{ "back room", "spawn on the stairs" },
        new[]{ "spawn room by the lift", "back room far corner" }, new[]{ "M14 room at escalator", "spawn room at Olympia" },
        new[]{ "power floor", "floor below" }, new[]{ "power floor", "floor below" }, new[]{ "floor below", "power floor" } };
    public static readonly int[][] SpotXY =
        { new[]{1522,1593}, new[]{1562,1976}, new[]{1780,1874}, new[]{1560,1683}, new[]{1449,1200}, new[]{2101,2144},
        new[]{2036,1482}, new[]{1727,1305} };
    public static readonly string[] BoxSpots = { "box room under spawn", "blue building", "START" };

    public static SeedInfo Load(uint T) {
        var g = new Rng(T);
        var s = new SeedInfo { T = T, Signs = new string[0] };
        g.Skip(2);
        string[] big = g.Shuffle(new[] { "Mule Kick", "Juggernog", "Double Tap", "Pack-a-Punch" }),
            near = g.Shuffle(new[] { "spawn room", "back room" }),
            far = g.Shuffle(new[] { "by the power switch", "pair at the build table, left", "pair at the build table, right",
            "by the 870" });
        s.Lifts = big.Select((p, i) => new KeyValuePair<string, string>(p, far[i]))
            .OrderBy(p => p.Key == "Pack-a-Punch" ? 0 : p.Key == "Juggernog" ? 1 : p.Key == "Double Tap" ? 2 : 3)
            .Concat(new[] { new KeyValuePair<string, string>("Who's Who", near[0]), new KeyValuePair<string,
            string>("Speed Cola", near[1]), new KeyValuePair<string, string>("Quick Revive", "M14 room") }).ToArray();
        s.Box = g.Shuffle(BoxSpots);
        g.Skip(2);
        s.Deck = g.Shuffle(g.Shuffle(Pow));
        s.Leaper = 5 + g.I(3);
        g.Skip(3);
        s.Tower = g.Shuffle(Legs);
        g.Skip(15);
        s.AfterLoad = new Rng(g);
        return s;
    }

    // spawn, character and then the seven movable parts
    public static Rng Begin(SeedInfo s, int ticks) {
        var g = new Rng(s.AfterLoad);
        g.Skip(ticks + 2);
        int[] o = g.Shuffle(Enumerable.Range(0, 19).ToArray());
        int side = g.I(100) > 50 ? 1 : 2;
        s.Spawn = o.First(x => Side[x] == side);
        s.Char = g.Shuffle(new[] { 0, 1, 2, 3 })[0];
        s.Ticks = ticks;
        s.Parts = new int[7];
        g.Skip(2);
        for (int i = 0; i < 7; i++) s.Parts[i] = g.I(2);
        // seconds on the timer when the spawn room lift first moves (0:23 and 0:29 in the real game, as predicted)
        var h = new Rng(g);
        h.Skip(5);
        s.Lift = h.R(15, 25) + 6;
        return g;
    }

    // the Sliquifier parts that move and are on the power floor this time (the foot pedal is always there and isn't counted)
    public static string[] OnPower(SeedInfo s) {
        return new[] { 4, 5, 6 }.Where(i => Spots[i][s.Parts[i]] == "power floor").Select(i => PartNames[i]).ToArray();
    }
}
