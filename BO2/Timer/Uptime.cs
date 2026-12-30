// The PC's uptime in fractions of a millisecond.

using System;
using System.Linq;
using System.Runtime.InteropServices;

// the PC's uptime as the key catcher and the game count it (timeGetTime), but in fractions of a millisecond
public static class Uptime {
    [DllImport("winmm.dll")] static extern uint timeGetTime();
    static double off;
    static bool set;
    static double Sw() { return System.Diagnostics.Stopwatch.GetTimestamp() * 1000.0 / System.Diagnostics.Stopwatch.Frequency; }

    // just after the counter steps it is exact, so the largest difference is the right one
    public static void Sync() {
        double best = double.MinValue, a = Sw(), b;
        do {
            b = Sw();
            best = Math.Max(best, timeGetTime() - b);
        } while (b - a < 4);
        off = best;
        set = true;
    }

    public static double Now() {
        if (!set) Sync();
        return Sw() + off;
    }

    // the same moment on the sound card's clock, in units of 100 ns
    public static double Qpc(double up) { return (up - off) * 10000; }
}
