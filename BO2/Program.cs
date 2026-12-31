// Starts the BO2 RNG Tool. Settings are kept in two small text files next to the program:
// buried_rng_delay.txt (key, delay, runs, rules) and bo2_tool_window.txt (size, transparency and place of the window).
//
// The tool never touches the game: no memory reading, no log reading, no key presses sent. It notes the moment
// you press your own fast_restart key and compares that with the PC's clock, because the game picks its random
// seed from that clock.

using System;
using System.IO;
using System.Windows.Forms;

public static class Program {
    [STAThread]
    static void Main() {
        try {
            Application.EnableVisualStyles();
            Application.Run(new Helper(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "buried_rng_delay.txt")));
        } catch (Exception e) {
            MessageBox.Show("The BO2 RNG Tool couldn't start.\n\n" + e.Message, "BO2 RNG Tool");
        }
    }
}
