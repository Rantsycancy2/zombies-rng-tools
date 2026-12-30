// What one seed gives on Buried or Die Rise.

using System;
using System.Collections.Generic;
using System.Linq;

public class SeedInfo {
    public uint T;
    public string[] Box, Deck, Signs;
    public int[] Maze, Parts;
    public string[] Tower;
    public KeyValuePair<string, string>[] Lifts;
    public int Vox, Spawn, Char, Ticks, Leaper, Lift;
    public Rng AfterLoad;
    public string[] Drops { get { return Deck.Where(d => Core.Droppable.Contains(d)).ToArray(); } }
    public int MaxAmmo { get { return Array.IndexOf(Drops, "Max Ammo") + 1; } }
}
