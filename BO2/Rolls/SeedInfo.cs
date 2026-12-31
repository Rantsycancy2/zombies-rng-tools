// What one seed gives on Buried or Die Rise.

using System;
using System.Collections.Generic;
using System.Linq;

public class SeedInfo {
    public uint T;
    public string[] Box, Deck, Signs, Maxis;
    public int[] Maze, Parts;
    public string[] Tower;
    public KeyValuePair<string, string>[] Lifts;
    public int Vox, Spawn, Char, Ticks, Leaper, Lift;
    public Rng AfterLoad;
    public string[] Drops { get { return Deck.Where(d => Core.Droppable.Contains(d)).ToArray(); } }
    // the same with Carpenter at its place in quotes, because it seldom drops. It has no number and doesn't count
    public string[] Shown {
        get { return Deck.Where(d => Core.Droppable.Contains(d) || d == "Carpenter").Select(d => d == "Carpenter" ? "\"Carpenter\"" : d).ToArray(); }
    }
    public int MaxAmmo { get { return Array.IndexOf(Drops, "Max Ammo") + 1; } }
}
