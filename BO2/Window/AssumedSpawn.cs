// The setting that assumes a spawn.

using System;
using System.Linq;

public partial class Helper {
    // ---- an assumed spawn: which spots count when you haven't marked one. It is never saved with a run
    int[] assume = new int[Files.Length];
    int TakenSpawn { get { return hasPress && !spawnOff && map.Marks == 0 ? assume[Core.M] : 0; } }

    static int End(int k) {
        var p = Def.Panes[k].Value;
        return Enumerable.Range(0, Def.Spawns.Length).Where(i => Def.Spawns[i][0] >= p[0] && Def.Spawns[i][0] <= p[2])
            .Sum(i => 1 << i);
    }

    static int[] Choices {
        get {
            return new[] { 0 }.Concat(Enumerable.Range(0, Def.Spawns.Length).Select(i => 1 << i))
                .Concat(Enumerable.Range(0, Def.Panes.Count).Select(End)).ToArray();
        }
    }

    static string SpotName(int mask) {
        int n = Def.Spawns.Length;
        for (int i = 0; i < n; i++)
            if (mask == 1 << i) return "spawn " + (i + 1);
        for (int k = 0; k < Def.Panes.Count; k++)
            if (mask == End(k)) return "the " + Def.Panes[k].Key;
        return "your spawn";
    }

    // it only counts if a usual delay fits with it. Otherwise you most likely spawned somewhere else
    Seen WithSpawn(Seen s) {
        spawnUsed = spawnMiss = false;
        if (TakenSpawn == 0) return s;
        var q = s.Copy();
        q.Spawns = TakenSpawn;
        spawnUsed = Seeds(q, 0, from, to).Length > 0;
        spawnMiss = !spawnUsed;
        return spawnUsed ? q : s;
    }

    void ShowAssume() {
        var sm = map as SpawnMap;
        if (sm != null) sm.Assumed = spawnUsed ? TakenSpawn : 0;
        if (assumeC == null) return;
        bool was = filling;
        filling = true;
        assumeC.SelectedIndex = Math.Max(0, Array.IndexOf(Choices, assume[Core.M]));
        filling = was;
        tSpawnOff.Visible = hasPress && !spawnOff && assume[Core.M] != 0 && !map.Any;
        string n = SpotName(assume[Core.M]);
        lAssume.ForeColor = spawnMiss ? orange : spawnUsed ? Pal.Guess : Pal.Dim;
        lAssume.Text = assume[Core.M] == 0 ? "With this on, you only mark your character." : !hasPress
            ? "After a restart, only mark your character." : map.Any ? "You marked your spawn, so that counts." : spawnOff
            ? "Not used this game. Mark your spawn." : spawnMiss ? "Doesn't fit this game, so it isn't used. Mark your spawn."
            : "Taking " + n + ". Somewhere else? Click it on the map.";
    }

    string SpawnDoubt {
        get {
            return spawnMiss ? "Your assumed spawn doesn't fit this game. Mark where you are." : !spawnUsed ? "" : chr < 0
                ? "Next: mark who you are." : "Right only if you are at " + SpotName(TakenSpawn) + ".";
        }
    }
}
