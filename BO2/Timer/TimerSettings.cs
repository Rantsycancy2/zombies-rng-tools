// Reading and writing buried_rng_timer.txt, next to the program.

using System;
using System.IO;
using System.Linq;

public partial class Helper {
    string TimerFile {
        get {
            return DataFile.EndsWith("_delay.txt") ? DataFile.Substring(0, DataFile.Length - 10) + "_timer.txt" : DataFile
                + ".timer";
        }
    }

    void LoadTimer() {
        if (timerRead) return;
        timerRead = true;
        try {
            if (File.Exists(TimerFile))
                foreach (var l in File.ReadAllLines(TimerFile)) {
                    int v;
                    var g = Goal.Parse(l);
                    if (g != null)
                        goals[g.New > 1 ? g.New : g.Rise ? 1 : 0] = g;
                    else if (l.StartsWith("open ")) {
                        if ((v = Array.IndexOf(Files, l.Substring(5))) >= 0) open[v] = true;
                    } else if (l == "sound off")
                        sound = false;
                    else if (l == "rule off")
                        withRule = false;
                    else if (l.StartsWith("within ")) {
                        var q = l.Split(' ');
                        int i = Array.IndexOf(Files, q[1]);
                        if (i >= 0 && q.Length == 3 && int.TryParse(q[2], out v) && Widths.Contains(v)) within[i] = v;
                    } else if (l.StartsWith("press ") && int.TryParse(l.Substring(6), out v) && Math.Abs(v) <= 250) habit.Add(v);
                }
        } catch {
        }
    }

    void SaveTimer() {
        try {
            File.WriteAllLines(TimerFile, goals.Where(g => g.New < 2 || !g.Empty).Select(g => g.ToString())
                .Concat(Files.Where((x, i) => open[i]).Select(x => "open " + x))
                .Concat(new[] { sound ? "" : "sound off", withRule ? "" : "rule off" }.Where(x => x != ""))
                .Concat(Files.Select((x, i) => within[i] > 0 ? "within " + x + " " + within[i] : "").Where(x => x != ""))
                .Concat(habit.Select(x => "press " + x)).ToArray());
        } catch {
        }
    }
}
