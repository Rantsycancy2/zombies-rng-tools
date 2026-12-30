using System;
using System.Reflection;
using System.Runtime.Versioning;
using System.Windows.Forms;

[assembly: AssemblyTitle("BO4 Dead of the Night Tool")]
[assembly: AssemblyProduct("BO4 Dead of the Night Tool")]
[assembly: AssemblyFileVersion("0.5.5.0")]
[assembly: AssemblyVersion("0.5.5.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.5", FrameworkDisplayName = ".NET Framework 4.5")]

static class Program {
    [STAThread]
    static void Main() {
        try {
            DotnDig.Window.Start(Application.StartupPath);
        } catch (Exception e) {
            MessageBox.Show("BO4 Dead of the Night Tool couldn't start.\n\n" + e.Message, "BO4 Dead of the Night Tool");
        }
    }
}
