// How early or late you press, learned from timed presses.

using System;
using System.Linq;

public partial class Helper {
    // ---- your habit: how early or late you press after the cue, and how much that varies
    double Bias {
        get {
            if (habit.Count < 5) return 0;
            var s = habit.OrderBy(x => x).ToArray();
            return (s[(s.Length - 1) / 2] + s[s.Length / 2]) / 2.0;
        }
    }

    // from the middle half of your presses, so a few wild ones don't set it. With only a few presses it leans towards 15 ms
    double PressSd {
        get {
            int n = habit.Count;
            if (n < 5) return 15;
            var s = habit.OrderBy(x => x).ToArray();
            Func<double, double> at = q => {
                double p = q * (n - 1);
                int i = Math.Min(n - 2, (int)p);
                return s[i] + (p - i) * (s[i + 1] - s[i]);
            };
            double sd = (at(0.75) - at(0.25)) / 1.349, k = 15.0 / n;
            return Math.Max(3, Math.Sqrt((k * 225 + n * sd * sd) / (n + k)) * Math.Sqrt(1 + 1.0 / n));
        }
    }

    void ShowHabit() {
        if (lHabit == null || lHabit.IsDisposed) return;
        int n = habit.Count, b = (int)Math.Round(Bias);
        lHabit.Text = n < 5 ? "Your timing: " + n
            + " of 5 timed presses. After 5, the cue moves to make up for pressing early or late. Until then your presses are assumed to vary by 15 ms."
            : "Your timing: " + (b == 0 ? "on the cue" : Math.Abs(b) + " ms " + (b > 0 ? "late" : "early")) + ", give or take "
            + PressSd.ToString("0") + " (last " + n + " presses). "
            + (b == 0 ? "" : "GO now comes " + Math.Abs(b) + " ms " + (b > 0 ? "earlier" : "later") + " to make up for it. ")
            + "This includes the delay of your speakers or headphones.";
    }
}
