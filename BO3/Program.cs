using System;
using System.Reflection;
using System.Runtime.Versioning;
using System.Windows.Forms;

[assembly: AssemblyTitle("BO3 RNG Tool")]
[assembly: AssemblyProduct("BO3 RNG Tool")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.5", FrameworkDisplayName = ".NET Framework 4.5")]

static class Program {
    [STAThread]
    static void Main() {
        try {
            Application.EnableVisualStyles();
            Maps.Run(Application.StartupPath);
        } catch (Exception e) {
            MessageBox.Show("BO3 RNG Tool couldn't start.\n\n" + e.Message, "BO3 RNG Tool");
        }
    }
}
